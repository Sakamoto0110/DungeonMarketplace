using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Integrations;

namespace DungeonMarketplace.Core.Data.Tests;

internal static partial class Scenarios
{
    private static async Task<object> SerialStateAsync(string root,SqlFixture sql)
    {
        var evidence=new List<object>();
        foreach(var mode in new[]{"valid","sequence","opcode","length","crc","noise","extra","partial-tail","invalid-on"})
        {
            await using var peer=await SerialSubstitutePeer.OpenAsync("COM4",true);peer.StateModes.Enqueue(mode);
            var traffic=new List<SerialTraffic>();var journal=Path.Combine(root,"state-"+mode+".json");
            await using var adapter=new SerialControllerAdapter([new("PCB-B","COM3",journal,120)],new SyntheticSerialAnchor());adapter.Observe=traffic.Add;
            Check.True(await adapter.ReadLockerIndicatorAsync(0) is null&&peer.StateProbes==0,"State cannot establish initial readiness");
            Check.True((await adapter.ProbeAsync("PCB-B")).Ready,"Typed identity required first");
            var state=await adapter.ReadLockerIndicatorAsync(0);
            if(mode=="valid")
            {
                Check.True(state is{On:true,Rgba:0x00ff00ff,RemainingMs:1200},"Exact scripted state parsed");
                Check.True(!adapter.Counters.Single().Quarantined,"Successful state preserves prior ready link");
            }
            else
            {
                Check.True(state is null&&adapter.Counters.Single().Quarantined,"Malformed or uncorrelated state quarantines link");
                Check.True(await adapter.ReadLockerIndicatorAsync(0) is null&&peer.StateProbes==1,"Repeated state cannot rearm dirty link or send another query");
                Check.True(!(await adapter.ProbeAsync("PCB-B")).Ready,"Same anchor cannot bypass dirty state fence");
                Check.Equal(HardwareOutcome.NoEffectProven,(await adapter.ActuateOnceAsync(Work("PCB-B"))).Outcome,"Dirty-state link refuses actuation");
                using var document=JsonDocument.Parse(await File.ReadAllTextAsync(journal));Check.True(document.RootElement.GetProperty("Dirty").GetBoolean(),"Probe uncertainty persists");
            }
            Check.True(peer.ActuationCommands==0&&adapter.Counters.Single().ActuationCommands==0,"GET_STATE never actuates");
            Check.True(traffic.Any(row=>row.Direction=="TX"&&row.Purpose=="StateProbe"&&row.Hex.Contains("11",StringComparison.Ordinal)),"State query separately identified");
            evidence.Add(new{Mode=mode,State=state,Counters=adapter.Counters,StateQueries=peer.StateProbes,PeerActuations=peer.ActuationCommands,Traffic=traffic,Classification="Actual paired COM3/COM4 and explicit scripted state peer; no emulator or physical LED assertion"});
        }
        return new{Cases=evidence,Sql="Dedicated SQL fixture provisioned but not used for these transport-only cases",Gui="None"};
    }
}
