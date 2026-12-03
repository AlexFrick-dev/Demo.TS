using Opc.Ua;
using Opc.Ua.Server;

namespace Demo.MES.TS.Sandbox;

/// <summary>
/// Адресное пространство песочницы — небольшое дерево разной формы для обкатки шаблонов сигналов.
/// </summary>
/// <remarks>
/// NodeId — строковый путь через точку от папки Sandbox: <c>Sandbox.Line1.Furnace.Zone1.Burner1.Temp</c>.
/// Горелки зон растут и убывают по таймеру (<see cref="Grow"/>, <see cref="Shrink"/>) — новые и пропавшие узлы.
/// </remarks>
public sealed class SandboxNodeManager : CustomNodeManager2
{
    public const string NamespaceUri = "urn:atissa:demo:ts:sandbox";

    /// <summary>Горелок в зоне при старте и наибольшее число.</summary>
    public const int MinBurners = 2, MaxBurners = 4;

    const int Zones = 3;

    readonly Dictionary<NodeId, Signal> signals = [];
    readonly FolderState[] zones = new FolderState[Zones];
    readonly int[] burners = new int[Zones];
    readonly Random random = new(7);

    public SandboxNodeManager(IServerInternal server, ApplicationConfiguration configuration)
        : base(server, configuration, NamespaceUri)
    {
        SystemContext.NodeIdFactory = this;
    }

    public override NodeId New(ISystemContext context, NodeState node) => node.NodeId;

    /// <summary>Переменных сейчас.</summary>
    public int Count
    {
        get
        {
            lock (Lock)
                return signals.Count;
        }
    }

    public override void CreateAddressSpace(IDictionary<NodeId, IList<IReference>> externalReferences)
    {
        lock (Lock)
        {
            if (!externalReferences.TryGetValue(ObjectIds.ObjectsFolder, out var objects))
                externalReferences[ObjectIds.ObjectsFolder] = objects = [];

            var root = Folder(null, "Sandbox");
            root.AddReference(ReferenceTypes.Organizes, true, ObjectIds.ObjectsFolder);
            objects.Add(new NodeStateReference(ReferenceTypes.Organizes, false, root.NodeId));

            // Line1 — глубокая иерархия: линия / агрегат / зона / горелка / сигнал
            var line1 = Folder(root, "Line1");
            var furnace = Folder(line1, "Furnace");
            for (int z = 0; z < Zones; z++)
            {
                zones[z] = Folder(furnace, $"Zone{z + 1}");
                Analog(zones[z], "Temp", 1000, 1150 + z * 40, 15, "°C", $"Температура зоны {z + 1}");
                Analog(zones[z], "Pressure", 1000, 2.5, 0.2, "mbar", "Давление в зоне");
                // Служебный — для проверки исключений шаблона
                Variable(zones[z], "Temp_Diag", DataTypeIds.Int32, 10000, _ => 0);
                for (int b = 0; b < MinBurners; b++)
                    AddBurner(z);
            }

            Discrete(furnace, "DoorOpen", 500, "Окно посада открыто");

            var mill = Folder(line1, "Mill");
            for (int s = 1; s <= 4; s++)
            {
                var stand = Folder(mill, $"Stand{s:00}");
                Analog(stand, "Speed", 100, 2 + s * 0.8, 0.05, "m/s", "Скорость валков");
                Analog(stand, "Current", 500, 800 + s * 50, 30, "A", "Ток главного двигателя");
                Analog(stand, "Force", 500, 12 + s, 0.5, "MN");
                Discrete(stand, "Running", 1000);
            }

            var status = Folder(line1, "Status");
            Variable(status, "Mode", DataTypeIds.Int32, 10000, _ => 2);
            Discrete(status, "Alarm", 1000);
            // Период узла не сообщён (0) и нестандартный (2000) — проверка «период из узла»
            Analog(status, "Ambient", 0, 22, 1, "°C");
            Analog(status, "Humidity", 2000, 45, 3, "%");

            // Line2 — плоская иерархия: номер стана зашит в имя экземпляра, как у ПЛК
            var line2 = Folder(root, "Line2");
            for (int s = 1; s <= 2; s++)
            {
                var stand = Folder(line2, $"Mill_Stand{s:00}");
                Analog(stand, "Speed", 100, 3 + s, 0.05, "m/s");
                Analog(stand, "Current", 500, 700 + s * 40, 25, "A");
                // Строка — шаблон с фильтром числовых типов её не возьмёт
                Variable(stand, "Profile", DataTypeIds.String, 10000, _ => "flat");
            }

            AddPumpingStation(root);
            AddMovementControl(root);
            AddFurnaces(root);
            AddPredefinedNode(SystemContext, root);
        }
    }

    /// <summary>Добавляет горелку в зону с наименьшим их числом; все зоны полны — false.</summary>
    public string? Grow()
    {
        lock (Lock)
        {
            int z = Array.IndexOf(burners, burners.Min());
            if (burners[z] >= MaxBurners)
                return null;

            var burner = AddBurner(z);
            AddPredefinedNode(SystemContext, burner);
            return burner.NodeId.Identifier.ToString();
        }
    }

    /// <summary>Убирает последнюю горелку из зоны с наибольшим их числом; все зоны на минимуме — false.</summary>
    public string? Shrink()
    {
        lock (Lock)
        {
            int z = Array.IndexOf(burners, burners.Max());
            if (burners[z] <= MinBurners)
                return null;

            var id = new NodeId($"{zones[z].NodeId.Identifier}.Burner{burners[z]}", NamespaceIndex);
            if (Find(id) is not FolderState burner)
                return null;

            foreach (var child in Children(burner))
                signals.Remove(child.NodeId);
            zones[z].RemoveChild(burner);
            DeleteNode(SystemContext, id);
            burners[z]--;
            return id.Identifier.ToString();
        }
    }

    /// <summary>Записывает значения переменных, у которых подошёл период.</summary>
    public void Update(DateTime now)
    {
        lock (Lock)
        {
            foreach (var s in signals.Values)
            {
                if (now < s.Next)
                    continue;

                s.Next = now.AddMilliseconds(s.Period > 0 ? s.Period : 1000);
                s.Variable.Value = s.Value(now);
                s.Variable.Timestamp = now;
                s.Variable.ClearChangeMasks(SystemContext, false);
            }
        }
    }

    void AddPumpingStation(FolderState root)
    {
        var station = Folder(root, "PumpingStation");
        var start = DateTime.UtcNow;
        PumpingCycle Cycle(DateTime now) => new(Math.Max(0, (now - start).Ticks / TimeSpan.TicksPerSecond));

        Variable(station, "AutoMode", DataTypeIds.Boolean, 1000,
            t => (long)((t - start).TotalSeconds / 600) % 2 == 0, "Автоматический режим");
        Variable(station, "DutyPump", DataTypeIds.Int32, 1000, t => Cycle(t).DutyPump, "Номер основного насоса");
        Variable(station, "FlowM3h", DataTypeIds.Double, 1000, t => Cycle(t).Flow, "Расход на выходе, м³/ч");

        var tank = Folder(station, "Tank");
        Variable(tank, "LevelPct", DataTypeIds.Double, 1000, t => Math.Round(Cycle(t).Level, 1), "Уровень воды, %");
        Variable(tank, "LevelLow", DataTypeIds.Boolean, 1000, t => Cycle(t).Level <= 24, "Нижний уровень");
        Variable(tank, "LevelHigh", DataTypeIds.Boolean, 1000, t => Cycle(t).Level >= 80, "Верхний уровень");

        foreach (int number in new[] { 1, 2 })
        {
            var pump = Folder(station, $"Pump{number:00}");
            Variable(pump, "RunCmd", DataTypeIds.Boolean, 1000, t => Cycle(t).RunCmd(number), "Команда пуска");
            Variable(pump, "Running", DataTypeIds.Boolean, 1000, t => Cycle(t).Running(number), "Подтверждение работы");
            Variable(pump, "Fault", DataTypeIds.Boolean, 1000, t => Cycle(t).Fault(number), "Авария насоса");
            Variable(pump, "State", DataTypeIds.Int32, 1000, t => Cycle(t).State(number), "Состояние насоса: 0 — остановлен, 1 — пуск, 2 — работа, 3 — останов, 4 — авария, 5 — ручной режим");
            Variable(pump, "CurrentA", DataTypeIds.Double, 1000, t => Cycle(t).Current(number), "Ток двигателя, А");
        }
    }

    void AddMovementControl(FolderState root)
    {
        const int period = 100;
        var movement = Folder(root, "MovementControl");
        var start = DateTime.UtcNow;
        MovementCycle Cycle(DateTime now) => new(Math.Max(0, (now - start).TotalSeconds));

        var rollerConveyor = Folder(movement, "RollerConveyor");
        Variable(rollerConveyor, "Running", DataTypeIds.Boolean, period, t => Cycle(t).RollerRunning, "Рольганг в работе");
        Variable(rollerConveyor, "PipePresentCenter", DataTypeIds.Boolean, period, t => Cycle(t).PipeAtRollerCenter, "Труба на центральном датчике рольганга");
        Variable(rollerConveyor, "PipePresentEnd", DataTypeIds.Boolean, period, t => Cycle(t).PipeAtRollerEnd, "Труба на конечном датчике рольганга");
        Analog(rollerConveyor, "Speed", period, t => Cycle(t).RollerSpeed, "m/s", "Скорость рольганга");

        var transfer = Folder(movement, "Transfer");
        Variable(transfer, "Running", DataTypeIds.Boolean, period, t => Cycle(t).TransferRunning, "Перекладыватель в работе");
        Analog(transfer, "Speed", period, t => Cycle(t).TransferSpeed, "m/s", "Скорость перекладывателя");

        var conveyor = Folder(movement, "Conveyor");
        Variable(conveyor, "Running", DataTypeIds.Boolean, period, t => Cycle(t).ConveyorRunning, "Транспортёр в работе");
        Variable(conveyor, "PipePresent", DataTypeIds.Boolean, period, t => Cycle(t).PipeAtConveyor, "Труба на датчике транспортёра");
    }

    void AddFurnaces(FolderState root)
    {
        const int furnaceCount = 5, zonesPerFurnace = 6, pyrometersPerZone = 2;
        const int pyrometerCount = furnaceCount * zonesPerFurnace * pyrometersPerZone;
        const int period = 500;
        const double waveSeconds = 60;

        var furnaces = Folder(root, "Furnaces");
        var start = DateTime.UtcNow;
        int index = 0;
        for (int f = 1; f <= furnaceCount; f++)
        {
            var furnace = Folder(furnaces, $"Furnace{f:00}");
            for (int z = 1; z <= zonesPerFurnace; z++)
            {
                var zone = Folder(furnace, $"Zone{z:00}");
                double nominal = 800 + (z - 1) * 50 + (f - 1) * 5;
                for (int p = 1; p <= pyrometersPerZone; p++)
                {
                    double amplitude = 5 + index * 0.5;
                    // Шаг 17 даёт каждому пирометру свою фазу и разносит фазы пары в зоне.
                    double phase = Math.Tau * (index * 17 % pyrometerCount) / pyrometerCount;
                    Analog(zone, $"Pyrometer{p:00}", period,
                        t => Math.Round(nominal + amplitude * Math.Sin(Math.Tau * (t - start).TotalSeconds / waveSeconds + phase), 2),
                        "°C", $"Температура. Печь {f:00}, зона {z:00}, пирометр {p:00}");
                    index++;
                }
            }
        }
    }

    FolderState AddBurner(int z)
    {
        int n = ++burners[z];
        var burner = Folder(zones[z], $"Burner{n}");
        Analog(burner, "Temp", 1000, 1250 + n * 5, 20, "°C", "Температура факела");
        Analog(burner, "GasFlow", 500, 80 + n * 3, 4, "m3/h", "Расход газа");
        Discrete(burner, "Flame", 500);
        return burner;
    }

    static IEnumerable<BaseInstanceState> Children(NodeState node)
    {
        var list = new List<BaseInstanceState>();
        node.GetChildren(null, list);
        return list;
    }

    FolderState Folder(FolderState? parent, string name)
    {
        string path = parent is null ? name : $"{parent.NodeId.Identifier}.{name}";
        var folder = new FolderState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypes.Organizes,
            TypeDefinitionId = ObjectTypeIds.FolderType,
            NodeId = new NodeId(path, NamespaceIndex),
            BrowseName = new QualifiedName(name, NamespaceIndex),
            DisplayName = name,
            EventNotifier = EventNotifiers.None,
        };
        parent?.AddChild(folder);
        return folder;
    }

    void Analog(FolderState parent, string name, int period, double nominal, double noise, string unit, string? description = null)
    {
        double phase = random.NextDouble() * Math.PI * 2;
        Analog(parent, name, period,
            t => Math.Round(nominal + noise * Math.Sin(t.TimeOfDay.TotalSeconds / 20 + phase) + noise * 0.3 * (Random.Shared.NextDouble() - 0.5), 3),
            unit, description);
    }

    void Analog(FolderState parent, string name, int period, Func<DateTime, double> value, string unit, string? description)
    {
        var variable = Variable(parent, name, DataTypeIds.Double, period, t => value(t), description);
        variable.AddChild(new PropertyState<EUInformation>(variable)
        {
            SymbolicName = BrowseNames.EngineeringUnits,
            ReferenceTypeId = ReferenceTypeIds.HasProperty,
            TypeDefinitionId = VariableTypeIds.PropertyType,
            NodeId = new NodeId(variable.NodeId.Identifier + "." + BrowseNames.EngineeringUnits, NamespaceIndex),
            BrowseName = BrowseNames.EngineeringUnits,
            DisplayName = BrowseNames.EngineeringUnits,
            DataType = DataTypeIds.EUInformation,
            ValueRank = ValueRanks.Scalar,
            AccessLevel = AccessLevels.CurrentRead,
            UserAccessLevel = AccessLevels.CurrentRead,
            Value = new EUInformation(unit, NamespaceUri),
        });
    }

    void Discrete(FolderState parent, string name, int period, string? description = null)
    {
        double phase = random.NextDouble() * 60;
        Variable(parent, name, DataTypeIds.Boolean, period, t => (t.TimeOfDay.TotalSeconds + phase) % 60 < 45, description);
    }

    /// <param name="description">Описание узла; null — не задано: проверка отката шаблона на DisplayName</param>
    BaseDataVariableState Variable(FolderState parent, string name, NodeId dataType, int period, Func<DateTime, object> value, string? description = null)
    {
        var now = DateTime.UtcNow;
        var variable = new BaseDataVariableState(parent)
        {
            SymbolicName = name,
            ReferenceTypeId = ReferenceTypes.Organizes,
            TypeDefinitionId = VariableTypeIds.BaseDataVariableType,
            NodeId = new NodeId($"{parent.NodeId.Identifier}.{name}", NamespaceIndex),
            BrowseName = new QualifiedName(name, NamespaceIndex),
            DisplayName = name,
            Description = description is null ? null : new LocalizedText("ru", description),
            DataType = dataType,
            ValueRank = ValueRanks.Scalar,
            AccessLevel = AccessLevels.CurrentRead,
            UserAccessLevel = AccessLevels.CurrentRead,
            MinimumSamplingInterval = period,
            Value = value(now),
            StatusCode = StatusCodes.Good,
            Timestamp = now,
        };
        parent.AddChild(variable);
        signals[variable.NodeId] = new Signal(variable, period, value);
        return variable;
    }

    sealed class Signal(BaseDataVariableState variable, int period, Func<DateTime, object> value)
    {
        public BaseDataVariableState Variable { get; } = variable;
        public int Period { get; } = period;
        public Func<DateTime, object> Value { get; } = value;
        public DateTime Next { get; set; }
    }
}
