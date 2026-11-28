using System.Diagnostics;
using System.IO;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task PcbVisualAsync()
    {
        await Login("neko-su");
        foreach(var item in new[]{(Name:"pcb-a",Label:"S3",Duration:DispensingTiming.SpringMs),(Name:"pcb-b",Label:"A2",Duration:7500)})
        {
            var slot=(await Model.Work(token=>Runtime.Market.GetSlotsAsync(token))).Single(row=>row.Label==item.Label);
            var wallet=await Wallet();var commands=Runtime.Serial!.Counters.Sum(board=>board.ActuationCommands);
            await Save(item.Name+"-ready.json",new{Pid=Environment.ProcessId,Slot=slot,DurationMs=item.Duration,ExpectedRgba="00FF00FF",Scope="One authorized empty-slot test through actual service; no purchase, financial or stocked-content operation"});
            var wait=Stopwatch.StartNew();while(!File.Exists(Path.Combine(output,item.Name+".go"))&&wait.Elapsed<TimeSpan.FromSeconds(60))await Task.Delay(50);
            if(!File.Exists(Path.Combine(output,item.Name+".go")))throw new CheckFailure("Native board capture gate not released");
            await Task.Delay(150);var started=DateTimeOffset.UtcNow;
            var result=await Model.Work(token=>Runtime.Market.TestEmptySlotAsync(Model.Context("Authorized empty-slot green/expiry observation "+item.Name),slot.SlotId,slot.Revision,token));
            var readback=item.Name=="pcb-b"?await Model.Work(token=>Runtime.Serial.ReadLockerIndicatorAsync(slot.Address,token)):null;
            await Check(item.Name+"-accepted-green-duration",result.Value?.Outcome==HardwareOutcome.Accepted&&Runtime.Serial.Counters.Sum(board=>board.ActuationCommands)==commands+1&&(item.Name!="pcb-b"||readback is{On:true,Rgba:0x00ff00ff,RemainingMs:>0 and <=7500}),new{StartedUtc=started,Result=result,StateReadback=readback,DurationMs=item.Duration,Runtime.Serial.Counters,app.SerialObservations,Scope=item.Name=="pcb-a"?"ACK only until separate actual native LED frame is observed; SYS STAT is not LED readback":"Actual documented GET_STATE read-only frame supplements native LED capture"});
            await Task.Delay(item.Duration+400);
            var expired=item.Name=="pcb-b"?await Model.Work(token=>Runtime.Serial.ReadLockerIndicatorAsync(slot.Address,token)):null;
            await Check(item.Name+"-expiry-no-extra-command",(await Wallet())==wallet&&Runtime.Serial.Counters.Sum(board=>board.ActuationCommands)==commands+1&&(item.Name!="pcb-b"||expired is{On:false,Rgba:0,RemainingMs:0}),new{Utc=DateTimeOffset.UtcNow,ExpiredStateReadback=expired,OriginalDurationMs=item.Duration,Wallet=await Wallet(),Runtime.Serial.Counters,Scope="No extension, retry or second LED_SET/LIGHT; native after-expiry capture remains separate"});
            await Save(item.Name+"-expired.ready.json",new{Utc=DateTimeOffset.UtcNow});
            wait.Restart();while(!File.Exists(Path.Combine(output,item.Name+".captured"))&&wait.Elapsed<TimeSpan.FromSeconds(60))await Task.Delay(50);
        }
        await Converge();
    }
}

