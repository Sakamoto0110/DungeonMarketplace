using System.Collections.Concurrent;
using System.Diagnostics;
using System.IO;
using System.Security.Cryptography;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Desktop;
using DungeonMarketplace.Integrations;

var originalEvidence = @"C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-fresh-demo\operator-followup\final09-own";
var evidence = Path.Combine(originalEvidence, "service-attempt02");
var data = @"C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-judge-operator-20261125-01";
var publication = @"C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261125-09";
var emulatorPath = @"C:\Users\Nekovih\dev\DungeonMarketplace\work\integrations\emulator-v1.2.1\NekoPcbEmulator.App.exe";
var json = new JsonSerializerOptions { WriteIndented = true };
void Save(string name, object value) => File.WriteAllText(Path.Combine(evidence, name + ".json"), JsonSerializer.Serialize(value, json));
if (!Directory.Exists(evidence) || !Path.GetFileName(data).Equals("functional-judge-operator-20261125-01")) throw new Exception("Evidence/fixture guard");
if (Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(Path.Combine(publication, "DungeonMarketplace.Desktop.dll")))) != "D4C2A64E56A9C03C4D436E0290BC2AF2EB802932B3DFA1A4EFB065CF9936ABCA") throw new Exception("Artifact hash guard");
if (Convert.ToHexString(SHA256.HashData(File.ReadAllBytes(emulatorPath))) != "6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477") throw new Exception("Emulator hash guard");
if (Process.GetProcessesByName("DungeonMarketplace.Desktop").Length != 0 || Process.GetProcessesByName("NekoPcbEmulator.App").Length != 0) throw new Exception("Runtime ownership guard");
if (args.SequenceEqual(new[] { "--sync-only" }))
{
    var syncWire = new ConcurrentQueue<SerialTraffic>();
    var syncRuntime = await DemoRuntime.OpenAsync(data, null, transportObserver:syncWire.Enqueue, enableDevelopmentTools:false);
    try
    {
        var beforeSlots=await syncRuntime.Market.GetSlotsAsync();
        var ticks=new List<object>(); var complete=false;
        for(var index=0;index<12;index++)
        {
            var tick=await syncRuntime.Sync.TickAsync(); ticks.Add(tick);
            if(tick.PendingCount==0 && tick.ConflictCount==0){complete=true;break;}
        }
        Save("service-sync-only",new {Utc=DateTimeOffset.UtcNow,Passed=complete,ProgrammaticNormalService=true,NoWpf=true,NoEmulator=true,NoSerialAdapter=syncRuntime.Serial is null,DevelopmentTools=syncRuntime.DevelopmentToolsEnabled,Ticks=ticks,TransportEvents=syncWire.ToArray(),BeforeSlots=beforeSlots,AfterSlots=await syncRuntime.Market.GetSlotsAsync()});
        return complete?0:1;
    }
    finally {await syncRuntime.DisposeAsync();Save("service-sync-only-closed",new {Utc=DateTimeOffset.UtcNow,ProvidersDisposed=true,NoEmulatorStarted=true});}
}
var wire = new ConcurrentQueue<SerialTraffic>();
var steps = new List<object>();
Process? emulator = null;
DemoRuntime? runtime = null;
Exception? failure = null;
try
{
    var start = new ProcessStartInfo(emulatorPath) { UseShellExecute = false, CreateNoWindow = true, WindowStyle = ProcessWindowStyle.Hidden, RedirectStandardOutput = true, RedirectStandardError = true };
    foreach (var arg in new[] { "--serial", "--com-a", "COM5", "--com-b", "COM4", "--power", "all", "--no-main" }) start.ArgumentList.Add(arg);
    start.Environment.Remove("NEKOLIB_SQLSERVER_PASSWORD"); start.Environment.Remove("SQLCMDPASSWORD");
    emulator = Process.Start(start) ?? throw new Exception("Emulator start failed");
    var stdout = emulator.StandardOutput.ReadToEndAsync(); var stderr = emulator.StandardError.ReadToEndAsync();
    await Task.Delay(1200);
    runtime = await DemoRuntime.OpenAsync(data, emulator.Id, transportObserver: wire.Enqueue, enableDevelopmentTools: false);
    Save("service-start", new { Utc = DateTimeOffset.UtcNow, Pid = Environment.ProcessId, EmulatorPid = emulator.Id, DevelopmentTools = runtime.DevelopmentToolsEnabled, runtime.BoardReadiness });
    // Reopening conservatively restores one full last-accepted cycle. Let that
    // real finite interval expire; never alter or clear the retained journal.
    await Task.Delay(8000);
    var before = await runtime.Market.GetSlotsAsync(); Save("service-slots-before", before);
    var login = await runtime.Market.LoginAsync("neko-su", 123456.ToString());
    if (login.Code != ResultCode.Succeeded || login.Value is null) throw new Exception("Synthetic SU login failed");
    var session = login.Value;
    using var native = JsonDocument.Parse(File.ReadAllText(Path.Combine(originalEvidence, "after-s4-native-external.json")));
    var allocation = native.RootElement.GetProperty("Local").GetProperty("AuditRow").EnumerateArray().Single(row => row.GetProperty("Kind").GetString() == "PhysicalPositionAllocation");
    var context = new CommandContext(Guid.Parse(allocation.GetProperty("OperationId").GetString()!), session.SessionId, allocation.GetProperty("Reason").GetString()!);
    var s4 = before.Single(slot => slot.Label == "S4");
    var replay = await runtime.Market.AllocatePhysicalPositionAsync(context, new(DispensingKind.Spring, 3), s4.ProductId!.Value, s4.Capacity);
    var conflict = await runtime.Market.AllocatePhysicalPositionAsync(context, new(DispensingKind.Spring, 3), s4.ProductId.Value, s4.Capacity + 1);
    steps.Add(new { Step = "NativeS4SameOperationReplayAndChangedParameter", Replay = replay.Code.ToString(), SameSlot = replay.Value?.SlotId == s4.SlotId, Conflict = conflict.Code.ToString(), Slots = (await runtime.Market.GetSlotsAsync()).Count });
    if (replay.Code != ResultCode.Succeeded || replay.Value?.SlotId != s4.SlotId || conflict.Code != ResultCode.OperationConflict) throw new Exception("Allocation replay guard failed");
    var op = await runtime.Market.LoginAsync("neko-op", 123456.ToString());
    if (op.Value is null) throw new Exception("Synthetic Operator login failed");
    var denied = await runtime.Market.AllocatePhysicalPositionAsync(new(Guid.NewGuid(), op.Value.SessionId, "Independent forbidden Operator allocation"), new(DispensingKind.Spring, 4), s4.ProductId.Value, 10);
    var deniedLed = await runtime.Market.DiagnoseEmulatorAsync(new(Guid.NewGuid(), op.Value.SessionId, "Independent forbidden Operator diagnostic"), [new(DispensingKind.Spring, 0)]);
    runtime.Market.Logout(op.Value.SessionId);
    steps.Add(new { Step = "PersistedOperatorDenials", Allocation = denied.Code.ToString(), Diagnostic = deniedLed.Code.ToString() });
    if (denied.Code != ResultCode.Forbidden || deniedLed.Code != ResultCode.Forbidden) throw new Exception("Role boundary failed");
    using var cancel = new CancellationTokenSource();
    var diagnosticContext = new CommandContext(Guid.NewGuid(), session.SessionId, "Independent real-COM partial cancellation after first accepted pulse");
    var observed = new List<EmulatorDiagnosticPulse>();
    var result = await runtime.Market.DiagnoseEmulatorAsync(diagnosticContext, [new(DispensingKind.Spring, 0), new(DispensingKind.Spring, 1), new(DispensingKind.Spring, 2)], pulse => { observed.Add(pulse); if (pulse.Delivery == IndicatorDelivery.Accepted) cancel.Cancel(); }, cancel.Token);
    Save("service-cancel-result", new { Utc=DateTimeOffset.UtcNow, Context=diagnosticContext, Code=result.Code.ToString(), result.Value, Progress=observed });
    if (result.Code != ResultCode.Cancelled || result.Value is not { Cancelled:true, Pulses.Count:1 } || result.Value.Pulses[0].Delivery != IndicatorDelivery.Accepted) throw new Exception("Partial cancellation boundary failed");
    var replayDiag = await runtime.Market.DiagnoseEmulatorAsync(diagnosticContext, [new(DispensingKind.Spring, 0), new(DispensingKind.Spring, 1), new(DispensingKind.Spring, 2)]);
    var changedDiag = await runtime.Market.DiagnoseEmulatorAsync(diagnosticContext, [new(DispensingKind.Spring, 1)]);
    var busy = await runtime.Market.GetSlotsAsync();
    steps.Add(new { Step="PartialCancellationReplayAndBusy", Replay=replayDiag.Code.ToString(), Changed=changedDiag.Code.ToString(), FirstPulseBusy=busy.Single(slot=>slot.Label=="S1").Busy, DiagnosticTx=wire.Count(row=>row.Direction=="TX"&&row.Purpose=="EmulatorDiagnostic") });
    if (replayDiag.Code != ResultCode.AlreadyResolved || changedDiag.Code != ResultCode.OperationConflict || !busy.Single(slot=>slot.Label=="S1").Busy) throw new Exception("Replay/interlock guard failed");
    runtime.Market.Logout(session.SessionId);
    steps.Add(new { Step="CoreLogout", SessionRemoved=runtime.Market.GetSession(session.SessionId) is null });
    Save("service-slots-before-dispose", busy);
    var disposeClock=Stopwatch.StartNew(); var disposeUtc=DateTimeOffset.UtcNow;
    await runtime.DisposeAsync(); runtime=null; disposeClock.Stop();
    steps.Add(new { Step="FinitePulseDisposeDrain", StartedUtc=disposeUtc, CompletedUtc=DateTimeOffset.UtcNow, ElapsedMs=disposeClock.Elapsed.TotalMilliseconds, ExpectedSafeUntil=result.Value.BusyUntilUtc, CompletedAfterSafeUntil=DateTimeOffset.UtcNow>=result.Value.BusyUntilUtc });
    if (DateTimeOffset.UtcNow<result.Value.BusyUntilUtc || wire.Count(row=>row.Direction=="TX"&&row.Purpose=="EmulatorDiagnostic")!=1) throw new Exception("Drain/wire count failed");
    emulator.Kill(); await emulator.WaitForExitAsync();
    Save("service-emulator-closure", new { Utc=DateTimeOffset.UtcNow, Pid=emulator.Id, Exited=emulator.HasExited, RuntimeDisposedFirst=true, RawStreamsPersisted=false, StdoutCharacters=(await stdout).Length, StderrCharacters=(await stderr).Length });
}
catch(Exception exception) { failure=exception; Save("service-failure",new { Utc=DateTimeOffset.UtcNow,Type=exception.GetType().Name,SafeMessage=exception.Message }); }
finally
{
    if(runtime is not null) await runtime.DisposeAsync();
    if(emulator is not null&&!emulator.HasExited) { emulator.Kill(); await emulator.WaitForExitAsync(); }
    Save("service-wire",wire.ToArray()); Save("service-steps",steps); Save("service-completion",new {Utc=DateTimeOffset.UtcNow,Passed=failure is null,NoProductEdits=true,ProgrammaticNormalService=true,NativeUiInput=false,PhysicalTouch=false});
}
return failure is null?0:1;
