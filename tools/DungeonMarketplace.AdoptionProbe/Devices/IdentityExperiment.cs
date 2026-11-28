using System.Collections.Concurrent;
using System.Reflection;
using System.Text;
using DungeonMarketplace.Integrations;
using NekoLib.Devices.Core.Abstractions;
using NekoLib.Devices.Core.Engine;
using NekoLib.Devices.Core.Transport;

namespace DungeonMarketplace.AdoptionProbe;

internal static class IdentityExperiment
{
    internal static async Task<object> Run(string emulatorIdentity)
    {
        // The caller starts and owns the verified release process; this tool owns only its transports.
        var fields = emulatorIdentity.Split('|');
        Program.Require(fields.Length == 2 && int.TryParse(fields[0], out _), "Provide the owned emulator PID and verified executable path.");
        using var process = System.Diagnostics.Process.GetProcessById(int.Parse(fields[0]));
        var path = Path.GetFullPath(fields[1]);
        Program.Require(process.MainModule!.FileName.Equals(path, StringComparison.OrdinalIgnoreCase) && Program.Hash(path) == "6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477", "Identification is restricted to the exact verified owned release emulator.");
        var results = new List<object>();
        foreach (var board in new[] { "A", "B" })
        {
            await using var serial = new SerialCommTransport();
            var wrapped = DispatchProxy.Create<ICommTransport, ObservedTransport>();
            var trace = (ObservedTransport)(object)wrapped; trace.Inner = serial;
            var protocol = new IdentityProtocol(board);
            var log = new ConcurrentQueue<object>();
            var engine = new HardwareEngine(wrapped, protocol) { Log = (level, message) => log.Enqueue(new { Utc = DateTimeOffset.UtcNow, Level = level.ToString(), Message = message }) };
            var operations = new[] { new HardwareOperation { Operation = "identify" }, new HardwareOperation { Operation = "identify" } };
            var responses = await Task.WhenAll(operations.Select(operation => engine.SendAsync(operation, 2000)));
            Program.Require(responses.All(response => response.Success && response.Failure is null), "Both gated identification queries must parse the exact documented board identity.");
            var calls = trace.Calls.ToArray();
            Program.Require(calls.Count(call => call.Method == "ReadAll" && call.QuietMs == 50) == 2 && calls.Count(call => call.Method == "Write" && call.Hex is not null) == 2, "Engine must issue exactly two identity writes and use the documented fixed 50ms quiet read.");
            var writes = calls.Where(call => call.Method == "Write" && call.Hex is not null).ToArray();
            Program.Require(writes.All(call => board == "A" ? call.Hex == Convert.ToHexString(PcbAProtocol.IdentityRequest()) : Convert.FromHexString(call.Hex!)[4] == 0x12), "No light or withdrawal command is permitted in the experiment.");
            results.Add(new { Board = board, Port = protocol.PortConfig.PortName, Passed = true, ConcurrentCallerCount = 2, Calls = calls, Logs = log.ToArray(), Responses = responses.Select(response => new { response.Success, response.Status, RawHex = Convert.ToHexString(response.RawBytes ?? []), response.Elapsed }), ReadOnlyIdentityTx = 2, ActuationTx = 0 });
        }
        return new { Passed = true, EmulatorPid = process.Id, EmulatorPath = path, EmulatorSha256 = Program.Hash(path), Results = results, ActuationTx = 0, DatabaseCommands = 0,
            Decision = "Experiment only. Engine owns configuration/open/gate/send/read/parse/log forwarding; consumer owns correlation, durable journal, eligibility, retries prohibition and Unknown holds. Withdrawal adapter remains unchanged." };
    }
    private sealed class IdentityProtocol(string board) : IHardwareProtocol
    {
        private byte _sequence = 20;
        public ControllerModel Model => ControllerModel.ControllerRaw;
        public SerialConfig PortConfig { get; } = SerialPairProbe.Configuration(board == "A" ? "COM6" : "COM3");
        public byte[] BuildCommand(HardwareOperation operation)
        {
            if (operation.Operation != "identify") throw new InvalidOperationException("Identification only.");
            var sequence = ++_sequence; operation.Args["sequence"] = sequence;
            return board == "A" ? PcbAProtocol.IdentityRequest() : PcbBProtocol.IdentityRequest(sequence);
        }
        public HardwareResponse ParseResponse(byte[]? reply, HardwareOperation operation)
        {
            var bytes = reply ?? []; bool valid;
            if (board == "A") { var decoder = new PcbAReplyDecoder(); var frames = decoder.Feed(bytes); valid = frames.Count == 1 && frames[0].IsIdentity && !decoder.HasPartial; }
            else { var decoder = new PcbBReplyDecoder(); var frames = decoder.Feed(bytes); valid = frames.Count == 1 && frames[0].IsIdentity((byte)operation.Args["sequence"]) && bytes.Length == frames[0].Data.Length + 7; }
            return new HardwareResponse { Success = valid, Status = valid ? "VerifiedIdentity" : "InvalidIdentity", RawBytes = bytes, RawText = board == "A" ? Encoding.ASCII.GetString(bytes) : "", Request = operation };
        }
    }
}
public class ObservedTransport : DispatchProxy
{
    internal ICommTransport Inner = null!;
    internal ConcurrentQueue<TransportCall> Calls { get; } = new();
    protected override object? Invoke(MethodInfo? targetMethod, object?[]? args)
    {
        var method = targetMethod!; args ??= [];
        var quiet = method.Name == "ReadAll" ? (int?)args[1] : null;
        var hex = method.Name == "Write" && args[0] is byte[] bytes ? Convert.ToHexString(bytes.AsSpan((int)args[1]!, (int)args[2]! < 0 ? bytes.Length - (int)args[1]! : (int)args[2]!)) : null;
        Calls.Enqueue(new(DateTimeOffset.UtcNow, method.Name, quiet, hex));
        try { return method.Invoke(Inner, args); }
        catch (TargetInvocationException exception) { System.Runtime.ExceptionServices.ExceptionDispatchInfo.Capture(exception.InnerException!).Throw(); throw; }
    }
}
public sealed record TransportCall(DateTimeOffset Utc, string Method, int? QuietMs, string? Hex);
