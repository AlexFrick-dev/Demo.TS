using Demo.MES.TS.Simulator.Model;
using Opc.Ua;
using Opc.Ua.Server;

namespace Demo.MES.TS.Simulator.Server;

/// <summary>Сервер OPC UA симулятора с одним менеджером узлов — моделью участка.</summary>
public sealed class SimulatorServer(PlantModel model) : StandardServer
{
    public SimulatorNodeManager? NodeManager { get; private set; }

    protected override MasterNodeManager CreateMasterNodeManager(IServerInternal server, ApplicationConfiguration configuration)
    {
        NodeManager = new SimulatorNodeManager(server, configuration, model);
        return new MasterNodeManager(server, configuration, null, NodeManager);
    }

    protected override ServerProperties LoadServerProperties() => new()
    {
        ManufacturerName = "ATISSA",
        ProductName = "Demo.MES.TS Simulator",
        ProductUri = "urn:atissa:demo:ts",
        SoftwareVersion = Utils.GetAssemblySoftwareVersion(),
        BuildNumber = Utils.GetAssemblyBuildNumber(),
        BuildDate = Utils.GetAssemblyTimestamp(),
    };
}
