using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed record Scenario(string Id,string Name,Func<string,SqlFixture,Task<object>> Run);
internal static partial class Scenarios
{
    internal static IReadOnlyList<Scenario> All => [
        new("B02-WELCOME","Durable signup and one welcome effect",IdentityAsync),
        new("B03-ACCOUNT-CREATE","Authorized new-account creation and explicit initial-credit atomicity",AccountCreationAsync),
        new("X17-PARTIAL","Real-store partial Spring and original-hold D10",PartialAsync),
        ..IdentityCases,
        ..FlowCases,
        ..SyncCases
    ];

    private static async Task<object> IdentityAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"identity",sql,false);
        var operation=Guid.NewGuid();
        var first=Check.Success(await fixture.Market.RegisterAsync(operation,"Ana","ana-one","ana-one@example.com",fixture.Password),"First signup");
        var replay=await Task.WhenAll(Enumerable.Range(0,4).Select(_=>fixture.Market.RegisterAsync(operation,"Ana","ana-one","ana-one@example.com",fixture.Password)));
        Check.True(replay.All(item=>item.Code==ResultCode.Succeeded && item.Value!.UserId==first.UserId),"Concurrent signup operation replay");
        var second=Check.Success(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","ana-two","ana-two@example.com",fixture.Password),"Second Ana signup");
        Check.Equal(ResultCode.DuplicateUsername,(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana"," ANA-ONE ","third@example.com",fixture.Password)).Code,"Canonical username constraint");
        Check.Equal(ResultCode.DuplicateEmail,(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","other"," ANA-ONE@EXAMPLE.COM ",fixture.Password)).Code,"Canonical protected email constraint");
        Check.Equal(ResultCode.OperationConflict,(await fixture.Market.RegisterAsync(operation,"Ana","changed","changed@example.com",fixture.Password)).Code,"Conflicting signup payload");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","neko-su","new@example.com",fixture.Password)).Code,"Public staff elevation denied");
        Check.Equal(ResultCode.InvalidCredentials,(await fixture.Market.LoginAsync("ana-one@example.com",fixture.Password)).Code,"Email is not nickname login");
        Check.Equal(ResultCode.InvalidCredentials,(await fixture.Market.LoginAsync("ana-one","wrong-password")).Code,"Wrong verifier rejected");
        var rows=await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<AccountRow>());
        var firstRow=rows.Single(row=>row.UserId==first.UserId.ToString("D"));var secondRow=rows.Single(row=>row.UserId==second.UserId.ToString("D"));
        Check.True(firstRow.Salt!=secondRow.Salt && firstRow.Verifier!=secondRow.Verifier,"Per-user salted verifier");
        Check.Equal(1000L,Check.Success(await fixture.Market.GetOwnAsync(first.SessionId),"First balance").PostedCredits,"One welcome");
        Check.Equal(1000L,Check.Success(await fixture.Market.GetOwnAsync(second.SessionId),"Second balance").PostedCredits,"Independent welcome");
        var sync=await fixture.Sync.TickAsync();Check.Equal(0,sync.PendingCount,"Signup SQL convergence");
        var remoteLedger=await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1",fixture.Terminal);
        Check.Equal(2,remoteLedger.Count,"Only two public grants in SQL");
        var outbox=await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<OutboxRow>());
        var allPayloads=string.Join('\n',outbox.Select(row=>System.Text.Encoding.UTF8.GetString(Convert.FromBase64String(row.PayloadB64))));
        Check.True(!allPayloads.Contains("@example.com",StringComparison.OrdinalIgnoreCase)&&!allPayloads.Contains(firstRow.Verifier,StringComparison.Ordinal),"No email/verifier in SQL events");
        fixture.User=first;await fixture.ReopenAsync();
        var reloadedSecond=Check.Success(await fixture.Market.LoginAsync("ana-two",fixture.Password),"Second nickname after restart");
        Check.Equal("Ana",reloadedSecond.PersonalName,"Repeated personal name persists");Check.Equal(second.UserId,reloadedSecond.UserId,"Second nickname selects its own identity");
        Check.Equal(1000L,(await fixture.WalletAsync()).PostedCredits,"Welcome persisted after reconstruction");
        var persisted=await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<LedgerRow>());Check.Equal(2,persisted.Count,"Restart welcome uniqueness");
        return new {FirstUser=first.UserId,SecondUser=second.UserId,PostedPerUser=1000,WelcomeEffects=persisted.Count,SqlReceipts=(await sql.QueryAsync<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1",fixture.Terminal)).Count,
            DistinctSaltAndVerifier=true,NoSecretInEvents=true,Counts=await fixture.CountsAsync()};
    }

    private static async Task<object> PartialAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"partial",sql);
        var stocked=await fixture.StockAsync();fixture.Board.Outcomes.Enqueue(HardwareOutcome.Accepted);fixture.Board.Outcomes.Enqueue(HardwareOutcome.Unknown);
        var purchase=await fixture.BuyAsync(stocked.Slot,3);
        Check.Equal(PurchaseState.RequiresAttention,purchase.State,"Partial purchase attention");
        Check.Equal(UnitState.Fulfilled,purchase.Units[0].State,"First fulfilled");Check.Equal(UnitState.Unknown,purchase.Units[1].State,"Second unknown");Check.Equal(UnitState.ReleasedUnattempted,purchase.Units[2].State,"Third released");
        var before=await fixture.WalletAsync();Check.Equal(990L,before.PostedCredits,"First debit only");Check.Equal(10L,before.HeldCredits,"Original unknown hold");Check.Equal(980L,before.AvailableCredits,"Available after partial");
        Check.Equal(2,fixture.Board.Commands.Count,"One command per attempted unit");Check.True(fixture.Board.Commands[1].Utc-fixture.Board.Commands[0].Utc>=TimeSpan.FromMilliseconds(DispensingTiming.SpringMs),"Substitute pacing boundary");
        await fixture.ReopenAsync();Check.Equal(2,fixture.Board.Commands.Count,"Recovery never redispatches");
        var unknown=(await fixture.Market.GetUnknownAsync(fixture.Operator.SessionId)).Single();var attempt=unknown.Units.Single(unit=>unit.State==UnitState.Unknown).AttemptId!.Value;
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.ResolveAsync(fixture.Context(fixture.User),new ResolutionRequest(attempt,ResolutionOutcome.Fulfilled,[]))).Code,"Common D10 denied");
        Check.Equal(ResultCode.InsufficientEvidence,(await fixture.Market.ResolveAsync(fixture.Context(fixture.Operator),new ResolutionRequest(attempt,ResolutionOutcome.Fulfilled,[]))).Code,"Missing evidence denied");
        var witness=Check.Success(await fixture.Market.RecordWitnessAsync(fixture.Context(fixture.Operator),new WitnessRequest(attempt,"RotationObserved",fixture.Clock.UtcNow,"Specific synthetic witnessed rotation for this attempt")),"Witness");
        var product=(await fixture.Market.GetProductsAsync()).Single();Check.Success(await fixture.Market.SetPriceAsync(fixture.Context(),product.ProductId,99,product.Revision),"Change current price");
        var context=fixture.Context(fixture.Operator,"Resolve original uncertain rotation");var request=new ResolutionRequest(attempt,ResolutionOutcome.Fulfilled,[witness]);
        var resolution=Check.Success(await fixture.Market.ResolveAsync(context,request),"Operator resolution");
        var replay=Check.Success(await fixture.Market.ResolveAsync(context,request),"Resolution replay");Check.Equal(resolution.ResolutionId,replay.ResolutionId,"Original resolution ID");
        Check.Equal(ResultCode.AlreadyResolved,(await fixture.Market.ResolveAsync(fixture.Context(fixture.Operator),new ResolutionRequest(attempt,ResolutionOutcome.NoEffect,[witness]))).Code,"Conflicting second resolution");
        var after=await fixture.WalletAsync();Check.Equal(980L,after.PostedCredits,"Original ten-credit price consumed");Check.Equal(0L,after.HeldCredits,"Hold closed");
        var slot=(await fixture.Market.GetSlotsAsync()).Single(item=>item.SlotId==stocked.Slot.SlotId);Check.Equal(1,slot.OnHand,"Two confirmed stock deductions");Check.Equal(2,fixture.Board.Commands.Count,"D10 causes no pulse");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.AdjustAsync(fixture.Context(fixture.Operator),fixture.User.UserId,100)).Code,"Operator cannot adjust");
        var synced=await fixture.Sync.TickAsync();Check.Equal(0,synced.PendingCount,"Partial SQL convergence");
        var remoteLedger=await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1",fixture.Terminal);
        Check.Equal(980L,checked((long)remoteLedger.Sum(row=>row.Amount)),"SQL financial projection");
        return new {Purchase=purchase.PurchaseId,UnknownAttempt=attempt,Before=before,After=after,OnHand=slot.OnHand,Resolution=resolution.ResolutionId,
            ActuationCommands=fixture.Board.Commands.Count,ReadOnlyProbes=fixture.Board.ProbeCount,SqlLedgerRows=remoteLedger.Count,Counts=await fixture.CountsAsync()};
    }
}

