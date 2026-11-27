using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace Promatis.Demo.MES.TS.TS.OpcUa
{
    /// <summary>
    /// Клиент OPC UA модуля: короткие сессии по запросу из UI — проверка соединения, чтение узла, обзор адресного пространства
    /// </summary>
    /// <remarks>
    /// Конфигурация приложения и сертификат клиента создаются один раз на процесс.
    /// Хранилище сертификатов — <c>%LocalApplicationData%/Promatis/Demo.MES.TS/pki</c>;
    /// сертификаты серверов принимаются без проверки — клиент стенда, не производства.
    /// </remarks>
    public class OpcUaClient
    {
        private const string ApplicationName = "Promatis.Demo.MES.TS";
        private const string PkiRoot = "%LocalApplicationData%/Promatis/Demo.MES.TS/pki";

        // Узлов в одном Browse/Read: ПЛК ограничивают размер запроса (MaxNodesPerBrowse, MaxNodesPerRead)
        private const int BatchSize = 500;

        private static readonly object ConfigurationLock = new object();
        private static Task<ApplicationConfiguration> _configuration;

        // Описания и имена узлов — по-русски, если сервер их так задал; иначе язык сервера по умолчанию
        private static readonly string[] PreferredLocales = { "ru-RU", "ru" };

        private readonly TimeSpan _timeout;
        private readonly IReadOnlyDictionary<string, string> _hostAliases;

        /// <summary>
        /// Создаёт клиент
        /// </summary>
        /// <param name="timeout">Таймаут операций: выбор endpoint, создание сессии, чтение</param>
        /// <param name="hostAliases">
        /// Подмена хоста адреса: имя из справочника → имя, по которому сервер виден модулю.
        /// Нужна, когда сервер работает в docker-сети агента сбора: <c>simulator</c> → <c>localhost</c>
        /// </param>
        public OpcUaClient(TimeSpan timeout, IReadOnlyDictionary<string, string> hostAliases = null)
        {
            _timeout = timeout;
            _hostAliases = hostAliases ?? new Dictionary<string, string>();
        }

        /// <summary>
        /// Разбирает подмены хостов из строки <c>simulator=localhost;host.docker.internal=localhost</c>
        /// </summary>
        /// <remarks>Пустая строка — подмен нет; имена хостов без учёта регистра</remarks>
        public static IReadOnlyDictionary<string, string> ParseHostAliases(string value)
        {
            var aliases = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
            foreach (string pair in (value ?? string.Empty).Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries))
            {
                string[] parts = pair.Split('=');
                if (parts.Length != 2 || string.IsNullOrWhiteSpace(parts[0]) || string.IsNullOrWhiteSpace(parts[1]))
                    throw new FormatException($"Подмена хоста «{pair}» — ожидается имя=имя");
                aliases[parts[0].Trim()] = parts[1].Trim();
            }

            return aliases;
        }

        /// <summary>
        /// Подключается к серверу, читает его состояние и отключается
        /// </summary>
        /// <param name="endpointUrl">Адрес сервера: <c>opc.tcp://host:port</c></param>
        /// <exception cref="ServiceResultException">Сервер недоступен или отказал в сессии</exception>
        /// <exception cref="TimeoutException">Сервер не ответил за таймаут</exception>
        public Task<OpcUaServerInfo> CheckConnectionAsync(string endpointUrl)
            => RunAsync(endpointUrl, (session, description) =>
            {
                var status = (ServerStatusDataType)ExtensionObject.ToEncodeable(
                    (ExtensionObject)session.ReadValue(VariableIds.Server_ServerStatus).Value);

                return new OpcUaServerInfo
                {
                    ProductName = status.BuildInfo?.ProductName,
                    SoftwareVersion = status.BuildInfo?.SoftwareVersion,
                    State = status.State.ToString(),
                    SecurityPolicy = SecurityPolicies.GetDisplayName(description.SecurityPolicyUri),
                    SecurityMode = description.SecurityMode.ToString(),
                };
            });

        /// <summary>
        /// Подключается к серверу, читает значение узла и отключается
        /// </summary>
        /// <param name="endpointUrl">Адрес сервера: <c>opc.tcp://host:port</c></param>
        /// <param name="nodeId">NodeId узла: <c>ns=2;s=…</c> или <c>nsu=…;s=…</c></param>
        /// <remarks>Плохой статус значения — не исключение: он возвращается в <see cref="OpcUaTagValue.Status"/></remarks>
        /// <exception cref="ServiceResultException">Сервер недоступен, NodeId не разобран, пространства имён нет на сервере</exception>
        /// <exception cref="TimeoutException">Сервер не ответил за таймаут</exception>
        public Task<OpcUaTagValue> ReadValueAsync(string endpointUrl, string nodeId)
            => RunAsync(endpointUrl, (session, description) =>
            {
                var nodesToRead = new ReadValueIdCollection { new ReadValueId { NodeId = ToNodeId(session, nodeId), AttributeId = Attributes.Value } };
                session.Read(null, 0, TimestampsToReturn.Both, nodesToRead, out DataValueCollection results, out _);
                DataValue value = results[0];

                return new OpcUaTagValue
                {
                    Value = value.WrappedValue.Value == null ? null : value.WrappedValue.ToString(),
                    DataType = value.WrappedValue.TypeInfo?.ToString(),
                    IsGood = StatusCode.IsGood(value.StatusCode),
                    Status = StatusCodes.GetBrowseName(value.StatusCode.CodeBits),
                    SourceTimestamp = value.SourceTimestamp == DateTime.MinValue ? (DateTime?)null : value.SourceTimestamp,
                };
            });

        /// <summary>
        /// Подключается к серверу, читает детей узла и отключается
        /// </summary>
        /// <param name="endpointUrl">Адрес сервера: <c>opc.tcp://host:port</c></param>
        /// <param name="nodeId">NodeId родителя; пусто — папка Objects</param>
        /// <remarks>
        /// Иерархические ссылки вперёд, только объекты и переменные. Узлы пространства 0 — служебные
        /// (<c>Server</c> и т. п.) — пропускаются: сигналом они не бывают.
        /// </remarks>
        /// <exception cref="ServiceResultException">Сервер недоступен, NodeId не разобран, пространства имён нет на сервере</exception>
        /// <exception cref="TimeoutException">Сервер не ответил за таймаут</exception>
        public Task<IReadOnlyList<OpcUaNode>> BrowseAsync(string endpointUrl, string nodeId)
            => RunAsync(endpointUrl, (session, description) =>
            {
                NodeId parent = string.IsNullOrWhiteSpace(nodeId) ? ObjectIds.ObjectsFolder : ToNodeId(session, nodeId);
                return (IReadOnlyList<OpcUaNode>)BrowseChildren(session, parent)
                    .Select(x => x.Node)
                    .OrderBy(x => x.IsVariable)
                    .ThenBy(x => x.BrowseName, StringComparer.OrdinalIgnoreCase)
                    .ToList();
            });

        /// <summary>
        /// Подключается к серверу и спускается от Objects по уровням: на каждом уровне — дети, которые принял фильтр уровня
        /// </summary>
        /// <param name="endpointUrl">Адрес сервера: <c>opc.tcp://host:port</c></param>
        /// <param name="levels">
        /// Фильтры уровней сверху вниз; узлы последнего уровня — результат. В ветку, отвергнутую фильтром, обход не заходит
        /// </param>
        /// <remarks>Одна сессия на весь обход: шаблон на 10 000 тегов — сотни Browse, а не сотни подключений</remarks>
        /// <exception cref="ServiceResultException">Сервер недоступен</exception>
        /// <exception cref="TimeoutException">Сервер не ответил за таймаут</exception>
        public Task<IReadOnlyList<OpcUaFoundNode>> FindAsync(string endpointUrl, IReadOnlyList<Func<OpcUaNode, bool>> levels)
            => RunAsync(endpointUrl, (session, description) =>
            {
                var found = new List<OpcUaFoundNode>();
                if (levels.Count == 0)
                    return (IReadOnlyList<OpcUaFoundNode>)found;

                var current = new List<Branch> { new Branch { Id = ObjectIds.ObjectsFolder, Path = new string[0] } };
                for (int level = 0; level < levels.Count && current.Count > 0; level++)
                {
                    bool last = level == levels.Count - 1;
                    var next = new List<Branch>();
                    foreach (var parent in current)
                    {
                        foreach (var child in BrowseChildren(session, parent.Id).Where(x => levels[level](x.Node)))
                        {
                            string[] path = parent.Path.Concat(new[] { child.Node.BrowseName }).ToArray();
                            if (last)
                                found.Add(new OpcUaFoundNode { Node = child.Node, Path = path, IndexedNodeId = child.Id.ToString() });
                            else
                                next.Add(new Branch { Id = child.Id, Path = path });
                        }
                    }

                    current = next;
                }

                return (IReadOnlyList<OpcUaFoundNode>)found;
            });

        // Дети узла: иерархические ссылки вперёд, объекты и переменные; у переменных — тип, период, описание и ранг пакетным чтением,
        // у всех — есть ли свои дети. Переменная-структура или массив (DB, UDT, Array у Simatic) — контейнер, а не сигнал
        private static List<Branch> BrowseChildren(Session session, NodeId parent)
        {
            var children = BrowseReferences(session, parent)
                .Select(x => new { Reference = x, Id = ExpandedNodeId.ToNodeId(x.NodeId, session.NamespaceUris) })
                .Where(x => x.Id != null && x.Id.NamespaceIndex != 0)
                .ToList();

            var variables = children.Where(x => x.Reference.NodeClass == NodeClass.Variable).ToList();
            var dataTypes = new Dictionary<NodeId, string>();
            var intervals = new Dictionary<NodeId, double?>();
            var descriptions = new Dictionary<NodeId, string>();
            var scalars = new HashSet<NodeId>();
            if (variables.Count > 0)
            {
                DataValueCollection results = ReadAttributes(session, variables.SelectMany(x => new[]
                {
                    new ReadValueId { NodeId = x.Id, AttributeId = Attributes.DataType },
                    new ReadValueId { NodeId = x.Id, AttributeId = Attributes.MinimumSamplingInterval },
                    new ReadValueId { NodeId = x.Id, AttributeId = Attributes.Description },
                    new ReadValueId { NodeId = x.Id, AttributeId = Attributes.ValueRank },
                }).ToList());
                for (int i = 0; i < variables.Count; i++)
                {
                    dataTypes[variables[i].Id] = DataTypeName(results[4 * i]);
                    intervals[variables[i].Id] = results[4 * i + 1].Value is double interval ? interval : (double?)null;
                    descriptions[variables[i].Id] = results[4 * i + 2].Value is LocalizedText text && !string.IsNullOrWhiteSpace(text.Text)
                        ? text.Text.Trim()
                        : null;
                    // Ранг не прочитан — считаем скаляром; -1 скаляр, -2 любой, -3 скаляр или вектор; 0 и больше — массив
                    if (!(results[4 * i + 3].Value is int rank) || rank < 0)
                        scalars.Add(variables[i].Id);
                }
            }

            HashSet<NodeId> parents = WithChildren(session, children.Select(x => x.Id).ToList());

            return children
                .Select(x =>
                {
                    bool hasChildren = parents.Contains(x.Id);
                    return new Branch
                    {
                        Id = x.Id,
                        Node = new OpcUaNode
                        {
                            NodeId = NodeId.ToExpandedNodeId(x.Id, session.NamespaceUris).ToString(),
                            BrowseName = x.Reference.BrowseName.Name,
                            DisplayName = x.Reference.DisplayName.Text,
                            IsVariable = x.Reference.NodeClass == NodeClass.Variable && scalars.Contains(x.Id) && !hasChildren,
                            HasChildren = hasChildren,
                            DataType = dataTypes.TryGetValue(x.Id, out string type) ? type : null,
                            MinimumSamplingInterval = intervals.TryGetValue(x.Id, out double? interval) ? interval : null,
                            Description = descriptions.TryGetValue(x.Id, out string description) ? description : null,
                        },
                    };
                })
                .ToList();
        }

        // Все иерархические ссылки вперёд на объекты и переменные этого сервера
        private static ReferenceDescriptionCollection BrowseReferences(Session session, NodeId parent)
        {
            session.Browse(
                null, null, parent, 0, BrowseDirection.Forward, ReferenceTypeIds.HierarchicalReferences, true,
                (uint)(NodeClass.Object | NodeClass.Variable), out byte[] continuationPoint, out ReferenceDescriptionCollection references);
            while (continuationPoint != null && continuationPoint.Length > 0)
            {
                session.BrowseNext(null, false, continuationPoint, out continuationPoint, out ReferenceDescriptionCollection next);
                references.AddRange(next);
            }

            return new ReferenceDescriptionCollection(references.Where(x => x.NodeId.ServerIndex == 0));
        }

        // Узлы, у которых есть дети вне пространства 0, кроме свойств (HasProperty: EURange и т. п.) — их можно раскрыть.
        // Пакетный Browse порциями; продолжения не нужны — достаточно первой порции ссылок, точки продолжения освобождаются
        private static HashSet<NodeId> WithChildren(Session session, IReadOnlyList<NodeId> nodes)
        {
            var result = new HashSet<NodeId>();
            for (int offset = 0; offset < nodes.Count; offset += BatchSize)
            {
                List<NodeId> chunk = nodes.Skip(offset).Take(BatchSize).ToList();
                var descriptions = new BrowseDescriptionCollection(chunk.Select(x => new BrowseDescription
                {
                    NodeId = x,
                    BrowseDirection = BrowseDirection.Forward,
                    ReferenceTypeId = ReferenceTypeIds.HierarchicalReferences,
                    IncludeSubtypes = true,
                    NodeClassMask = (uint)(NodeClass.Object | NodeClass.Variable),
                    ResultMask = (uint)BrowseResultMask.ReferenceTypeId,
                }));
                session.Browse(null, null, 0, descriptions, out BrowseResultCollection results, out _);

                var points = new ByteStringCollection();
                for (int i = 0; i < chunk.Count; i++)
                {
                    if (results[i].ContinuationPoint != null && results[i].ContinuationPoint.Length > 0)
                        points.Add(results[i].ContinuationPoint);
                    if (results[i].References.Any(x => x.ReferenceTypeId != ReferenceTypeIds.HasProperty
                        && x.NodeId.ServerIndex == 0 && (x.NodeId.NamespaceIndex != 0 || x.NodeId.NamespaceUri != null)))
                        result.Add(chunk[i]);
                }

                if (points.Count > 0)
                    session.BrowseNext(null, true, points, out _, out _);
            }

            return result;
        }

        // Пакетное чтение атрибутов порциями: у ПЛК ограничено число узлов в одном запросе
        private static DataValueCollection ReadAttributes(Session session, IReadOnlyList<ReadValueId> nodes)
        {
            var result = new DataValueCollection();
            for (int offset = 0; offset < nodes.Count; offset += BatchSize)
            {
                session.Read(null, 0, TimestampsToReturn.Neither, new ReadValueIdCollection(nodes.Skip(offset).Take(BatchSize)),
                    out DataValueCollection results, out _);
                result.AddRange(results);
            }

            return result;
        }

        // NodeId из ns=… или nsu=…; неизвестное серверу пространство имён — ошибка
        private static NodeId ToNodeId(Session session, string nodeId)
        {
            NodeId node = ExpandedNodeId.ToNodeId(ExpandedNodeId.Parse(nodeId), session.NamespaceUris);
            if (node == null)
                throw new ServiceResultException(StatusCodes.BadNodeIdUnknown, $"Пространства имён узла {nodeId} нет на сервере");
            return node;
        }

        // Встроенный тип — по имени, свой тип сервера — по NodeId
        private static string DataTypeName(DataValue value)
        {
            if (!(value.Value is NodeId dataType))
                return null;

            BuiltInType builtIn = TypeInfo.GetBuiltInType(dataType);
            return builtIn != BuiltInType.Null ? builtIn.ToString() : dataType.ToString();
        }

        // Открывает сессию, выполняет действие и закрывает сессию
        private async Task<T> RunAsync<T>(string endpointUrl, Func<Session, EndpointDescription, T> action)
        {
            endpointUrl = ResolveHost(endpointUrl);
            ApplicationConfiguration config = await GetConfigurationAsync().ConfigureAwait(false);
            int timeoutMs = (int)_timeout.TotalMilliseconds;

            // Без шифрования, если сервер его допускает; иначе — лучший из предложенных
            EndpointDescription description = CoreClientUtils.SelectEndpoint(config, endpointUrl, false, timeoutMs);
            var endpoint = new ConfiguredEndpoint(null, description, EndpointConfiguration.Create(config));

            Task<Session> connect = Session.Create(
                config, endpoint, false, ApplicationName, (uint)timeoutMs, new UserIdentity(), PreferredLocales);
            if (await Task.WhenAny(connect, Task.Delay(_timeout)).ConfigureAwait(false) != connect)
            {
                // Сессия, созданная после таймаута, закрывается сама
                _ = connect.ContinueWith(t => t.Result.Close(), TaskContinuationOptions.OnlyOnRanToCompletion);
                throw new TimeoutException($"Сервер не ответил за {_timeout.TotalSeconds:0} с");
            }

            using (Session session = await connect.ConfigureAwait(false))
            {
                try
                {
                    return action(session, description);
                }
                finally
                {
                    session.Close();
                }
            }
        }

        // Узел обхода: NodeId сервера, путь BrowseName и, для детей, сам узел
        private sealed class Branch
        {
            public NodeId Id;
            public string[] Path;
            public OpcUaNode Node;
        }

        private string ResolveHost(string endpointUrl)
        {
            var uri = new UriBuilder(endpointUrl);
            if (!_hostAliases.TryGetValue(uri.Host, out string host))
                return endpointUrl;

            uri.Host = host;
            return uri.Uri.ToString();
        }

        // Неудачная попытка не кешируется: следующий запрос создаёт конфигурацию заново
        private static Task<ApplicationConfiguration> GetConfigurationAsync()
        {
            lock (ConfigurationLock)
            {
                if (_configuration == null || _configuration.IsFaulted || _configuration.IsCanceled)
                    _configuration = CreateConfigurationAsync();
                return _configuration;
            }
        }

        private static async Task<ApplicationConfiguration> CreateConfigurationAsync()
        {
            var config = new ApplicationConfiguration
            {
                ApplicationName = ApplicationName,
                ApplicationUri = Utils.Format("urn:{0}:{1}", Utils.GetHostName(), ApplicationName),
                ApplicationType = ApplicationType.Client,
                SecurityConfiguration = new SecurityConfiguration
                {
                    ApplicationCertificate = new CertificateIdentifier
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = PkiRoot + "/own",
                        SubjectName = "CN=" + ApplicationName,
                    },
                    TrustedIssuerCertificates = new CertificateTrustList
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = PkiRoot + "/issuer",
                    },
                    TrustedPeerCertificates = new CertificateTrustList
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = PkiRoot + "/trusted",
                    },
                    RejectedCertificateStore = new CertificateTrustList
                    {
                        StoreType = CertificateStoreType.Directory,
                        StorePath = PkiRoot + "/rejected",
                    },
                    AutoAcceptUntrustedCertificates = true,
                },
                TransportConfigurations = new TransportConfigurationCollection(),
                TransportQuotas = new TransportQuotas { OperationTimeout = 15000 },
                ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = 60000 },
            };

            await config.Validate(ApplicationType.Client).ConfigureAwait(false);
            config.CertificateValidator.CertificateValidation += (sender, e) => e.Accept = true;

            var application = new ApplicationInstance { ApplicationName = ApplicationName, ApplicationConfiguration = config };
            await application.CheckApplicationInstanceCertificate(false, 0).ConfigureAwait(false);

            return config;
        }
    }
}
