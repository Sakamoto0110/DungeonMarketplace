using System.Text.Json;

namespace DungeonMarketplace.Qualification;

public sealed record BridgeAssemblyIdentity(string Path, string Sha256, string LoadedModuleVersionId);

public sealed class BridgeLease
{
    public int Pid { get; set; }
    public string Executable { get; set; } = "";
    public string ExecutableSha256 { get; set; } = "";
    public string PipeName { get; set; } = "";
    public string Capability { get; set; } = "";
    public string RunDirectory { get; set; } = "";
    public string Fixture { get; set; } = "";
    public string TerminalId { get; set; } = "";
    public IReadOnlyList<BridgeAssemblyIdentity> ManagedAssemblies { get; set; } = [];
    public override string ToString() => "Protected qualification bridge lease [REDACTED]";
}

public sealed class BridgeRequest
{
    public string Capability { get; set; } = "";
    public Guid RequestId { get; set; }
    public string Operation { get; set; } = "";
    public JsonElement Arguments { get; set; }
    public override string ToString() => "Qualification request [REDACTED]";
}

public sealed record BridgeReply(bool Ok, string Code, Guid RequestId, int Pid, long Sequence, JsonElement Data);
