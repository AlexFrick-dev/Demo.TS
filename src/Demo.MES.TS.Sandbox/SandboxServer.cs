using Opc.Ua;
using Opc.Ua.Server;

namespace Demo.MES.TS.Sandbox;

/// <summary>Сервер OPC UA песочницы с одним менеджером узлов.</summary>
public sealed class SandboxServer : StandardServer
{
    public SandboxNodeManager? NodeManager { get; private set; }

    protected override MasterNodeManager CreateMasterNodeManager(IServerInternal server, ApplicationConfiguration configuration)
    {
        NodeManager = new SandboxNodeManager(server, configuration);
        return new MasterNodeManager(server, configuration, null, NodeManager);
    }

    protected override ServerProperties LoadServerProperties() => new()
    {
        ManufacturerName = "ATISSA",
        ProductName = "Demo.MES.TS Sandbox",
        ProductUri = "urn:atissa:demo:ts",
        SoftwareVersion = Utils.GetAssemblySoftwareVersion(),
        BuildNumber = Utils.GetAssemblyBuildNumber(),
        BuildDate = Utils.GetAssemblyTimestamp(),
    };
}
