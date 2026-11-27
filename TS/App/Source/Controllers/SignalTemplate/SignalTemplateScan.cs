using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Opc.Ua;
using Promatis.Core.Logging;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Demo.MES.TS.TS.OpcUa;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Обход шаблонов сервера: находит узлы по шаблонам и приводит к ним справочник сигналов
    /// </summary>
    /// <remarks>
    /// <para>
    /// Сигнал шаблона, чей узел шаблон ловит, получает мнемокод, описание и настройки по шаблону; не ловит — отвязывается
    /// и становится ручным, ряд и история остаются. Новый узел заводит первый по порядку шаблон сервера. Ручной сигнал
    /// и сигнал другого шаблона не трогаются; мнемокод, занятый другим сигналом, — узел пропускается.
    /// </para>
    /// <para>
    /// Обходы идут по одному: фоновый по таймеру и ручной из UI не пересекаются, ключи рядов выдаются без гонки.
    /// </para>
    /// </remarks>
    public static class SignalTemplateScan
    {
        private static readonly SemaphoreSlim Gate = new SemaphoreSlim(1, 1);

        /// <summary>
        /// Обходит все шаблоны сервера по порядку
        /// </summary>
        /// <param name="serverUId">Сервер</param>
        /// <param name="apply">Записать изменения; иначе — только план</param>
        public static async Task<TemplateScanDTO> RunAsync(Guid serverUId, bool apply)
        {
            await Gate.WaitAsync().ConfigureAwait(false);
            try
            {
                Snapshot snapshot = Load(serverUId, null);
                if (snapshot == null)
                    return new TemplateScanDTO { Message = "Сервер не найден" };
                return await ScanAsync(snapshot, apply).ConfigureAwait(false);
            }
            finally
            {
                Gate.Release();
            }
        }

        /// <summary>
        /// План одного шаблона на сервере — шаблон из формы, сохранять не нужно; другие шаблоны сервера не учитываются
        /// </summary>
        public static async Task<TemplateScanDTO> PreviewAsync(Guid serverUId, SignalTemplateDTO template)
        {
            await Gate.WaitAsync().ConfigureAwait(false);
            try
            {
                Snapshot snapshot = Load(serverUId, template);
                if (snapshot == null)
                    return new TemplateScanDTO { Message = "Сервер не найден" };
                return await ScanAsync(snapshot, false).ConfigureAwait(false);
            }
            finally
            {
                Gate.Release();
            }
        }

        /// <summary>
        /// Обходит шаблоны всех серверов, к которым они применены, и записывает изменения
        /// </summary>
        /// <remarks>Для таймера: сбой сервера пишется в журнал и не мешает остальным</remarks>
        public static async Task RunAllAsync(ILogger logger)
        {
            List<Guid> servers;
            using (UnitOfWork.StartReadOnly())
                servers = Resolve<IRepository<OpcServerTemplate>>().Query.Select(x => x.OpcServer.UId).Distinct().ToList();

            foreach (Guid server in servers)
            {
                try
                {
                    TemplateScanDTO result = await RunAsync(server, true).ConfigureAwait(false);
                    if (!result.IsSuccess)
                        logger.Warn($"Шаблоны сигналов, сервер {result.ServerName ?? server.ToString()}: {result.Message}");
                    else if (result.Rows.Any(IsChange))
                        logger.Info($"Шаблоны сигналов, сервер {result.ServerName}: {Summary(result)}");
                }
                catch (Exception ex)
                {
                    logger.Error(ex, $"Обход шаблонов сигналов сервера {server} не удался");
                }
            }
        }

        /// <summary>
        /// Узел в справочнике от шаблона: его уровни шаблон описывает
        /// </summary>
        private static bool IsOwned(TemplateScanRowDTO row)
            => row.Status == TemplateScanStatus.Create || row.Status == TemplateScanStatus.Update || row.Status == TemplateScanStatus.Same;

        /// <summary>
        /// Строка меняет справочник
        /// </summary>
        public static bool IsChange(TemplateScanRowDTO row)
            => row.Status == TemplateScanStatus.Create || row.Status == TemplateScanStatus.Update || row.Status == TemplateScanStatus.Unbind;

        /// <summary>
        /// «заведено 3, изменено 1, отвязано 0»
        /// </summary>
        public static string Summary(TemplateScanDTO result)
            => $"заведено {result.Rows.Count(x => x.Status == TemplateScanStatus.Create)}, " +
               $"изменено {result.Rows.Count(x => x.Status == TemplateScanStatus.Update)}, " +
               $"отвязано {result.Rows.Count(x => x.Status == TemplateScanStatus.Unbind)}, " +
               $"описаний уровней {result.Levels.Count}";

        // Уровни, которым шаблон даст описание: новый уровень или неправленый — описание равно сегменту.
        // Один уровень у нескольких шаблонов — описание первого по порядку
        private static List<TemplateLevelDTO> PlanLevels(Snapshot snapshot, List<TemplateScanRowDTO> rows)
        {
            var wanted = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (TemplateScanRowDTO row in rows.Where(IsOwned))
            {
                foreach (KeyValuePair<string, string> level in row.LevelNames)
                {
                    if (!wanted.ContainsKey(level.Key))
                        wanted[level.Key] = level.Value;
                }
            }

            var levels = new List<TemplateLevelDTO>();
            foreach (KeyValuePair<string, string> level in wanted.OrderBy(x => x.Key, StringComparer.Ordinal))
            {
                bool exists = snapshot.Levels.TryGetValue(level.Key, out string current);
                if (!exists || current == MnemoLevels.Segment(level.Key) && current != level.Value)
                    levels.Add(new TemplateLevelDTO { MnemoCode = level.Key, Name = level.Value, OldName = current });
            }

            return levels;
        }

        private static async Task<TemplateScanDTO> ScanAsync(Snapshot snapshot, bool apply)
        {
            var result = new TemplateScanDTO { ServerName = snapshot.ServerName };
            if (snapshot.Templates.Count == 0)
            {
                result.IsSuccess = true;
                result.Message = "К серверу не применён ни один шаблон";
                return result;
            }

            Stopwatch watch = Stopwatch.StartNew();
            OpcUaClient client = ModuleOpcUaClient.Create();
            var found = new List<(Spec Template, IReadOnlyList<OpcUaFoundNode> Nodes)>();
            foreach (Spec spec in snapshot.Templates)
            {
                if (spec.Pattern == null)
                {
                    result.Message = $"Шаблон «{spec.Name}» не разобран: {spec.Error}";
                    return result;
                }

                try
                {
                    found.Add((spec, await client.FindAsync(snapshot.Endpoint, spec.Pattern.Filters()).ConfigureAwait(false)));
                }
                catch (Exception e) when (e is ServiceResultException || e is TimeoutException)
                {
                    result.Message = e.Message;
                    result.ElapsedMs = watch.ElapsedMilliseconds;
                    return result;
                }
            }

            result.Rows = Plan(snapshot, found);
            result.Levels = PlanLevels(snapshot, result.Rows);
            result.IsSuccess = true;

            if (apply && (result.Rows.Any(IsChange) || result.Levels.Count > 0))
            {
                Apply(snapshot, result);
                result.Applied = true;
                RefreshOutputs();
            }

            result.ElapsedMs = watch.ElapsedMilliseconds;
            return result;
        }

        // Решение по каждому найденному узлу и по сигналам шаблонов, чьи узлы не найдены
        private static List<TemplateScanRowDTO> Plan(Snapshot snapshot, List<(Spec Template, IReadOnlyList<OpcUaFoundNode> Nodes)> found)
        {
            var rows = new List<TemplateScanRowDTO>();

            // Адрес мог быть введён вручную с индексом пространства — сигнал ищется по обеим формам
            var byAddress = new Dictionary<string, SignalInfo>(StringComparer.Ordinal);
            foreach (SignalInfo signal in snapshot.Signals)
                byAddress[signal.Address] = signal;

            // Мнемокод → сигнал или новый узел; Guid.Empty — новый узел этого обхода
            var mnemoOwners = new Dictionary<string, Guid>(snapshot.MnemoCodes, StringComparer.Ordinal);
            var claimed = new Dictionary<string, string>(StringComparer.Ordinal);

            foreach ((Spec spec, IReadOnlyList<OpcUaFoundNode> nodes) in found)
            {
                var matched = new HashSet<Guid>();
                foreach (OpcUaFoundNode node in nodes.OrderBy(x => string.Join("/", x.Path), StringComparer.OrdinalIgnoreCase))
                {
                    Dictionary<string, string> captures = spec.Pattern.Match(node.Path);
                    if (captures == null)
                        continue;

                    string mnemo = spec.Pattern.MnemoCode(node.Path, captures);
                    var row = new TemplateScanRowDTO
                    {
                        TemplateUId = spec.UId,
                        TemplateName = spec.Name,
                        Path = string.Join("/", node.Path),
                        Address = node.Node.NodeId,
                        MnemoCode = mnemo,
                        Name = spec.Pattern.Name(mnemo, captures, node.Node),
                        Period = spec.Settings.PeriodFor(node.Node.MinimumSamplingInterval),
                        LevelNames = spec.Pattern.LevelNames(mnemo, captures),
                    };
                    rows.Add(row);

                    if (!byAddress.TryGetValue(node.Node.NodeId, out SignalInfo signal))
                        byAddress.TryGetValue(node.IndexedNodeId, out signal);

                    if (signal != null)
                    {
                        row.SignalUId = signal.UId;
                        row.Address = signal.Address;
                        if (signal.TemplateUId == spec.UId && spec.UId != Guid.Empty)
                        {
                            matched.Add(signal.UId);
                            PlanOwned(row, signal, mnemoOwners);
                        }
                        else if (signal.TemplateUId == null)
                        {
                            row.Status = TemplateScanStatus.Manual;
                            row.Note = $"Заведён вручную: {signal.MnemoCode}";
                        }
                        else
                        {
                            row.Status = TemplateScanStatus.OtherTemplate;
                            row.Note = $"Сигнал шаблона «{signal.TemplateName}»: {signal.MnemoCode}";
                        }

                        continue;
                    }

                    if (claimed.TryGetValue(node.Node.NodeId, out string owner))
                    {
                        row.Status = TemplateScanStatus.Claimed;
                        row.Note = $"Узел заводит шаблон «{owner}» — он выше по порядку";
                    }
                    else if (!MnemoLevels.IsPath(mnemo))
                    {
                        row.Status = TemplateScanStatus.Conflict;
                        row.Note = "Мнемокод не годится: пустой уровень или нет символов";
                    }
                    else if (mnemoOwners.ContainsKey(mnemo))
                    {
                        row.Status = TemplateScanStatus.Conflict;
                        row.Note = mnemoOwners[mnemo] == Guid.Empty
                            ? "Такой же мнемокод у другого нового узла"
                            : "Мнемокод занят другим сигналом";
                    }
                    else
                    {
                        row.Status = TemplateScanStatus.Create;
                        mnemoOwners[mnemo] = Guid.Empty;
                        claimed[node.Node.NodeId] = spec.Name;
                    }
                }

                // Сигналы шаблона, которые он больше не ловит
                foreach (SignalInfo lost in snapshot.Signals.Where(x => x.TemplateUId == spec.UId && spec.UId != Guid.Empty && !matched.Contains(x.UId)))
                {
                    rows.Add(new TemplateScanRowDTO
                    {
                        Status = TemplateScanStatus.Unbind,
                        TemplateUId = spec.UId,
                        TemplateName = spec.Name,
                        Address = lost.Address,
                        MnemoCode = lost.MnemoCode,
                        Name = lost.Name,
                        Period = lost.Period,
                        SignalUId = lost.UId,
                        Note = "Узел не подходит под шаблон или пропал с сервера — сигнал станет ручным",
                    });
                }
            }

            return rows;
        }

        // Сигнал шаблона: что изменится; новый мнемокод, занятый другим сигналом, — конфликт, сигнал не меняется
        private static void PlanOwned(TemplateScanRowDTO row, SignalInfo signal, Dictionary<string, Guid> mnemoOwners)
        {
            var changes = new List<string>();
            if (row.MnemoCode != signal.MnemoCode)
            {
                if (!MnemoLevels.IsPath(row.MnemoCode))
                {
                    row.Status = TemplateScanStatus.Conflict;
                    row.Note = "Новый мнемокод не годится — сигнал не меняется";
                    return;
                }

                if (mnemoOwners.TryGetValue(row.MnemoCode, out Guid owner) && owner != signal.UId)
                {
                    row.Status = TemplateScanStatus.Conflict;
                    row.Note = $"Новый мнемокод занят — сигнал остаётся {signal.MnemoCode}";
                    return;
                }

                mnemoOwners.Remove(signal.MnemoCode);
                mnemoOwners[row.MnemoCode] = signal.UId;
                changes.Add($"мнемокод {signal.MnemoCode}");
            }

            if (row.Name != signal.Name)
                changes.Add($"описание «{signal.Name}»");
            if (row.Period != signal.Period)
                changes.Add($"период {signal.Period} мс");

            row.Status = changes.Count == 0 ? TemplateScanStatus.Same : TemplateScanStatus.Update;
            row.Note = changes.Count == 0 ? null : "Было: " + string.Join(", ", changes);
        }

        private static void Apply(Snapshot snapshot, TemplateScanDTO result)
        {
            List<TemplateScanRowDTO> rows = result.Rows;
            using (UnitOfWork.Start())
            {
                var signals = Resolve<IRepository<Signal>>();
                List<Guid> templateUIds = snapshot.Templates.Select(x => x.UId).ToList();
                var templates = Resolve<IRepository<SignalTemplate>>().Query
                    .Where(x => templateUIds.Contains(x.UId))
                    .ToList()
                    .ToDictionary(x => x.UId);
                OpcServer server = Resolve<IRepository<OpcServer>>().GetByUId(snapshot.ServerUId);
                var factory = new SignalFactory();
                long code = signals.Query.Max(x => x.Code) ?? 0;

                foreach (TemplateScanRowDTO row in rows.Where(IsChange))
                {
                    if (row.Status == TemplateScanStatus.Create)
                    {
                        Signal created = factory.Create(++code, row.MnemoCode, row.Name, server, row.Address, row.Period);
                        created.Template = templates[row.TemplateUId];
                        signals.Add(created);
                        continue;
                    }

                    Signal signal = signals.GetByUId(row.SignalUId.Value);
                    if (signal == null)
                        continue;

                    if (row.Status == TemplateScanStatus.Unbind)
                    {
                        signal.Template = null;
                        continue;
                    }

                    signal.MnemoCode = row.MnemoCode;
                    signal.SetName(row.Name);
                    signal.Period = row.Period;
                }

                MnemoLevels.Ensure(
                    rows.Where(x => x.Status == TemplateScanStatus.Create || x.Status == TemplateScanStatus.Update).Select(x => x.MnemoCode),
                    result.Levels.ToDictionary(x => x.MnemoCode, x => x.Name));
                UnitOfWork.Commit();
            }
        }

        // Файл входов Telegraf и дашборды наборов строятся из справочника — сбой записи не отменяет изменений
        private static void RefreshOutputs()
        {
            try
            {
                TelegrafInputs.Write();
            }
            catch (Exception ex)
            {
                Resolve<ILogger>().Error(ex, "Не удалось записать файл входов Telegraf");
            }

            try
            {
                SignalSetDashboards.Write();
            }
            catch (Exception ex)
            {
                Resolve<ILogger>().Error(ex, "Не удалось записать дашборды наборов сигналов");
            }
        }

        // Сервер, шаблоны и сигналы сервера одним чтением; draft — превью шаблона из формы вместо шаблонов сервера
        private static Snapshot Load(Guid serverUId, SignalTemplateDTO draft)
        {
            using (UnitOfWork.StartReadOnly())
            {
                OpcServer server = Resolve<IRepository<OpcServer>>().GetByUId(serverUId);
                if (server == null)
                    return null;

                var snapshot = new Snapshot { ServerUId = server.UId, ServerName = server.Name, Endpoint = server.Endpoint };

                if (draft != null)
                {
                    var settings = new SignalSettings { Period = draft.Period, PeriodFromNode = draft.PeriodFromNode };
                    snapshot.Templates.Add(Spec.Of(draft.UId, draft.Name?.Trim() ?? "", draft.Path, draft.MnemoMask, draft.NameMask,
                        draft.DataTypes, draft.Exclude, settings));
                }
                else
                {
                    foreach (SignalTemplate t in Resolve<IRepository<OpcServerTemplate>>().Query
                        .Where(x => x.OpcServer.UId == serverUId)
                        .OrderBy(x => x.Position)
                        .Select(x => x.Template)
                        .ToList())
                    {
                        var settings = new SignalSettings { Period = t.Settings.Period, PeriodFromNode = t.Settings.PeriodFromNode };
                        snapshot.Templates.Add(Spec.Of(t.UId, t.Name, t.Path, t.MnemoMask, t.NameMask, t.DataTypes, t.Exclude, settings));
                    }
                }

                snapshot.Signals = Resolve<IRepository<Signal>>().Query
                    .Where(x => x.OpcServer.UId == serverUId)
                    .Select(x => new SignalInfo
                    {
                        UId = x.UId,
                        MnemoCode = x.MnemoCode,
                        Name = x.Name,
                        Address = x.Address,
                        Period = x.Period,
                        TemplateUId = x.Template == null ? (Guid?)null : x.Template.UId,
                        TemplateName = x.Template == null ? null : x.Template.Name,
                    })
                    .ToList();

                snapshot.Levels = Resolve<IRepository<MnemoLevel>>().Query
                    .Select(x => new { x.MnemoCode, x.Name })
                    .ToList()
                    .GroupBy(x => x.MnemoCode)
                    .ToDictionary(x => x.Key, x => x.First().Name);

                snapshot.MnemoCodes = Resolve<IRepository<Signal>>().Query
                    .Select(x => new { x.MnemoCode, x.UId })
                    .ToList()
                    .GroupBy(x => x.MnemoCode)
                    .ToDictionary(x => x.Key, x => x.First().UId);

                return snapshot;
            }
        }

        private sealed class Snapshot
        {
            public Guid ServerUId;
            public string ServerName;
            public string Endpoint;
            public List<Spec> Templates = new List<Spec>();
            public List<SignalInfo> Signals = new List<SignalInfo>();
            public Dictionary<string, Guid> MnemoCodes = new Dictionary<string, Guid>();
            public Dictionary<string, string> Levels = new Dictionary<string, string>();
        }

        private sealed class Spec
        {
            public Guid UId;
            public string Name;
            public TemplatePattern Pattern;
            public string Error;
            public SignalSettings Settings;

            public static Spec Of(Guid uid, string name, string path, string mnemoMask, string nameMask, string dataTypes, string exclude,
                SignalSettings settings)
            {
                TemplatePattern pattern = TemplatePattern.Parse(path, mnemoMask, nameMask, dataTypes, exclude, out Dictionary<string, string> errors);
                return new Spec
                {
                    UId = uid,
                    Name = name,
                    Pattern = pattern,
                    Error = string.Join("; ", errors.Values),
                    Settings = settings,
                };
            }
        }

        private sealed class SignalInfo
        {
            public Guid UId { get; set; }
            public string MnemoCode { get; set; }
            public string Name { get; set; }
            public string Address { get; set; }
            public int Period { get; set; }
            public Guid? TemplateUId { get; set; }
            public string TemplateName { get; set; }
        }
    }
}
