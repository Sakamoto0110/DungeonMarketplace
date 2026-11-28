using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Integrations;
using DungeonMarketplace.Core.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class DeferredWriteBoard:IBoardAdapter
{
    internal int Writes;internal bool Canceled;
    public Task<BoardStatus> ProbeAsync(string boardId,CancellationToken token=default)=>Task.FromResult(new BoardStatus(boardId,true,true,"Explicit deferred substitute",16,null));
    public async Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work,CancellationToken token=default)
    {
        try{await Task.Delay(300,token);Interlocked.Increment(ref Writes);return new(HardwareOutcome.Unknown,work.AttemptId,DateTimeOffset.UtcNow,[],"ShouldNotWriteAfterDeadline");}
        catch(OperationCanceledException){Canceled=true;throw;}
    }
}
internal static partial class Scenarios
{
    internal static IReadOnlyList<Scenario> SerialSubstituteCases=>[
        new("I-SERIAL-PEERS","Real paired COM with explicit substitute peers and persisted quarantine",SerialPeersAsync),
        new("I-SERIAL-PARTIAL","Real COM peer partial Spring through durable holds/recovery/D10",SerialPartialAsync),
        new("I-SERIAL-ACK-GAP","Real COM ACK followed by local commit failure preserves marker/evidence",SerialAckGapAsync),
        new("I-SERIAL-STATE","Read-only PCB-B state validates correlation and cannot rearm quarantine",SerialStateAsync),
        new("I-CORE-DEADLINE","Core timeout cancels adapter before deferred transport handoff",CoreDeadlineAsync)
    ];
    private static DispatchWorkItem Work(string board,int address=0)=>new(Guid.NewGuid(),Guid.NewGuid(),board,address,board=="PCB-A"?DispensingTiming.SpringMs:DispensingTiming.LockerMs,board=="PCB-A"?"PCB-A/ASCII-1.1":"PCB-B/1");
    private static async Task<object> SerialPeersAsync(string root,SqlFixture sql)
    {
        var results=new List<object>();var allTraffic=new List<SerialTraffic>();
        foreach(var binary in new[]{false,true})
        {
            var board=binary?"PCB-B":"PCB-A";var client=binary?"COM3":"COM6";var peerPort=binary?"COM4":"COM5";
            foreach(var mode in binary?new[]{"accepted","rejected","late","wrong-sequence","wrong-opcode","crc","extra"}:new[]{"accepted","rejected","late","extra"})
            {
                await using var peer=await SerialSubstitutePeer.OpenAsync(peerPort,binary);peer.Modes.Enqueue(mode);var anchor=new SyntheticSerialAnchor();
                var journal=Path.Combine(root,"serial-"+board+"-"+mode+".json");var config=new SerialBoardConfiguration(board,client,journal,100);
                await using(var adapter=new SerialControllerAdapter([config],anchor))
                {
                    adapter.Observe=allTraffic.Add;var ready=await adapter.ProbeAsync(board);Check.True(ready.Ready,"Typed identity on actual pair with substitute peer "+board);
                    var unsupported=await adapter.ActuateOnceAsync(Work(board) with{ProfileVersion="wrong-profile"});Check.Equal(HardwareOutcome.NoEffectProven,unsupported.Outcome,"Profile mismatch rejected before write");Check.Equal(0,peer.ActuationCommands,"Profile rejection adds no wire command");
                    var evidence=await adapter.ActuateOnceAsync(Work(board));var expected=mode=="accepted"?HardwareOutcome.Accepted:mode=="rejected"?HardwareOutcome.NoEffectProven:HardwareOutcome.Unknown;
                    Check.Equal(expected,evidence.Outcome,"Wire outcome "+board+" "+mode);Check.Equal(1,adapter.Counters.Single().ActuationCommands,"One command per attempt");
                    if(expected==HardwareOutcome.Unknown)
                    {
                        await Task.Delay(300);var retry=await adapter.ActuateOnceAsync(Work(board));Check.Equal(HardwareOutcome.NoEffectProven,retry.Outcome,"Unknown channel refuses a new write");Check.True(!(await adapter.ProbeAsync(board)).Ready,"Same anchor cannot rearm uncertain channel");Check.Equal(1,peer.ActuationCommands,"Late reply never triggers resend");
                        using var persisted=JsonDocument.Parse(await File.ReadAllTextAsync(journal));Check.True(persisted.RootElement.GetProperty("Dirty").GetBoolean(),"Uncertainty durably quarantined");
                    }
                    results.Add(new{Board=board,Mode=mode,Outcome=evidence.Outcome.ToString(),Commands=adapter.Counters.Single().ActuationCommands,Probes=adapter.Counters.Single().ReadOnlyProbes,PeerCommands=peer.ActuationCommands,PeerAccepted=peer.Accepted,Classification="Real paired COM / substitute scripted peer; no corrected emulator claim"});
                }
                if(mode=="accepted")
                {
                    await using var reconnected=new SerialControllerAdapter([config],anchor);reconnected.Observe=allTraffic.Add;Check.True((await reconnected.ProbeAsync(board)).Ready,"Clean ordered reconnect allowed");
                    using var cancel=new CancellationTokenSource(60);var before=peer.ActuationCommands;var result=await reconnected.ActuateOnceAsync(Work(board),cancel.Token);Check.Equal(HardwareOutcome.NoEffectProven,result.Outcome,"Pre-write pacing cancellation proves no send");
                    await Task.Delay(100);Check.Equal(before,peer.ActuationCommands,"Canceled pre-write pacing adds no delayed command");
                }
                else if(mode=="late")
                {await using var reopened=new SerialControllerAdapter([config],anchor);Check.True(!(await reopened.ProbeAsync(board)).Ready,"Dirty journal survives adapter reconstruction");Check.Equal(1,peer.ActuationCommands,"Reconstruction does not resend");}
            }
            await using(var noisyPeer=await SerialSubstitutePeer.OpenAsync(peerPort,binary))
            {
                noisyPeer.ProbeNoise=true;var config=new SerialBoardConfiguration(board,client,Path.Combine(root,"probe-noise-"+board+".json"),100);
                await using var adapter=new SerialControllerAdapter([config],new SyntheticSerialAnchor());Check.True(!(await adapter.ProbeAsync(board)).Ready,"Typed ID plus noise/partial tail cannot establish readiness");
                Check.Equal(HardwareOutcome.NoEffectProven,(await adapter.ActuateOnceAsync(Work(board))).Outcome,"No actuation before strict readiness");Check.Equal(0,noisyPeer.ActuationCommands,"Unready peer receives zero actuation commands");
            }
        }
        var malformed=Path.Combine(root,"malformed-journal.json");await File.WriteAllTextAsync(malformed,"{}");
        await using(var invalid=new SerialControllerAdapter([new("PCB-A","COM6",malformed)],new SyntheticSerialAnchor()))Check.True(!(await invalid.ProbeAsync("PCB-A")).Ready,"Empty journal cannot prove old clean session");
        var duplicate=false;try{await using var invalid=new SerialControllerAdapter([new("PCB-A","COM6",malformed),new("PCB-B","COM6",malformed)],new SyntheticSerialAnchor());}catch(ArgumentException){duplicate=true;}Check.True(duplicate,"Shared port/journal configuration rejected");
        await File.WriteAllTextAsync(Path.Combine(root,"serial-substitute-traffic.json"),JsonSerializer.Serialize(allTraffic,new JsonSerializerOptions{WriteIndented=true}));
        return new{Cases=results,StrictProbe=true,MalformedJournalRejected=true,DuplicateConfigurationRejected=true,TrafficFile="serial-substitute-traffic.json",Sql="Provisioned but not used by these adapter cases",Gui="None"};
    }
    private static async Task<object> CoreDeadlineAsync(string root,SqlFixture sql)
    {
        var board=new DeferredWriteBoard();await using var fixture=await Fixture.CreateAsync(root,"core-deadline",sql,actualBoard:board);var stock=await fixture.StockAsync();fixture.Market.CommandTimeout=TimeSpan.FromMilliseconds(100);
        var quote=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,stock.Slot.SlotId,1),"Deadline quote");var purchase=Check.Success(await fixture.Market.PurchaseAsync(fixture.Context(fixture.User),quote),"Deadline purchase");
        await Task.Delay(400);Check.True(board.Canceled&&board.Writes==0,"Attempt deadline cancels before underlying deferred write");
        var history=(await fixture.Market.GetOwnHistoryAsync(fixture.User.SessionId)).Single(row=>row.PurchaseId==purchase.PurchaseId);Check.Equal(UnitState.Unknown,history.Units.Single().State,"Conservative timeout retains original marked attempt");
        Check.Equal(10L,(await fixture.WalletAsync()).HeldCredits,"Original timeout hold retained");
        return new{ReceivedDeadlineTokenCanceled=board.Canceled,DeferredWrites=board.Writes,HeldCredits=10,Outcome="Unknown",Classification="Real ACE/SQL setup; deferred pre-write board substitute, no serial/API/GUI"};
    }
    private static async Task<object> SerialPartialAsync(string root,SqlFixture sql)
    {
        await using var peer=await SerialSubstitutePeer.OpenAsync("COM5",false);peer.Modes.Enqueue("accepted");peer.Modes.Enqueue("silent-consumed");
        var anchor=new SyntheticSerialAnchor();await using var adapter=new SerialControllerAdapter([new("PCB-A","COM6",Path.Combine(root,"partial-serial-journal.json"),100)],anchor);var traffic=new List<SerialTraffic>();adapter.Observe=traffic.Add;
        await using var fixture=await Fixture.CreateAsync(root,"serial-partial",sql,actualBoard:adapter,actualClock:new SystemMarketplaceClock());adapter.OutsideLocalTransaction=()=>fixture.Market.Store.ActiveTransactions==0;
        var stock=await fixture.StockAsync();Check.True((await adapter.ProbeAsync("PCB-A")).Ready,"Partial peer typed readiness");
        var purchase=await fixture.BuyAsync(stock.Slot,3);Check.Equal(UnitState.Fulfilled,purchase.Units[0].State,"First real COM ACK fulfilled");Check.Equal(UnitState.Unknown,purchase.Units[1].State,"Consumed unanswered second stays Unknown");Check.Equal(UnitState.ReleasedUnattempted,purchase.Units[2].State,"Third never handed to transport");
        var before=await fixture.WalletAsync();Check.True(before.PostedCredits==990&&before.HeldCredits==10&&before.AvailableCredits==980,"Partial monetary boundary");Check.Equal(2,peer.ActuationCommands,"Only two actual actuation frames");Check.Equal(2,peer.Accepted,"Explicit substitute peer consumed both units");
        var originalCommands=adapter.Counters.Single().ActuationCommands;await fixture.ReopenAsync();await fixture.Sync.TickAsync();Check.Equal(originalCommands,adapter.Counters.Single().ActuationCommands,"Recovery and real SQL sync add no serial command");
        var attempt=purchase.Units[1].AttemptId!.Value;var product=(await fixture.Market.GetProductsAsync()).Single();Check.Success(await fixture.Market.SetPriceAsync(fixture.Context(),product.ProductId,99,product.Revision),"Change current price before D10");
        var matchingTx=traffic.Single(row=>row.Direction=="TX"&&row.AttemptId==attempt);
        var summary=JsonSerializer.Serialize(new{Peer="Explicit serial substitute",ConsumedOrdinal=2,ContractEvent="RotationObserved",AttemptId=attempt,matchingTx.Hex,Reply="Intentionally suppressed after consuming command"});
        var witness=Check.Success(await fixture.Market.RecordWitnessAsync(fixture.Context(fixture.Operator,"Witness actual paired-peer second consumption"),new WitnessRequest(attempt,"RotationObserved",DateTimeOffset.UtcNow,summary)),"Persist attempt-bound peer witness");
        var context=fixture.Context(fixture.Operator,"Resolve original real-port uncertain unit");var request=new ResolutionRequest(attempt,ResolutionOutcome.Fulfilled,[witness]);
        var resolution=Check.Success(await fixture.Market.ResolveAsync(context,request),"Operator original-hold resolution");var replay=Check.Success(await fixture.Market.ResolveAsync(context,request),"Idempotent resolution replay");Check.Equal(resolution.ResolutionId,replay.ResolutionId,"Same resolution identity");
        var after=await fixture.WalletAsync();Check.True(after.PostedCredits==980&&after.HeldCredits==0,"Resolution consumes original 10-credit hold rather than current99");
        var slot=(await fixture.Market.GetSlotsAsync()).Single(row=>row.SlotId==stock.Slot.SlotId);Check.Equal(1,slot.OnHand,"Exactly two stock effects");Check.Equal(originalCommands,adapter.Counters.Single().ActuationCommands,"D10 and replay never pulse");
        await fixture.Sync.TickAsync();var projection=await AssertConvergedAsync(fixture);await File.WriteAllTextAsync(Path.Combine(root,"serial-partial-traffic.json"),JsonSerializer.Serialize(traffic,new JsonSerializerOptions{WriteIndented=true}));
        return new{Purchase=purchase.PurchaseId,UnknownAttempt=attempt,Before=before,After=after,OnHand=slot.OnHand,OriginalPrice=10,LaterPrice=99,Resolution=resolution.ResolutionId,Commands=adapter.Counters,PeerConsumed=peer.Accepted,Projection=projection,Classification="Real ACE/SQL and paired COM / explicit consuming-but-silent substitute peer; source catalog substituted; no emulator claim"};
    }
    private static async Task<object> SerialAckGapAsync(string root,SqlFixture sql)
    {
        await using var peer=await SerialSubstitutePeer.OpenAsync("COM5",false);var anchor=new SyntheticSerialAnchor();await using var adapter=new SerialControllerAdapter([new("PCB-A","COM6",Path.Combine(root,"ack-gap-journal.json"))],anchor);var traffic=new List<SerialTraffic>();adapter.Observe=traffic.Add;
        await using var fixture=await Fixture.CreateAsync(root,"serial-ack-gap",sql,actualBoard:adapter,actualClock:new SystemMarketplaceClock());adapter.OutsideLocalTransaction=()=>fixture.Market.Store.ActiveTransactions==0;var stock=await fixture.StockAsync();Check.True((await adapter.ProbeAsync("PCB-A")).Ready,"ACK-gap readiness");
        fixture.Market.Store.BeforeCommit=kind=>{if(kind=="Disposition")throw new IOException("Injected after actual ACK before local commit");};
        var quote=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,stock.Slot.SlotId,1),"ACK-gap quote");var result=await fixture.Market.PurchaseAsync(fixture.Context(fixture.User),quote);Check.Equal(ResultCode.LocalStoreUnavailable,result.Code,"Actual ACK cannot bypass failed local transaction");fixture.Market.Store.BeforeCommit=null;
        var sent=traffic.Single(row=>row.Direction=="TX"&&row.Purpose=="Actuation");var received=traffic.Single(row=>row.Direction=="RX"&&row.AttemptId==sent.AttemptId);Check.True(received.Hex.StartsWith("4F4B3B",StringComparison.Ordinal),"Exact positive ASCII ACK retained in safe wire evidence");
        await fixture.ReopenAsync();var unknown=(await fixture.Market.GetUnknownAsync(fixture.Operator.SessionId)).Single();Check.Equal(sent.AttemptId,unknown.Units.Single().AttemptId,"Recovery retains original attempt marker");Check.Equal(10L,(await fixture.WalletAsync()).HeldCredits,"ACK gap preserves original hold");
        Check.Equal(1000L,(await fixture.WalletAsync()).PostedCredits,"No uncommitted false charge");Check.Equal(1,adapter.Counters.Single().ActuationCommands,"No recovery resend");await fixture.Sync.TickAsync();var projection=await AssertConvergedAsync(fixture);
        await File.WriteAllTextAsync(Path.Combine(root,"serial-ack-gap-traffic.json"),JsonSerializer.Serialize(traffic,new JsonSerializerOptions{WriteIndented=true}));
        return new{Attempt=sent.AttemptId,ActualAckHex=received.Hex,Commands=adapter.Counters,HeldCredits=10,PostedCredits=1000,Projection=projection,Classification="Real ACE/SQL and paired COM / substitute ACK peer; injected local precommit failure, not native process crash"};
    }
}

