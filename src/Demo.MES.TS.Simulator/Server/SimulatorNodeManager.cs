using System.Diagnostics;
using Demo.MES.TS.Simulator.Model;
using Opc.Ua;
using Opc.Ua.Server;

namespace Demo.MES.TS.Simulator.Server;

/// <summary>
/// Адресное пространство симулятора: Objects / группа / экземпляр / сигнал.
/// NodeId — строковый путь через точку: Drives.PQF_Stand02_Roll1.Current.
/// </summary>
public sealed class SimulatorNodeManager : CustomNodeManager2
{
    public const string NamespaceUri = "urn:atissa:demo:ts:simulator";

    readonly PlantModel model;
    readonly Dictionary<string, BaseDataVariableState> variables = [];

    public SimulatorNodeManager(IServerInternal server, ApplicationConfiguration configuration, PlantModel model)
        : base(server, configuration, NamespaceUri)
    {
        this.model = model;
        SystemContext.NodeIdFactory = this;
    }

    /// <summary>Переменные по NodeId тега.</summary>
    public IReadOnlyDictionary<string, BaseDataVariableState> Variables => variables;

    public override NodeId New(ISystemContext context, NodeState node) => node.NodeId;

    /// <summary>
    /// Записывает значения переменных одним проходом под блокировкой и уведомляет подписчиков об изменениях.
    /// Возвращает ожидание блокировки и время записи под ней — для замера задержек групп.
    /// </summary>
    public (TimeSpan LockWait, TimeSpan Held) Write(IEnumerable<(BaseDataVariableState Variable, object Value)> updates, DateTime timestamp)
    {
        var started = Stopwatch.GetTimestamp();
        lock (Lock)
        {
            var acquired = Stopwatch.GetTimestamp();
            foreach (var (variable, value) in updates)
            {
                variable.Value = value;
                variable.Timestamp = timestamp;
                variable.ClearChangeMasks(SystemContext, false);
            }

            return (Stopwatch.GetElapsedTime(started, acquired), Stopwatch.GetElapsedTime(acquired));
        }
    }

    public override void CreateAddressSpace(IDictionary<NodeId, IList<IReference>> externalReferences)
    {
        lock (Lock)
        {
            if (!externalReferences.TryGetValue(ObjectIds.ObjectsFolder, out var objectsReferences))
                externalReferences[ObjectIds.ObjectsFolder] = objectsReferences = [];

            var groups = new Dictionary<TagGroup, FolderState>();
            var instances = new Dictionary<string, FolderState>();
            var now = DateTime.UtcNow;

            foreach (var tag in model.Tags())
            {
                if (!groups.TryGetValue(tag.Group, out var group))
                {
                    group = CreateFolder(null, tag.Group.ToString(), tag.Group.ToString());
                    group.AddReference(ReferenceTypes.Organizes, true, ObjectIds.ObjectsFolder);
                    objectsReferences.Add(new NodeStateReference(ReferenceTypes.Organizes, false, group.NodeId));
                    groups.Add(tag.Group, group);
                }

                var instancePath = $"{tag.Group}.{tag.Instance}";
                if (!instances.TryGetValue(instancePath, out var instance))
                {
                    instance = CreateFolder(group, instancePath, tag.Instance);
                    instances.Add(instancePath, instance);
                }

                variables.Add(tag.NodeId, CreateVariable(instance, tag, now));
            }

            foreach (var group in groups.Values)
                AddPredefinedNode(SystemContext, group);
        }
    }

    FolderState CreateFolder(NodeState? parent, string path, string name)
    {
        var folder = new FolderState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypes.Organizes,
            TypeDefinitionId = ObjectTypeIds.FolderType,
            NodeId = new NodeId(path, NamespaceIndex),
            BrowseName = new QualifiedName(name, NamespaceIndex),
            DisplayName = name,
            WriteMask = AttributeWriteMask.None,
            UserWriteMask = AttributeWriteMask.None,
            EventNotifier = EventNotifiers.None,
        };

        parent?.AddChild(folder);
        return folder;
    }

    BaseDataVariableState CreateVariable(FolderState parent, Tag tag, DateTime now)
    {
        var (dataType, value) = tag.Type switch
        {
            SignalType.Analog => (DataTypeIds.Double, (object)0.0),
            SignalType.Discrete => (DataTypeIds.Boolean, false),
            _ => (DataTypeIds.Int32, 0),
        };

        var variable = new BaseDataVariableState(parent)
        {
            SymbolicName = tag.Name,
            ReferenceTypeId = ReferenceTypes.Organizes,
            TypeDefinitionId = VariableTypeIds.BaseDataVariableType,
            NodeId = new NodeId(tag.NodeId, NamespaceIndex),
            BrowseName = new QualifiedName(tag.Name, NamespaceIndex),
            DisplayName = tag.Name,
            Description = new LocalizedText("ru", tag.Description),
            WriteMask = AttributeWriteMask.None,
            UserWriteMask = AttributeWriteMask.None,
            DataType = dataType,
            ValueRank = ValueRanks.Scalar,
            AccessLevel = AccessLevels.CurrentRead,
            UserAccessLevel = AccessLevels.CurrentRead,
            Historizing = false,
            MinimumSamplingInterval = (int)tag.Period,
            Value = value,
            StatusCode = StatusCodes.Good,
            Timestamp = now,
        };

        if (tag.Unit.Length > 0)
        {
            variable.AddChild(new PropertyState<EUInformation>(variable)
            {
                SymbolicName = BrowseNames.EngineeringUnits,
                ReferenceTypeId = ReferenceTypeIds.HasProperty,
                TypeDefinitionId = VariableTypeIds.PropertyType,
                NodeId = new NodeId(tag.NodeId + "." + BrowseNames.EngineeringUnits, NamespaceIndex),
                BrowseName = BrowseNames.EngineeringUnits,
                DisplayName = BrowseNames.EngineeringUnits,
                DataType = DataTypeIds.EUInformation,
                ValueRank = ValueRanks.Scalar,
                AccessLevel = AccessLevels.CurrentRead,
                UserAccessLevel = AccessLevels.CurrentRead,
                Value = new EUInformation(tag.Unit, NamespaceUri),
            });
        }

        parent.AddChild(variable);
        return variable;
    }
}
