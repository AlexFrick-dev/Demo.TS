using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Web.Http;
using Promatis.Controllers;
using Promatis.Core.Logging;
using Promatis.Core.Results;
using Promatis.Data;
using Promatis.Demo.MES.TS.TS.Domain;
using Promatis.Domain;
using static Promatis.Core.IoC;

namespace Promatis.Demo.MES.TS.TS.Controllers
{
    /// <summary>
    /// Контроллер шаблонов сигналов
    /// </summary>
    /// <remarks>
    /// Шаблон сохраняется вместе со списком серверов, к которым применён. После сохранения шаблоны его серверов
    /// обходятся в фоне: новые настройки и маски доходят до сигналов, не дожидаясь таймера.
    /// </remarks>
    [AllowAnonymous]
    public class SignalTemplateController : ApiControllerBase
    {
        /// <summary>
        /// Все шаблоны по названию: серверы и число заведённых сигналов
        /// </summary>
        [HttpGet]
        public List<SignalTemplateDTO> GetList()
        {
            using (UnitOfWork.StartReadOnly())
            {
                List<SignalTemplateDTO> list = Resolve<IRepository<SignalTemplate>>().Query
                    .OrderBy(x => x.Name)
                    .Select(x => new SignalTemplateDTO
                    {
                        UId = x.UId,
                        Name = x.Name,
                        Path = x.Path,
                        MnemoMask = x.MnemoMask,
                        NameMask = x.NameMask,
                        DataTypes = x.DataTypes,
                        Exclude = x.Exclude,
                        Period = x.Settings.Period,
                        PeriodFromNode = x.Settings.PeriodFromNode,
                    })
                    .ToList();

                ILookup<Guid, Guid> servers = Resolve<IRepository<OpcServerTemplate>>().Query
                    .Select(x => new { Template = x.Template.UId, Server = x.OpcServer.UId })
                    .ToList()
                    .ToLookup(x => x.Template, x => x.Server);

                Dictionary<Guid, int> counts = Resolve<IRepository<Signal>>().Query
                    .Where(x => x.Template != null)
                    .Select(x => x.Template.UId)
                    .ToList()
                    .GroupBy(x => x)
                    .ToDictionary(x => x.Key, x => x.Count());

                foreach (SignalTemplateDTO dto in list)
                {
                    dto.ServerUIds = servers[dto.UId].ToList();
                    dto.SignalCount = counts.TryGetValue(dto.UId, out int count) ? count : 0;
                }

                return list;
            }
        }

        /// <summary>
        /// Шаблоны сервера по приоритету
        /// </summary>
        [HttpGet]
        public List<Guid> GetOrder(Guid serverUId)
        {
            using (UnitOfWork.StartReadOnly())
                return Resolve<IRepository<OpcServerTemplate>>().Query
                    .Where(x => x.OpcServer.UId == serverUId)
                    .OrderBy(x => x.Position)
                    .Select(x => x.Template.UId)
                    .ToList();
        }

        /// <summary>
        /// Сохраняет шаблон и список его серверов; новый сервер получает шаблон последним по порядку
        /// </summary>
        [HttpPost]
        public SavingResult Save(SignalTemplateDTO dto)
        {
            SavingResult result = Validate(dto);
            if (!result.IsSuccess)
                return result;

            Guid uid;
            List<Guid> servers;
            using (UnitOfWork.Start())
            {
                var templates = Resolve<IRepository<SignalTemplate>>();
                var links = Resolve<IRepository<OpcServerTemplate>>();
                var factory = new SignalTemplateFactory();

                SignalTemplate template;
                List<OpcServerTemplate> oldLinks = new List<OpcServerTemplate>();
                if (dto.UId == Guid.Empty)
                {
                    template = factory.Create(dto.Name.Trim());
                }
                else
                {
                    template = templates.GetByUId(dto.UId);
                    if (template == null)
                        return new SavingResult(false, "Шаблон не найден — его могли удалить");
                    template.Name = dto.Name.Trim();
                    oldLinks = links.Query.Where(x => x.Template.UId == template.UId).ToList();
                }

                template.Path = dto.Path.Trim();
                template.MnemoMask = Blank(dto.MnemoMask);
                template.NameMask = Blank(dto.NameMask);
                template.DataTypes = Blank(dto.DataTypes);
                template.Exclude = Blank(dto.Exclude);
                template.Settings.Period = dto.Period;
                template.Settings.PeriodFromNode = dto.PeriodFromNode;

                // Новый — в репозиторий после заполнения: NHibernate проверяет обязательные поля уже при добавлении
                if (dto.UId == Guid.Empty)
                    templates.Add(template);

                var wanted = new HashSet<Guid>(dto.ServerUIds);
                foreach (OpcServerTemplate gone in oldLinks.Where(x => !wanted.Contains(x.OpcServer.UId)))
                    links.Remove(gone);

                var present = new HashSet<Guid>(oldLinks.Select(x => x.OpcServer.UId));
                foreach (Guid serverUId in dto.ServerUIds.Where(x => !present.Contains(x)))
                {
                    int position = links.Query.Where(x => x.OpcServer.UId == serverUId).Select(x => (int?)x.Position).Max() ?? -1;
                    links.Add(factory.CreateLink(Resolve<IRepository<OpcServer>>().GetByUId(serverUId), template, position + 1));
                }

                UnitOfWork.Commit();
                uid = template.UId;
                servers = dto.ServerUIds.Union(oldLinks.Select(x => x.OpcServer.UId)).Distinct().ToList();
            }

            ScanInBackground(servers);
            return new SavingResult(true) { UId = uid };
        }

        /// <summary>
        /// Удаляет шаблон; его сигналы становятся ручными
        /// </summary>
        /// <remarks>GET — как <c>Remove</c> платформенных справочников. Ссылку сигналов база обнуляет, привязки к серверам удаляет каскадом</remarks>
        [HttpGet]
        public SavingResult Remove(Guid uid)
        {
            using (UnitOfWork.Start())
            {
                var templates = Resolve<IRepository<SignalTemplate>>();
                SignalTemplate template = templates.GetByUId(uid);
                if (template != null)
                {
                    templates.Remove(template);
                    UnitOfWork.Commit();
                }

                return new SavingResult(true) { UId = uid };
            }
        }

        /// <summary>
        /// Задаёт порядок шаблонов сервера
        /// </summary>
        [HttpPost]
        public SavingResult Reorder(SignalTemplateOrderDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных порядка");

            using (UnitOfWork.Start())
            {
                List<OpcServerTemplate> links = Resolve<IRepository<OpcServerTemplate>>().Query
                    .Where(x => x.OpcServer.UId == dto.ServerUId)
                    .ToList();
                var order = (dto.TemplateUIds ?? new List<Guid>()).Select((x, i) => new { x, i }).ToDictionary(x => x.x, x => x.i);

                // Не названные в списке — в конец, в прежнем порядке
                int position = 0;
                foreach (OpcServerTemplate link in links
                    .OrderBy(x => order.TryGetValue(x.Template.UId, out int i) ? i : int.MaxValue)
                    .ThenBy(x => x.Position))
                {
                    link.Position = position++;
                }

                UnitOfWork.Commit();
            }

            return new SavingResult(true) { UId = dto.ServerUId };
        }

        /// <summary>
        /// Превью шаблона из формы на сервере: что будет заведено, изменено, отвязано — ничего не пишет
        /// </summary>
        [HttpPost]
        public Task<TemplateScanDTO> Preview(SignalTemplatePreviewDTO dto)
        {
            if (dto?.Template == null)
                return Task.FromResult(new TemplateScanDTO { Message = "Нет данных шаблона" });
            return SignalTemplateScan.PreviewAsync(dto.ServerUId, dto.Template);
        }

        /// <summary>
        /// Обходит шаблоны сервера по порядку
        /// </summary>
        /// <param name="serverUId">Сервер</param>
        /// <param name="apply">Записать изменения; иначе — только план</param>
        [HttpPost]
        public Task<TemplateScanDTO> Scan(Guid serverUId, bool apply = false) => SignalTemplateScan.RunAsync(serverUId, apply);

        /// <summary>
        /// Привязывает ручные сигналы к шаблону; мнемокод и настройки по шаблону — при следующем обходе
        /// </summary>
        [HttpPost]
        public SavingResult Adopt(SignalTemplateAdoptDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных привязки");

            List<Guid> uids = dto.SignalUIds ?? new List<Guid>();
            List<Guid> servers;
            using (UnitOfWork.Start())
            {
                SignalTemplate template = Resolve<IRepository<SignalTemplate>>().GetByUId(dto.TemplateUId);
                if (template == null)
                    return new SavingResult(false, "Шаблон не найден — его могли удалить");

                List<Signal> signals = Resolve<IRepository<Signal>>().Query
                    .Where(x => uids.Contains(x.UId) && x.Template == null)
                    .ToList();
                foreach (Signal signal in signals)
                    signal.Template = template;

                UnitOfWork.Commit();
                servers = signals.Select(x => x.OpcServer.UId).Distinct().ToList();
            }

            ScanInBackground(servers);
            return new SavingResult(true) { UId = dto.TemplateUId };
        }

        private static SavingResult Validate(SignalTemplateDTO dto)
        {
            if (dto == null)
                return new SavingResult(false, "Нет данных шаблона");

            var result = new SavingResult(true);
            dto.ServerUIds = (dto.ServerUIds ?? new List<Guid>()).Distinct().ToList();

            string name = dto.Name?.Trim();
            if (string.IsNullOrEmpty(name))
                result.AddValidationError("Название обязательно", nameof(dto.Name));

            TemplatePattern.Parse(dto.Path, dto.MnemoMask, dto.NameMask, dto.DataTypes, dto.Exclude, out Dictionary<string, string> errors);
            foreach (KeyValuePair<string, string> error in errors)
                result.AddValidationError(error.Value, error.Key);

            if (!SignalPeriods.All.Contains(dto.Period))
                result.AddValidationError($"Период — одно из значений: {string.Join(", ", SignalPeriods.All)} мс", nameof(dto.Period));

            List<Guid> servers = dto.ServerUIds;
            using (UnitOfWork.StartReadOnly())
            {
                if (!string.IsNullOrEmpty(name) && Resolve<IRepository<SignalTemplate>>().Query.Any(x => x.Name == name && x.UId != dto.UId))
                    result.AddValidationError($"Шаблон «{name}» уже есть", nameof(dto.Name));

                if (servers.Count > 0 && Resolve<IRepository<OpcServer>>().Query.Count(x => servers.Contains(x.UId)) != servers.Count)
                    result.AddValidationError("Не все серверы найдены — их могли удалить", nameof(dto.ServerUIds));
            }

            return result;
        }

        // Обход после изменения шаблона: ответ UI не ждёт OPC UA, итог — в журнале
        private static void ScanInBackground(List<Guid> servers)
        {
            if (servers.Count == 0)
                return;

            Task.Run(async () =>
            {
                ILogger logger = Resolve<ILogger>();
                foreach (Guid server in servers)
                {
                    try
                    {
                        TemplateScanDTO result = await SignalTemplateScan.RunAsync(server, true).ConfigureAwait(false);
                        if (!result.IsSuccess)
                            logger.Warn($"Шаблоны сигналов, сервер {result.ServerName ?? server.ToString()}: {result.Message}");
                        else if (result.Applied)
                            logger.Info($"Шаблоны сигналов, сервер {result.ServerName}: {SignalTemplateScan.Summary(result)}");
                    }
                    catch (Exception ex)
                    {
                        logger.Error(ex, $"Обход шаблонов сигналов сервера {server} не удался");
                    }
                }
            });
        }

        private static string Blank(string value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
