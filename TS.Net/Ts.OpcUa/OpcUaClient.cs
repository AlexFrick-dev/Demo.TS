using Opc.Ua;
using Opc.Ua.Client;
using Opc.Ua.Configuration;

namespace Ts.OpcUa;

/// <summary>
/// Клиент OPC UA модуля: короткие сессии по запросу — проверка соединения, чтение узла, обзор адресного пространства, обход по шаблону.
/// </summary>
/// <remarks>
/// Конфигурация приложения и сертификат клиента создаются один раз на процесс.
/// Хранилище сертификатов — <c>%LocalApplicationData%/Demo.MES.TS.Net/pki</c>;
/// сертификаты серверов принимаются без проверки — клиент стенда, не производства.
/// </remarks>
public class OpcUaClient(TimeSpan timeout, IReadOnlyDictionary<string, string>? hostAliases = null)
{
    private const string ApplicationName = "Demo.MES.TS.Net";
    private const string PkiRoot = "%LocalApplicationData%/Demo.MES.TS.Net/pki";

    // Узлов в одном Browse/Read: ПЛК ограничивают размер запроса (MaxNodesPerBrowse, MaxNodesPerRead)
    private const int BatchSize = 500;

    private static readonly Lock ConfigurationLock = new();
    private static Task<ApplicationConfiguration>? _configuration;

    // Описания и имена узлов — по-русски, если сервер их так задал; иначе язык сервера по умолчанию
    private static readonly string[] PreferredLocales = ["ru-RU", "ru"];

    private readonly IReadOnlyDictionary<string, string> _hostAliases = hostAliases ?? new Dictionary<string, string>();

    /// <summary>
    /// Подключается к серверу, читает его состояние и отключается.
    /// </summary>
    /// <exception cref="ServiceResultException">Сервер недоступен или отказал в сессии</exception>
    /// <exception cref="TimeoutException">Сервер не ответил за таймаут</exception>
    public Task<OpcUaServerInfo> CheckConnectionAsync(string endpointUrl, CancellationToken cancellationToken = default)
        => RunAsync(endpointUrl, async (session, description, ct) =>
        {
            DataValue value = await session.ReadValueAsync(VariableIds.Server_ServerStatus, ct);
            var status = (ServerStatusDataType)ExtensionObject.ToEncodeable((ExtensionObject)value.Value);

            return new OpcUaServerInfo
            {
                ProductName = status.BuildInfo?.ProductName,
                SoftwareVersion = status.BuildInfo?.SoftwareVersion,
                State = status.State.ToString(),
                SecurityPolicy = SecurityPolicies.GetDisplayName(description.SecurityPolicyUri),
                SecurityMode = description.SecurityMode.ToString(),
            };
        }, cancellationToken);

    /// <summary>
    /// Подключается к серверу, читает значение узла и отключается.
    /// </summary>
    /// <param name="nodeId">NodeId узла: <c>ns=2;s=…</c> или <c>nsu=…;s=…</c></param>
    /// <remarks>Плохой статус значения — не исключение: он возвращается в <see cref="OpcUaTagValue.Status"/>.</remarks>
    /// <exception cref="ServiceResultException">Сервер недоступен, NodeId не разобран, пространства имён нет на сервере</exception>
    /// <exception cref="TimeoutException">Сервер не ответил за таймаут</exception>
    public Task<OpcUaTagValue> ReadValueAsync(string endpointUrl, string nodeId, CancellationToken cancellationToken = default)
        => RunAsync(endpointUrl, async (session, description, ct) =>
        {
            var nodesToRead = new ReadValueIdCollection { new ReadValueId { NodeId = ToNodeId(session, nodeId), AttributeId = Attributes.Value } };
            ReadResponse response = await session.ReadAsync(null, 0, TimestampsToReturn.Both, nodesToRead, ct);
            DataValue value = response.Results[0];

            return new OpcUaTagValue
            {
                Value = value.WrappedValue.Value == null ? null : value.WrappedValue.ToString(),
                DataType = value.WrappedValue.TypeInfo?.ToString(),
                IsGood = StatusCode.IsGood(value.StatusCode),
                Status = StatusCodes.GetBrowseName(value.StatusCode.CodeBits),
                SourceTimestamp = value.SourceTimestamp == DateTime.MinValue ? null : value.SourceTimestamp,
            };
        }, cancellationToken);

    /// <summary>
    /// Подключается к серверу, читает детей узла и отключается.
    /// </summary>
    /// <param name="nodeId">NodeId родителя; пусто — папка Objects</param>
    /// <remarks>
    /// Иерархические ссылки вперёд, только объекты и переменные. Узлы пространства 0 — служебные
    /// (<c>Server</c> и т. п.) — пропускаются: сигналом они не бывают.
    /// </remarks>
    public Task<IReadOnlyList<OpcUaNode>> BrowseAsync(string endpointUrl, string? nodeId, CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyList<OpcUaNode>>(endpointUrl, async (session, description, ct) =>
        {
            NodeId parent = string.IsNullOrWhiteSpace(nodeId) ? ObjectIds.ObjectsFolder : ToNodeId(session, nodeId);
            return (await BrowseChildrenAsync(session, parent, ct))
                .Select(x => x.Node!)
                .OrderBy(x => x.IsVariable)
                .ThenBy(x => x.BrowseName, StringComparer.OrdinalIgnoreCase)
                .ToList();
        }, cancellationToken);

    /// <summary>
    /// Подключается к серверу и спускается от Objects по уровням: на каждом уровне — дети, которые принял фильтр уровня.
    /// </summary>
    /// <param name="levels">Фильтры уровней сверху вниз; узлы последнего уровня — результат. В ветку, отвергнутую фильтром, обход не заходит</param>
    /// <remarks>Одна сессия на весь обход: шаблон на 10 000 тегов — сотни Browse, а не сотни подключений.</remarks>
    public Task<IReadOnlyList<OpcUaFoundNode>> FindAsync(string endpointUrl, IReadOnlyList<Func<OpcUaNode, bool>> levels,
        CancellationToken cancellationToken = default)
        => RunAsync<IReadOnlyList<OpcUaFoundNode>>(endpointUrl, async (session, description, ct) =>
        {
            var found = new List<OpcUaFoundNode>();
            if (levels.Count == 0)
                return found;

            var current = new List<Branch> { new(ObjectIds.ObjectsFolder, [], null) };
            for (int level = 0; level < levels.Count && current.Count > 0; level++)
            {
                bool last = level == levels.Count - 1;
                var next = new List<Branch>();
                foreach (Branch parent in current)
                {
                    foreach (Branch child in (await BrowseChildrenAsync(session, parent.Id, ct)).Where(x => levels[level](x.Node!)))
                    {
                        string[] path = [.. parent.Path, child.Node!.BrowseName];
                        if (last)
                            found.Add(new OpcUaFoundNode { Node = child.Node, Path = path, IndexedNodeId = child.Id.ToString() });
                        else
                            next.Add(child with { Path = path });
                    }
                }

                current = next;
            }

            return found;
        }, cancellationToken);

    // Дети узла: иерархические ссылки вперёд, объекты и переменные; у переменных — тип, период, описание и ранг пакетным чтением,
    // у всех — есть ли свои дети. Переменная-структура или массив (DB, UDT, Array у Simatic) — контейнер, а не сигнал
    private static async Task<List<Branch>> BrowseChildrenAsync(ISession session, NodeId parent, CancellationToken ct)
    {
        var children = (await BrowseReferencesAsync(session, parent, ct))
            .Select(x => new { Reference = x, Id = ExpandedNodeId.ToNodeId(x.NodeId, session.NamespaceUris) })
            .Where(x => x.Id != null && x.Id.NamespaceIndex != 0)
            .ToList();

        var variables = children.Where(x => x.Reference.NodeClass == NodeClass.Variable).ToList();
        var dataTypes = new Dictionary<NodeId, string?>();
        var intervals = new Dictionary<NodeId, double?>();
        var descriptions = new Dictionary<NodeId, string?>();
        var scalars = new HashSet<NodeId>();
        if (variables.Count > 0)
        {
            DataValueCollection results = await ReadAttributesAsync(session, variables.SelectMany(x => new[]
            {
                new ReadValueId { NodeId = x.Id, AttributeId = Attributes.DataType },
                new ReadValueId { NodeId = x.Id, AttributeId = Attributes.MinimumSamplingInterval },
                new ReadValueId { NodeId = x.Id, AttributeId = Attributes.Description },
                new ReadValueId { NodeId = x.Id, AttributeId = Attributes.ValueRank },
            }).ToList(), ct);
            for (int i = 0; i < variables.Count; i++)
            {
                dataTypes[variables[i].Id] = DataTypeName(results[4 * i]);
                intervals[variables[i].Id] = results[4 * i + 1].Value is double interval ? interval : null;
                descriptions[variables[i].Id] = results[4 * i + 2].Value is LocalizedText text && !string.IsNullOrWhiteSpace(text.Text)
                    ? text.Text.Trim()
                    : null;
                // Ранг не прочитан — считаем скаляром; -1 скаляр, -2 любой, -3 скаляр или вектор; 0 и больше — массив
                if (results[4 * i + 3].Value is not int rank || rank < 0)
                    scalars.Add(variables[i].Id);
            }
        }

        HashSet<NodeId> parents = await WithChildrenAsync(session, children.Select(x => x.Id).ToList(), ct);

        return children
            .Select(x =>
            {
                bool hasChildren = parents.Contains(x.Id);
                return new Branch(x.Id, [], new OpcUaNode
                {
                    NodeId = NodeId.ToExpandedNodeId(x.Id, session.NamespaceUris).ToString(),
                    BrowseName = x.Reference.BrowseName.Name,
                    DisplayName = x.Reference.DisplayName.Text,
                    IsVariable = x.Reference.NodeClass == NodeClass.Variable && scalars.Contains(x.Id) && !hasChildren,
                    HasChildren = hasChildren,
                    DataType = dataTypes.GetValueOrDefault(x.Id),
                    MinimumSamplingInterval = intervals.GetValueOrDefault(x.Id),
                    Description = descriptions.GetValueOrDefault(x.Id),
                });
            })
            .ToList();
    }

    // Все иерархические ссылки вперёд на объекты и переменные этого сервера
    private static async Task<ReferenceDescriptionCollection> BrowseReferencesAsync(ISession session, NodeId parent, CancellationToken ct)
    {
        var description = new BrowseDescription
        {
            NodeId = parent,
            BrowseDirection = BrowseDirection.Forward,
            ReferenceTypeId = ReferenceTypeIds.HierarchicalReferences,
            IncludeSubtypes = true,
            NodeClassMask = (uint)(NodeClass.Object | NodeClass.Variable),
            ResultMask = (uint)BrowseResultMask.All,
        };
        BrowseResponse response = await session.BrowseAsync(null, null, 0, [description], ct);
        BrowseResult result = response.Results[0];
        if (StatusCode.IsBad(result.StatusCode))
            throw new ServiceResultException(result.StatusCode);

        var references = new ReferenceDescriptionCollection(result.References);
        byte[] continuationPoint = result.ContinuationPoint;
        while (continuationPoint is { Length: > 0 })
        {
            BrowseNextResponse next = await session.BrowseNextAsync(null, false, [continuationPoint], ct);
            references.AddRange(next.Results[0].References);
            continuationPoint = next.Results[0].ContinuationPoint;
        }

        return new ReferenceDescriptionCollection(references.Where(x => x.NodeId.ServerIndex == 0));
    }

    // Узлы, у которых есть дети вне пространства 0, кроме свойств (HasProperty: EURange и т. п.) — их можно раскрыть.
    // Пакетный Browse порциями; продолжения не нужны — достаточно первой порции ссылок, точки продолжения освобождаются
    private static async Task<HashSet<NodeId>> WithChildrenAsync(ISession session, IReadOnlyList<NodeId> nodes, CancellationToken ct)
    {
        var result = new HashSet<NodeId>();
        foreach (NodeId[] chunk in nodes.Chunk(BatchSize))
        {
            var descriptions = new BrowseDescriptionCollection(chunk.Select(x => new BrowseDescription
            {
                NodeId = x,
                BrowseDirection = BrowseDirection.Forward,
                ReferenceTypeId = ReferenceTypeIds.HierarchicalReferences,
                IncludeSubtypes = true,
                NodeClassMask = (uint)(NodeClass.Object | NodeClass.Variable),
                ResultMask = (uint)BrowseResultMask.ReferenceTypeId,
            }));
            BrowseResponse response = await session.BrowseAsync(null, null, 0, descriptions, ct);

            var points = new ByteStringCollection();
            for (int i = 0; i < chunk.Length; i++)
            {
                BrowseResult browse = response.Results[i];
                if (browse.ContinuationPoint is { Length: > 0 })
                    points.Add(browse.ContinuationPoint);
                if (browse.References.Any(x => x.ReferenceTypeId != ReferenceTypeIds.HasProperty
                    && x.NodeId.ServerIndex == 0 && (x.NodeId.NamespaceIndex != 0 || x.NodeId.NamespaceUri != null)))
                    result.Add(chunk[i]);
            }

            if (points.Count > 0)
                await session.BrowseNextAsync(null, true, points, ct);
        }

        return result;
    }

    // Пакетное чтение атрибутов порциями: у ПЛК ограничено число узлов в одном запросе
    private static async Task<DataValueCollection> ReadAttributesAsync(ISession session, IReadOnlyList<ReadValueId> nodes, CancellationToken ct)
    {
        var result = new DataValueCollection();
        foreach (ReadValueId[] chunk in nodes.Chunk(BatchSize))
        {
            ReadResponse response = await session.ReadAsync(null, 0, TimestampsToReturn.Neither, new ReadValueIdCollection(chunk), ct);
            result.AddRange(response.Results);
        }

        return result;
    }

    // NodeId из ns=… или nsu=…; неизвестное серверу пространство имён — ошибка
    private static NodeId ToNodeId(ISession session, string nodeId)
    {
        NodeId? node = ExpandedNodeId.ToNodeId(ExpandedNodeId.Parse(nodeId), session.NamespaceUris);
        return node ?? throw new ServiceResultException(StatusCodes.BadNodeIdUnknown, $"Пространства имён узла {nodeId} нет на сервере");
    }

    // Встроенный тип — по имени, свой тип сервера — по NodeId
    private static string? DataTypeName(DataValue value)
    {
        if (value.Value is not NodeId dataType)
            return null;

        BuiltInType builtIn = TypeInfo.GetBuiltInType(dataType);
        return builtIn != BuiltInType.Null ? builtIn.ToString() : dataType.ToString();
    }

    // Открывает сессию, выполняет действие и закрывает сессию; всё вместе — не дольше таймаута на подключение
    private async Task<T> RunAsync<T>(string endpointUrl, Func<ISession, EndpointDescription, CancellationToken, Task<T>> action,
        CancellationToken cancellationToken)
    {
        endpointUrl = ResolveHost(endpointUrl);
        ApplicationConfiguration config = await GetConfigurationAsync();
        int timeoutMs = (int)timeout.TotalMilliseconds;

        ISession session;
        EndpointDescription description;
        using (var connectTimeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken))
        {
            connectTimeout.CancelAfter(timeout);
            try
            {
                // Без шифрования, если сервер его допускает; иначе — лучший из предложенных
                description = await CoreClientUtils.SelectEndpointAsync(config, endpointUrl, false, timeoutMs, connectTimeout.Token);
                var endpoint = new ConfiguredEndpoint(null, description, EndpointConfiguration.Create(config));
                session = await DefaultSessionFactory.Instance.CreateAsync(
                    config, endpoint, false, ApplicationName, (uint)timeoutMs, new UserIdentity(), PreferredLocales, connectTimeout.Token);
            }
            catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
            {
                throw new TimeoutException($"Сервер не ответил за {timeout.TotalSeconds:0} с");
            }
        }

        try
        {
            return await action(session, description, cancellationToken);
        }
        finally
        {
            await session.CloseAsync(CancellationToken.None);
            session.Dispose();
        }
    }

    // Узел обхода: NodeId сервера, путь BrowseName и, для детей, сам узел
    private sealed record Branch(NodeId Id, string[] Path, OpcUaNode? Node);

    private string ResolveHost(string endpointUrl)
    {
        var uri = new UriBuilder(endpointUrl);
        if (!_hostAliases.TryGetValue(uri.Host, out string? host))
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
                TrustedIssuerCertificates = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = PkiRoot + "/issuer" },
                TrustedPeerCertificates = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = PkiRoot + "/trusted" },
                RejectedCertificateStore = new CertificateTrustList { StoreType = CertificateStoreType.Directory, StorePath = PkiRoot + "/rejected" },
                AutoAcceptUntrustedCertificates = true,
            },
            TransportConfigurations = [],
            TransportQuotas = new TransportQuotas { OperationTimeout = 15000 },
            ClientConfiguration = new ClientConfiguration { DefaultSessionTimeout = 60000 },
        };

        await config.ValidateAsync(ApplicationType.Client);
        config.CertificateValidator.CertificateValidation += (_, e) => e.Accept = true;

        var application = new ApplicationInstance { ApplicationName = ApplicationName, ApplicationConfiguration = config };
        await application.CheckApplicationInstanceCertificatesAsync(false);

        return config;
    }

    /// <summary>
    /// Разбирает подмены хостов из конфигурации: имя из справочника → имя, по которому сервер виден модулю.
    /// </summary>
    /// <remarks>Нужна, когда сервер работает в docker-сети агента сбора: <c>simulator</c> → <c>localhost</c>.</remarks>
    public static IReadOnlyDictionary<string, string> HostAliases(IEnumerable<KeyValuePair<string, string?>> pairs)
        => pairs.Where(x => !string.IsNullOrWhiteSpace(x.Value))
            .ToDictionary(x => x.Key, x => x.Value!.Trim(), StringComparer.OrdinalIgnoreCase);
}
