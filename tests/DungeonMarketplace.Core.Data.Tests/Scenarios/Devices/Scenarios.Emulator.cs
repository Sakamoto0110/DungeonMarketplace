using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;
using DungeonMarketplace.Integrations;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class SwitchedBoard:IBoardAdapter
{
    internal IBoardAdapter? Target;
    public Task<BoardStatus> ProbeAsync(string boardId,CancellationToken token=default)=>Target!.ProbeAsync(boardId,token);
    public Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work,CancellationToken token=default)=>Target!.ActuateOnceAsync(work,token);
}
internal static class OwnedWindowMetadata
{
    private delegate bool Callback(IntPtr window,IntPtr parameter);
    [DllImport("user32.dll")]private static extern bool EnumWindows(Callback callback,IntPtr parameter);
    [DllImport("user32.dll")]private static extern uint GetWindowThreadProcessId(IntPtr window,out uint process);
    [DllImport("user32.dll")]private static extern bool IsWindowVisible(IntPtr window);
    [DllImport("user32.dll",CharSet=CharSet.Unicode)]private static extern int GetWindowText(IntPtr window,StringBuilder text,int maximum);
    [DllImport("user32.dll")]private static extern bool GetWindowRect(IntPtr window,out Rect rectangle);
    [StructLayout(LayoutKind.Sequential)]private struct Rect{public int Left,Top,Right,Bottom;}
    internal static object[] Read(int pid)
    {
        var rows=new List<object>();EnumWindows((window,_)=>{GetWindowThreadProcessId(window,out var owner);if(owner!=(uint)pid||!IsWindowVisible(window))return true;var title=new StringBuilder(512);GetWindowText(window,title,512);GetWindowRect(window,out var rect);rows.Add(new{Pid=pid,Hwnd=window.ToInt64(),Title=title.ToString(),rect.Left,rect.Top,rect.Right,rect.Bottom});return true;},IntPtr.Zero);return rows.ToArray();
    }
}
internal static partial class Scenarios
{
    internal static string EmulatorInputPath="";
    internal static IReadOnlyList<Scenario> EmulatorCases=>[new("I-EMULATOR","Verified real emulator serial Spring/Locker through durable services",EmulatorAsync)];
    private static async Task<object> EmulatorAsync(string root,SqlFixture sql)
    {
        using var input=JsonDocument.Parse(await File.ReadAllTextAsync(EmulatorInputPath));var exe=input.RootElement.GetProperty("Executable").GetString()!;var expected=input.RootElement.GetProperty("ExecutableSha256").GetString()!;
        Check.Equal("0A50E2F11C5014AA49D5859F8E6FF0023796BD9191BA8DFCF4CC7E6BA39CDB39",input.RootElement.GetProperty("ArchiveSha256").GetString(),"Verified release archive provenance");
        using(var file=File.OpenRead(exe))Check.Equal(expected,Convert.ToHexString(SHA256.HashData(file)),"Exact compiled emulator input");
        using var media=new CatalogMediaCache(Path.Combine(root,"emulator-media"));using var source=new DndCatalogSource(media);var switcher=new SwitchedBoard();var clock=new SystemMarketplaceClock();
        await using var fixture=await Fixture.CreateAsync(root,"emulator-services",sql,assets:media,actualSource:source,actualBoard:switcher,actualClock:clock);
        var spring=await fixture.StockAsync(quantity:3,price:10);var locker=await fixture.StockAsync(DispensingKind.Locker,1,25);
        var start=new ProcessStartInfo(exe){UseShellExecute=false,CreateNoWindow=true,WindowStyle=ProcessWindowStyle.Hidden,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Path.GetDirectoryName(exe)!};
        foreach(var arg in new[]{"--serial","--com-a","COM5","--com-b","COM4","--power","all","--no-main"})start.ArgumentList.Add(arg);
        start.Environment.Remove("NEKOLIB_SQLSERVER_PASSWORD");start.Environment.Remove("SQLCMDPASSWORD");
        using var process=Process.Start(start)??throw new AssertionFailure("Owned emulator launch failed");var stdout=process.StandardOutput.ReadToEndAsync();var stderr=process.StandardError.ReadToEndAsync();var traffic=new List<SerialTraffic>();var firstAck=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var lockerAck=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var progressPath=Path.Combine(root,"emulator-progress.json");object[] windows=[];string? actualClr=null;var exitObserved=false;
        void Progress(string stage)=>File.WriteAllText(progressPath,JsonSerializer.Serialize(new{Utc=DateTimeOffset.UtcNow,Stage=stage,EmulatorPid=process.Id,ExecutableSha256=expected,Windows=windows,TrafficCount=traffic.Count},new JsonSerializerOptions{WriteIndented=true}));
        try
        {
            var readiness=Stopwatch.StartNew();
            while(readiness.Elapsed<TimeSpan.FromSeconds(15))
            {
                if(process.HasExited)throw new AssertionFailure("Owned emulator exited before boards became visible; exit "+process.ExitCode);
                windows=OwnedWindowMetadata.Read(process.Id);if(windows.Length==2)break;await Task.Delay(100);
            }
            Check.Equal(2,windows.Length,"Two owned emulator board windows, no launcher/modal");
            process.Refresh();actualClr=process.Modules.Cast<ProcessModule>().FirstOrDefault(module=>module.ModuleName.Equals("coreclr.dll",StringComparison.OrdinalIgnoreCase))?.FileName;
            var anchor=new ProcessSerialAnchor(process.Id,exe,expected);
            await using(var adapter=new SerialControllerAdapter([new("PCB-A","COM6",Path.Combine(root,"pcb-a-journal.json")),new("PCB-B","COM3",Path.Combine(root,"pcb-b-journal.json"))],anchor))
            {
                switcher.Target=adapter;adapter.OutsideLocalTransaction=()=>fixture.Market.Store.ActiveTransactions==0;
                adapter.Observe=row=>{lock(traffic){traffic.Add(row);File.AppendAllText(Path.Combine(root,"emulator-traffic.jsonl"),JsonSerializer.Serialize(row)+Environment.NewLine);}if(row.Direction=="RX"&&row.Purpose=="Actuation"){if(row.BoardId=="PCB-A")firstAck.TrySetResult();else lockerAck.TrySetResult();}};
                Check.True((await adapter.ProbeAsync("PCB-A")).Ready&&(await adapter.ProbeAsync("PCB-B")).Ready,"Both actual typed identities ready");Progress("TypedReady");
                var anonymous=Check.Success(await fixture.Market.QuoteAsync(Guid.Empty,spring.Slot.SlotId,1),"Anonymous selection quote remains available");
                Check.Equal(ResultCode.Unauthenticated,(await fixture.Market.PurchaseAsync(new CommandContext(Guid.NewGuid(),Guid.Empty,"Anonymous purchase denied"),anonymous)).Code,"Anonymous real-rig purchase denied");
                Check.Equal(ResultCode.InsufficientStock,(await fixture.Market.QuoteAsync(fixture.User.SessionId,spring.Slot.SlotId,4)).Code,"Requested four from three rejects before any hardware");Check.Equal(0,adapter.Counters.Sum(row=>row.ActuationCommands),"Over-stock request adds zero TX");
                var sourceProduct=(await fixture.Market.GetProductsAsync()).Single(row=>row.ProductId==spring.Product.ProductId);
                sourceProduct=Check.Success(await fixture.Market.SetPriceAsync(fixture.Context(),sourceProduct.ProductId,500,sourceProduct.Revision),"High-price negative setup");
                var unaffordable=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,spring.Slot.SlotId,3),"Display unaffordable quote without spending");
                Check.Equal(ResultCode.InsufficientCredit,(await fixture.Market.PurchaseAsync(fixture.Context(fixture.User,"Insufficient-credit purchase denied"),unaffordable)).Code,"Credit denial emits no hardware");
                sourceProduct=Check.Success(await fixture.Market.SetPriceAsync(fixture.Context(),sourceProduct.ProductId,10,sourceProduct.Revision),"Restore approved demo price");Check.Equal(0,adapter.Counters.Sum(row=>row.ActuationCommands),"Rejected preconditions sent zero actuation");
                var quote=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,spring.Slot.SlotId,3),"Real Spring quote");var context=fixture.Context(fixture.User,"Real emulator three-unit Spring");
                var buying=fixture.Market.PurchaseAsync(context,quote);await firstAck.Task.WaitAsync(TimeSpan.FromSeconds(5));Progress("FirstSpringAck");
                Check.Success(await fixture.Market.SetPriceAsync(fixture.Context(),sourceProduct.ProductId,99,sourceProduct.Revision),"Price changes after original admission");
                var purchase=Check.Success(await buying,"Real accepted Spring");Check.True(purchase.Units.All(unit=>unit.State==UnitState.Fulfilled)&&purchase.PostedTotalCredits==30,"Three original-price units fulfilled");
                Check.Equal(970L,(await fixture.WalletAsync()).PostedCredits,"Three actual ACK charges");
                var replay=Check.Success(await fixture.Market.PurchaseAsync(context,quote),"Same operation replay after live completion");Check.Equal(purchase.PurchaseId,replay.PurchaseId,"Replay original purchase identity");Check.Equal(3,adapter.Counters.Single(row=>row.BoardId=="PCB-A").ActuationCommands,"Replay sends no second sequence");
                Check.Equal(ResultCode.InsufficientStock,(await fixture.Market.QuoteAsync(fixture.User.SessionId,spring.Slot.SlotId,1)).Code,"Empty Spring denies without wire");Progress("SpringCompleted");
                var lockerQuote=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,locker.Slot.SlotId,1),"Real Locker quote");var lockerBuying=fixture.Market.PurchaseAsync(fixture.Context(fixture.User,"Real Locker opening"),lockerQuote);
                await lockerAck.Task.WaitAsync(TimeSpan.FromSeconds(5));var lockerAckWait=Stopwatch.StartNew();PurchaseSnapshot? earlyLocker=null;WalletSnapshot? earlyWallet=null;SlotSnapshot? earlySlot=null;
                while(lockerAckWait.Elapsed<TimeSpan.FromSeconds(2))
                {earlyLocker=(await fixture.Market.GetOwnHistoryAsync(fixture.User.SessionId)).SingleOrDefault(row=>row.SlotId==locker.Slot.SlotId);earlyWallet=await fixture.WalletAsync();earlySlot=(await fixture.Market.GetSlotsAsync()).Single(row=>row.SlotId==locker.Slot.SlotId);if(earlyLocker?.Units.Single().State==UnitState.Fulfilled&&earlyWallet.PostedCredits==945&&earlySlot.Busy)break;await Task.Delay(10);}
                Check.True(earlyLocker?.Units.Single().State==UnitState.Fulfilled&&earlyWallet?.PostedCredits==945&&earlySlot?.Busy==true&&!lockerBuying.IsCompleted,"Locker settles at accepted opening while 7500ms cycle is still Busy");
                var lockerSnapshot=new{Utc=DateTimeOffset.UtcNow,PurchaseId=earlyLocker!.PurchaseId,UnitState=earlyLocker.Units.Single().State.ToString(),earlyWallet!.PostedCredits,earlyWallet.HeldCredits,Busy=earlySlot!.Busy,SnapshotAfterAckMs=lockerAckWait.ElapsedMilliseconds};
                var lockerPurchase=Check.Success(await lockerBuying,"Real Locker completion");Check.Equal(UnitState.Fulfilled,lockerPurchase.Units.Single().State,"Actual accepted Locker opening fulfills without pickup sensor");Check.Equal(945L,(await fixture.WalletAsync()).PostedCredits,"Locker original-price debit once");
                Check.Equal(1,adapter.Counters.Single(row=>row.BoardId=="PCB-B").ActuationCommands,"One Locker LED_SET");
                SerialTraffic[] captured;lock(traffic)captured=traffic.ToArray();var sends=captured.Where(row=>row.BoardId=="PCB-A"&&row.Direction=="TX"&&row.Purpose=="Actuation").ToArray();var intervals=new List<double>();
                for(var index=1;index<sends.Length;index++){var ack=captured.Where(row=>row.Direction=="RX"&&row.AttemptId==sends[index-1].AttemptId).Max(row=>row.MonotonicTimestamp);var ms=Stopwatch.GetElapsedTime(ack,sends[index].MonotonicTimestamp).TotalMilliseconds;Check.True(ms>=DispensingTiming.SpringMs,"Actual ACK-based monotonic Spring pacing");intervals.Add(ms);}
                await fixture.Sync.TickAsync();var projection=await AssertConvergedAsync(fixture);Progress("StoresConverged");
                var outcome=new{EmulatorPid=process.Id,ExecutableSha256=expected,ArchiveSha256=input.RootElement.GetProperty("ArchiveSha256").GetString(),ActualCoreClr=actualClr,Ports=new[]{"A:COM6<->COM5","B:COM3<->COM4"},Baud=115200,Settings="8N1/no handshake",OwnedWindows=windows,RequestedFourFromThreeRejected=true,SpringPurchase=purchase.PurchaseId,SpringOriginalUnitPrice=10,LaterPrice=99,SpringAckToNextTxMs=intervals,LockerPurchase=lockerPurchase.PurchaseId,LockerAtAckSnapshot=lockerSnapshot,WalletPosted=945,Commands=adapter.Counters,Projection=projection,Classification="Real verified v1.2.1 emulator / paired serial / ACE+SQL / actual HTTP catalog; LED simulation only, no parcel/door sensor or Marketplace GUI"};
                await File.WriteAllTextAsync(Path.Combine(root,"emulator-outcome.json"),JsonSerializer.Serialize(outcome,new JsonSerializerOptions{WriteIndented=true}));
                return outcome;
            }
        }
        finally
        {
            if(!process.HasExited){process.Kill(true);await process.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));}exitObserved=process.HasExited;
            await Task.WhenAll(stdout,stderr).WaitAsync(TimeSpan.FromSeconds(3));
            await File.WriteAllTextAsync(Path.Combine(root,"emulator-cleanup.json"),JsonSerializer.Serialize(new{Utc=DateTimeOffset.UtcNow,Pid=process.Id,ExitObserved=exitObserved,ExitCode=process.ExitCode,Scope="Only owned emulator process terminated after adapter disposal; raw stdout/stderr not persisted; sensitive SQL routes removed from child environment"},new JsonSerializerOptions{WriteIndented=true}));
        }
    }
}

