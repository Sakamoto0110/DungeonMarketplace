using System.Diagnostics;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal static partial class Scenarios
{
    private static IReadOnlyList<Scenario> FlowCases=>[
        new("B04-INVENTORY","Import/approval zero stock, roles, capacity, placement and frozen service reads",InventoryAsync),
        new("B05-CONCURRENT","Wallet/slot races, quote revalidation, replay and overflow rejection",ConcurrencyAsync),
        new("W01-NUMERIC","Exact Int64 price, quote overflow and pre-dispatch rejection",NumericAsync),
        new("W05-REFUND","Own history and bounded admin-only linked refunds",RefundAsync),
        new("D10-ROLES","All resolver roles/outcomes, evidence/reason/enum and Locker negatives",ResolutionRolesAsync),
        new("X08-LOCAL-FAILURES","Real local rollback at admission/dispatch/settlement and recovery",LocalFailuresAsync),
        new("O03-LIFETIME","UI detachment, startup recovery guard, bounded shutdown and late result",LifetimesAsync),
        new("S01-INDICATOR","Separate status authority, expiry, queueing and observer-independent automatic path",IndicatorSignalsAsync),
        new("S02-EMULATOR-DIAGNOSTICS","Emulator-only batch authority, durable interlock, stop and financial invariants",EmulatorDiagnosticsAsync)
        ,new("B04-PHYSICAL-CONFIG","Explicit single physical-position data allocation and concurrent replay",PhysicalPositionAsync)
    ];

    private static async Task<object> InventoryAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"inventory",sql);
        var key=new ExternalResourceKey("dnd5eapi","2014","monsters","goblin");
        var imported=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),key,"pt-BR"),"Import");
        Check.Equal(0,(await fixture.Market.GetSlotsAsync()).Sum(slot=>slot.OnHand),"Import adds zero stock");
        var approved=Check.Success(await fixture.Market.ApproveAsync(fixture.Context(),imported.ProductId),"Approval");
        Check.Equal(0,(await fixture.Market.GetSlotsAsync()).Sum(slot=>slot.OnHand),"Approval adds zero stock");
        var again=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),key,"en"),"Locale import");Check.Equal(imported.ProductId,again.ProductId,"Typed source identity across locale");
        Check.Equal(1,(await fixture.Market.GetProductsAsync()).Count,"One local imported identity");
        var stocked=await fixture.StockAsync(DispensingKind.Locker,1);
        var exemplar=Check.Success(await fixture.Market.GetExemplarAsync(stocked.Slot.ExemplarId!.Value),"Persisted exemplar panel");Check.Equal(7,exemplar.HitPoints,"Persisted HP");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.AllocateAsync(fixture.Context(fixture.Operator),stocked.Slot.SlotId,stocked.Product.ProductId,1,stocked.Slot.Revision)).Code,"Operator cannot allocate");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.SetEnabledAsync(fixture.Context(fixture.Administrator),stocked.Slot.SlotId,false,stocked.Slot.Revision)).Code,"Admin cannot toggle");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.ReplenishAsync(fixture.Context(fixture.User),stocked.Slot.SlotId,stocked.Product.ProductId,1,exemplar,stocked.Slot.Revision)).Code,"Common cannot replenish");
        Check.Equal(ResultCode.CapacityExceeded,(await fixture.Market.ReplenishAsync(fixture.Context(fixture.Operator),stocked.Slot.SlotId,stocked.Product.ProductId,1,exemplar,stocked.Slot.Revision)).Code,"Locker overfill");
        Check.Equal(ResultCode.SlotUnavailable,(await fixture.Market.AllocateAsync(fixture.Context(),stocked.Slot.SlotId,stocked.Product.ProductId,1,stocked.Slot.Revision)).Code,"Stocked reassignment rejected");
        var second=(await fixture.Market.GetSlotsAsync()).Where(slot=>slot.Kind==DispensingKind.Locker).OrderBy(slot=>slot.Address).ElementAt(1);
        second=Check.Success(await fixture.Market.AllocateAsync(fixture.Context(),second.SlotId,stocked.Product.ProductId,1,second.Revision),"Second allocation");
        Check.Equal(ResultCode.SlotUnavailable,(await fixture.Market.ReplenishAsync(fixture.Context(fixture.Operator),second.SlotId,stocked.Product.ProductId,1,exemplar,second.Revision)).Code,"Exemplar cannot occupy two slots");
        Check.True(await RejectDuplicateAsync(fixture,new PlacementRow{SlotId=second.SlotId.ToString("D"),ExemplarId=exemplar.ExemplarId.ToString("D")}),"Actual placement unique claim");
        var disabled=Check.Success(await fixture.Market.SetEnabledAsync(fixture.Context(fixture.Superuser),stocked.Slot.SlotId,false,stocked.Slot.Revision),"Superuser disable");Check.Equal(1,disabled.OnHand,"Disable retains stock");
        Check.Equal(ResultCode.SlotUnavailable,(await fixture.Market.QuoteAsync(fixture.User.SessionId,disabled.SlotId,1)).Code,"Disabled purchase rejected");
        Check.Success(await fixture.Market.SetEnabledAsync(fixture.Context(fixture.Superuser),disabled.SlotId,true,disabled.Revision),"Reactivation");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.GetCreditFlowAsync(fixture.Operator.SessionId,new CreditFlowQuery(null,fixture.Clock.UtcNow.AddDays(-1),fixture.Clock.UtcNow.AddDays(1),20))).Code,"Operator credit-flow denied");
        Check.Success(await fixture.Market.FindAccountsAsync(fixture.Administrator.SessionId,"Ana",20),"Admin target query");
        Check.Equal(ResultCode.Validation,(await fixture.Market.FindAccountsAsync(fixture.Superuser.SessionId,"",201)).Code,"Bounded admin query");
        var spring=await fixture.StockAsync();var context=fixture.Context(fixture.Operator,"Stable replenishment operation");
        var replenished=Check.Success(await fixture.Market.ReplenishAsync(context,spring.Slot.SlotId,spring.Product.ProductId,2,null,spring.Slot.Revision),"Initial replenishment");
        fixture.Market.Logout(fixture.Operator.SessionId);var relogin=Check.Success(await fixture.Market.LoginAsync("neko-op","123456"),"Operator relogin");
        var replay=Check.Success(await fixture.Market.ReplenishAsync(context with{SessionId=relogin.SessionId},spring.Slot.SlotId,spring.Product.ProductId,2,null,spring.Slot.Revision),"Replenish replay across session");
        Check.Equal(replenished.OnHand,replay.OnHand,"No duplicate restock after new capability");
        Check.Equal(ResultCode.OperationConflict,(await fixture.Market.ReplenishAsync(context with{SessionId=relogin.SessionId},spring.Slot.SlotId,spring.Product.ProductId,1,null,spring.Slot.Revision)).Code,"Conflicting replenishment payload");
        await fixture.Sync.TickAsync();return new {ImportedProduct=imported.ProductId,Exemplar=exemplar.ExemplarId,InitialStockAfterImport=0,PlacedLocker=stocked.Slot.SlotId,ReplenishedOnHand=replay.OnHand,Counts=await fixture.CountsAsync()};
    }

    private static async Task<object> ConcurrencyAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"concurrency",sql);
        var first=await fixture.StockAsync(quantity:1,price:700);var second=await fixture.StockAsync(quantity:1,price:700,ordinal:1);
        var q1=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,first.Slot.SlotId,1),"Quote1");var q2=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,second.Slot.SlotId,1),"Quote2");
        using(var canceled=new CancellationTokenSource()){canceled.Cancel();Check.Equal(ResultCode.CancelledBeforeAdmission,(await fixture.Market.PurchaseAsync(fixture.Context(fixture.User),q1,canceled.Token)).Code,"Cancellation before admission changes nothing");}
        Check.Equal(ResultCode.Unauthenticated,(await fixture.Market.PurchaseAsync(new CommandContext(Guid.NewGuid(),Guid.Empty,"Anonymous invalid purchase"),q1)).Code,"Direct anonymous purchase rejected");
        Check.Equal(0,fixture.Board.Commands.Count,"Denied purchases have zero actuation");
        var race=await Task.WhenAll(fixture.Market.PurchaseAsync(fixture.Context(fixture.User),q1),fixture.Market.PurchaseAsync(fixture.Context(fixture.User),q2));
        Check.Equal(1,race.Count(item=>item.Code==ResultCode.Succeeded),"One wallet winner");Check.Equal(1,race.Count(item=>item.Code==ResultCode.InsufficientCredit),"Wallet loser rejected");
        Check.Equal(300L,(await fixture.WalletAsync()).PostedCredits,"No overspend");Check.Equal(1,fixture.Board.Commands.Count,"Only one actuation");
        var invalidStock=(await fixture.Market.GetSlotsAsync()).First(slot=>slot.Kind==DispensingKind.Spring && slot.OnHand>0);
        var before=await fixture.CountsAsync();
        Check.Equal(ResultCode.Validation,(await fixture.Market.ReplenishAsync(fixture.Context(fixture.Operator),invalidStock.SlotId,second.Product.ProductId,int.MaxValue,null,invalidStock.Revision)).Code,"Int32 input overflow is validation");
        Check.Equal(ResultCode.Validation,(await fixture.Market.AdjustAsync(fixture.Context(),fixture.User.UserId,long.MaxValue)).Code,"Int64 balance overflow is validation");
        Check.True(!fixture.Market.Store.IsDegraded,"Rejected overflow leaves store healthy");
        Check.Equal(System.Text.Json.JsonSerializer.Serialize(before),System.Text.Json.JsonSerializer.Serialize(await fixture.CountsAsync()),"Invalid inputs have no durable effects");
        Check.Success(await fixture.Market.AdjustAsync(fixture.Context(fixture.Superuser),fixture.User.UserId,1000),"Subsequent valid finance request");
        var other=Check.Success(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","other-buyer","other-buyer@example.com",fixture.Password),"Other buyer");
        var stock=await fixture.StockAsync(quantity:1,price:10,ordinal:2);
        var a=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,stock.Slot.SlotId,1),"Slot quote A");var b=Check.Success(await fixture.Market.QuoteAsync(other.SessionId,stock.Slot.SlotId,1),"Slot quote B");
        var slotRace=await Task.WhenAll(fixture.Market.PurchaseAsync(fixture.Context(fixture.User),a),fixture.Market.PurchaseAsync(fixture.Context(other),b));
        Check.Equal(1,slotRace.Count(item=>item.Code==ResultCode.Succeeded),"One slot claim winner");
        Check.Equal(2,fixture.Board.Commands.Count,"No duplicate physical channel dispatch");
        var stillStocked=(await fixture.Market.GetSlotsAsync()).First(slot=>slot.Kind==DispensingKind.Spring && slot.OnHand>0);
        var quote=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,stillStocked.SlotId,1),"Replay quote");var context=fixture.Context(fixture.User,"Idempotent purchase");
        var bought=Check.Success(await fixture.Market.PurchaseAsync(context,quote),"Initial operation");fixture.Market.Logout(fixture.User.SessionId);
        fixture.User=Check.Success(await fixture.Market.LoginAsync("ana-one",fixture.Password),"User relogin");var count=fixture.Board.Commands.Count;
        var replay=Check.Success(await fixture.Market.PurchaseAsync(context with{SessionId=fixture.User.SessionId},quote),"Purchase replay across session");
        Check.Equal(bought.PurchaseId,replay.PurchaseId,"Same durable purchase");Check.Equal(count,fixture.Board.Commands.Count,"Replay causes no actuation");
        Check.Equal(ResultCode.OperationConflict,(await fixture.Market.PurchaseAsync(context with{SessionId=fixture.User.SessionId},quote with{Quantity=2,TotalCredits=quote.UnitPriceCredits*2})).Code,"Payload reuse rejected");
        await fixture.Sync.TickAsync();return new {WalletRaceCodes=race.Select(item=>item.Code.ToString()).ToArray(),SlotRaceCodes=slotRace.Select(item=>item.Code.ToString()).ToArray(),ReplayPurchase=bought.PurchaseId,ActuationCommands=fixture.Board.Commands.Count,BeforeInvalidRequests=before,HealthyAfterInvalidRequests=!fixture.Market.Store.IsDegraded};
    }

    private static async Task<object> NumericAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"numeric",sql);var stock=await fixture.StockAsync(quantity:3,price:long.MaxValue);
        Check.Equal(long.MaxValue,(await fixture.Market.GetProductsAsync()).Single().PriceCredits,"Exact Int64 maximum survives ACE decimal storage");
        Check.Equal(ResultCode.Validation,(await fixture.Market.QuoteAsync(fixture.User.SessionId,stock.Slot.SlotId,2)).Code,"Total overflow rejected as input validation");Check.True(!fixture.Market.Store.IsDegraded,"Quote overflow does not degrade store");
        var product=(await fixture.Market.GetProductsAsync()).Single();Check.Success(await fixture.Market.SetPriceAsync(fixture.Context(),product.ProductId,10,product.Revision),"Valid price after overflow");
        var quote=Check.Success(await fixture.Market.QuoteAsync(Guid.Empty,stock.Slot.SlotId,3),"Anonymous three-unit browse quote");
        Check.Equal(ResultCode.InsufficientStock,(await fixture.Market.QuoteAsync(fixture.User.SessionId,stock.Slot.SlotId,4)).Code,"Four rejected from available three");
        Check.Equal(ResultCode.InsufficientStock,(await fixture.Market.PurchaseAsync(fixture.Context(fixture.User),quote with{Quantity=4,TotalCredits=40})).Code,"Forged excess quantity rejected at admission");
        Check.Equal(ResultCode.Validation,(await fixture.Market.PurchaseAsync(fixture.Context(fixture.User),quote with{Quantity=0,TotalCredits=0})).Code,"Direct zero quantity rejected");
        var changed=Check.Success(await fixture.Market.SetPriceAsync(fixture.Context(),product.ProductId,11,(await fixture.Market.GetProductsAsync()).Single().Revision),"Changed quote price");
        Check.Equal(ResultCode.QuoteChanged,(await fixture.Market.PurchaseAsync(fixture.Context(fixture.User),quote)).Code,"Stale quote requires acknowledgement");
        Check.Equal(0,fixture.Board.Commands.Count,"All denied paths have zero TX");Check.Equal(1000L,(await fixture.WalletAsync()).PostedCredits,"Denied paths have no debit");Check.Equal(0L,(await fixture.WalletAsync()).HeldCredits,"Denied paths have no hold");
        await fixture.Sync.TickAsync();return new{ExactMaximumPrice=long.MaxValue,RejectedAvailableThreeRequestFour=true,QuoteRevalidation=true,NoActuation=true,FinalPrice=changed.PriceCredits,Projection=await AssertConvergedAsync(fixture)};
    }

    private static async Task<object> RefundAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"refund",sql);var stock=await fixture.StockAsync();var purchase=await fixture.BuyAsync(stock.Slot);
        var charge=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<LedgerRow>())).Single(row=>row.Kind=="Charge");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.RefundAsync(fixture.Context(fixture.Operator),Guid.Parse(charge.EntryId),10)).Code,"Operator refund denied");
        var context=fixture.Context(fixture.Administrator,"Refund original confirmed charge");var refund=Check.Success(await fixture.Market.RefundAsync(context,Guid.Parse(charge.EntryId),10),"Admin refund");
        Check.Equal(refund.EntryId,Check.Success(await fixture.Market.RefundAsync(context,Guid.Parse(charge.EntryId),10),"Refund replay").EntryId,"Same counter-entry");
        Check.Equal(ResultCode.Validation,(await fixture.Market.RefundAsync(fixture.Context(fixture.Superuser),Guid.Parse(charge.EntryId),1)).Code,"Over-refund denied");
        Check.Equal(1000L,(await fixture.WalletAsync()).PostedCredits,"Refund returns original credits");
        var slot=(await fixture.Market.GetSlotsAsync()).Single(item=>item.SlotId==stock.Slot.SlotId);Check.Equal(2,slot.OnHand,"Refund never replenishes physical stock");
        var second=Check.Success(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","history-other","history-other@example.com",fixture.Password),"History other account");
        Check.Equal(0,(await fixture.Market.GetOwnHistoryAsync(second.SessionId)).Count,"Own history isolation");var history=(await fixture.Market.GetOwnHistoryAsync(fixture.User.SessionId)).Single();
        Check.Equal(purchase.PurchaseId,history.PurchaseId,"Own history purchase");Check.Equal(10L,history.PostedTotalCredits,"Original historical total retained after refund");Check.True(history.CreatedUtc<=history.UpdatedUtc,"Persisted UTC history times");
        await fixture.Sync.TickAsync();return new {Purchase=purchase.PurchaseId,OriginalCharge=charge.EntryId,Refund=refund.EntryId,Posted=1000,OnHand=slot.OnHand,HistoricalPostedTotal=history.PostedTotalCredits,Counts=await fixture.CountsAsync()};
    }

    private static async Task<object> ResolutionRolesAsync(string root,SqlFixture sql)
    {
        var branches=new List<object>();
        foreach(var role in new[]{Role.Operator,Role.Administrator,Role.Superuser})foreach(var outcome in new[]{ResolutionOutcome.Fulfilled,ResolutionOutcome.NoEffect})
        {
            await using var fixture=await Fixture.CreateAsync(root,"d10-"+role+"-"+outcome,sql);var kind=role==Role.Administrator?DispensingKind.Locker:DispensingKind.Spring;
            var stock=await fixture.StockAsync(kind,kind==DispensingKind.Locker?1:3);fixture.Board.Outcomes.Enqueue(HardwareOutcome.Unknown);var purchase=await fixture.BuyAsync(stock.Slot);
            var attempt=purchase.Units.Single().AttemptId!.Value;var actor=role==Role.Operator?fixture.Operator:role==Role.Administrator?fixture.Administrator:fixture.Superuser;
            Check.Equal(ResultCode.Validation,(await fixture.Market.ResolveAsync(fixture.Context(actor),new ResolutionRequest(attempt,(ResolutionOutcome)99,[]))).Code,"Undefined outcome rejected before mapping");
            if(kind==DispensingKind.Locker)
            {
                var contents=Check.Success(await fixture.Market.RecordWitnessAsync(fixture.Context(actor),new WitnessRequest(attempt,"ContentsPresent",fixture.Clock.UtcNow,"Item remains inside; opening not established")),"Contents evidence");
                Check.Equal(ResultCode.InsufficientEvidence,(await fixture.Market.ResolveAsync(fixture.Context(actor),new ResolutionRequest(attempt,ResolutionOutcome.NoEffect,[contents]))).Code,"Locker contents cannot disprove opening");
            }
            var eventKind=outcome==ResolutionOutcome.Fulfilled?(kind==DispensingKind.Locker?"OpeningObserved":"RotationObserved"):(kind==DispensingKind.Locker?"OpeningFailed":"NoRotation");
            var witness=Check.Success(await fixture.Market.RecordWitnessAsync(fixture.Context(actor),new WitnessRequest(attempt,eventKind,fixture.Clock.UtcNow,"Specific independently witnessed synthetic contractual event")),"Specific witness");
            var request=new ResolutionRequest(attempt,outcome,[witness]);
            Check.Equal(ResultCode.Validation,(await fixture.Market.ResolveAsync(fixture.Context(actor,""),request)).Code,"Reason required");
            Check.Equal(ResultCode.InsufficientEvidence,(await fixture.Market.ResolveAsync(fixture.Context(actor),request with{Evidence=[witness with{Sha256=new string('0',64)}]})).Code,"Wrong digest denied");
            var context=fixture.Context(actor,"Contractual event reconciliation");var resolution=Check.Success(await fixture.Market.ResolveAsync(context,request),"Allowed resolver role");
            fixture.Market.Logout(actor.SessionId);var relogin=Check.Success(await fixture.Market.LoginAsync(actor.Username,"123456"),"Resolver relogin");
            Check.Equal(resolution.ResolutionId,Check.Success(await fixture.Market.ResolveAsync(context with{SessionId=relogin.SessionId},request),"Resolution retry after session").ResolutionId,"Stable actor binding");
            Check.Equal(1,fixture.Board.Commands.Count,"Resolution never issues actuation");var wallet=await fixture.WalletAsync();
            Check.Equal(outcome==ResolutionOutcome.Fulfilled?990L:1000L,wallet.PostedCredits,"Resolution exact original financial outcome");Check.Equal(0L,wallet.HeldCredits,"Original hold released/consumed");
            await fixture.Sync.TickAsync();branches.Add(new {Role=role.ToString(),Outcome=outcome.ToString(),Kind=kind.ToString(),wallet.PostedCredits,wallet.HeldCredits,ActuationCommands=1});
        }
        await using(var fixture=await Fixture.CreateAsync(root,"locker-accepted",sql))
        {
            var stock=await fixture.StockAsync(DispensingKind.Locker,1);var purchase=await fixture.BuyAsync(stock.Slot);Check.Equal(PurchaseState.Fulfilled,purchase.State,"Accepted opening fulfills without pickup confirmation");
            Check.Equal(990L,(await fixture.WalletAsync()).PostedCredits,"Uncollected accepted opening charged");Check.Equal(7500,fixture.Board.Commands.Single().Work.DurationMs,"Locker cycle profile");
        }
        await using(var fixture=await Fixture.CreateAsync(root,"known-no-effect",sql))
        {
            var stock=await fixture.StockAsync();fixture.Board.Outcomes.Enqueue(HardwareOutcome.NoEffectProven);var purchase=await fixture.BuyAsync(stock.Slot,3);
            Check.Equal(0,fixture.Board.Commands.Count,"Proven pre-send failure has zero actuation TX");Check.Equal(1000L,(await fixture.WalletAsync()).PostedCredits,"No-effect gives zero debit");Check.Equal(0L,(await fixture.WalletAsync()).HeldCredits,"Unsent units released");
        }
        await using(var fixture=await Fixture.CreateAsync(root,"d10-correlation",sql))
        {
            var spring=await fixture.StockAsync();fixture.Board.Outcomes.Enqueue(HardwareOutcome.Unknown);var first=await fixture.BuyAsync(spring.Slot);var firstAttempt=first.Units.Single().AttemptId!.Value;
            var locker=await fixture.StockAsync(DispensingKind.Locker,1);fixture.Board.Outcomes.Enqueue(HardwareOutcome.Unknown);var second=await fixture.BuyAsync(locker.Slot);var secondAttempt=second.Units.Single().AttemptId!.Value;
            var witness=Check.Success(await fixture.Market.RecordWitnessAsync(fixture.Context(fixture.Operator),new WitnessRequest(firstAttempt,"RotationObserved",fixture.Clock.UtcNow,"Specific first-attempt rotation witness")),"First attempt witness");
            Check.Equal(ResultCode.InsufficientEvidence,(await fixture.Market.ResolveAsync(fixture.Context(fixture.Operator),new ResolutionRequest(secondAttempt,ResolutionOutcome.Fulfilled,[witness]))).Code,"Stored evidence for another attempt cannot settle");
            var originalDocument=(await fixture.Market.Store.ReadAsync(tx=>tx.ByIdAsync<EvidenceRow>("Reference",witness.Reference)))!;var originalSummary=originalDocument.Summary;
            await fixture.Market.Store.WriteAsync("QualificationEvidenceTamper",Guid.NewGuid(),fixture.Clock.UtcNow,async tx=>{var row=(await tx.ByIdAsync<EvidenceRow>("Reference",witness.Reference))!;row.Summary+=" altered";await tx.UpdateAsync(row,"EvidenceId");return true;});
            Check.Equal(ResultCode.InsufficientEvidence,(await fixture.Market.ResolveAsync(fixture.Context(fixture.Operator),new ResolutionRequest(firstAttempt,ResolutionOutcome.Fulfilled,[witness]))).Code,"Document contents are hashed again, not trusted by digest shape");
            await fixture.Market.Store.WriteAsync("QualificationEvidenceRestore",Guid.NewGuid(),fixture.Clock.UtcNow,async tx=>{var row=(await tx.ByIdAsync<EvidenceRow>("Reference",witness.Reference))!;row.Summary=originalSummary;await tx.UpdateAsync(row,"EvidenceId");return true;});
            Check.Success(await fixture.Market.RecordWitnessAsync(fixture.Context(fixture.Operator),new WitnessRequest(firstAttempt,"NoRotation",fixture.Clock.UtcNow,"Contradictory synthetic observation requires escalation")),"Contradictory witness retained");
            Check.Equal(ResultCode.InsufficientEvidence,(await fixture.Market.ResolveAsync(fixture.Context(fixture.Operator),new ResolutionRequest(firstAttempt,ResolutionOutcome.Fulfilled,[witness]))).Code,"Conflicting persisted observations cannot be cherry-picked");
            Check.Equal(20L,(await fixture.WalletAsync()).HeldCredits,"Wrong-attempt evidence preserves both original holds");Check.Equal(1000L,(await fixture.WalletAsync()).PostedCredits,"No false charge from correlated evidence mismatch");
        }
        return new {Branches=branches,LockerContentNegative=true,AcceptedUncollectedLocker=true,KnownNoSendActuationCount=0};
    }

    private static async Task<object> LocalFailuresAsync(string root,SqlFixture sql)
    {
        var variants=new List<object>();
        foreach(var cut in new[]{"Admit","MarkDispatch","Disposition"})
        {
            await using var fixture=await Fixture.CreateAsync(root,"local-failure-"+cut,sql);var stock=await fixture.StockAsync();await fixture.Sync.TickAsync();
            var before=await fixture.CountsAsync();var quote=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,stock.Slot.SlotId,3),"Failure quote");
            fixture.Market.Store.BeforeCommit=kind=>{if(kind==cut)throw new IOException("Synthetic local precommit failure");};
            var result=await fixture.Market.PurchaseAsync(fixture.Context(fixture.User),quote);Check.Equal(ResultCode.LocalStoreUnavailable,result.Code,"Local write failure visible");Check.True(fixture.Market.Store.IsDegraded,"Writes inhibited after failure");
            Check.Equal(cut=="Disposition"?1:0,fixture.Board.Commands.Count,"Actuation count at failure cut");
            await fixture.Sync.TickAsync();await fixture.ReopenAsync();var wallet=await fixture.WalletAsync();
            Check.Equal(1000L,wallet.PostedCredits,"No speculative debit");Check.Equal(cut=="Disposition"?10L:0L,wallet.HeldCredits,"Only possible-send hold retained");
            Check.Equal(cut=="Disposition"?1:0,fixture.Board.Commands.Count,"Reconstruction never resends");
            await fixture.Sync.TickAsync();var remote=await sql.QueryAsync<LedgerRow>("SELECT * FROM DmpLedgerRow WHERE TerminalId=@p1",fixture.Terminal);Check.Equal(1000L,checked((long)remote.Sum(row=>row.Amount)),"SQL has no false settlement");
            variants.Add(new {Cut=cut,Before=before,After=await fixture.CountsAsync(),Wallet=wallet});
        }
        return new {Variants=variants};
    }

    private static async Task<object> LifetimesAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"lifetimes",sql);var stock=await fixture.StockAsync();
        var entered=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Board.Boundary=async(_,token)=>{entered.TrySetResult();await release.Task.WaitAsync(token);};
        var quote=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,stock.Slot.SlotId,1),"Cancelable quote");using var caller=new CancellationTokenSource();
        var purchase=fixture.Market.PurchaseAsync(fixture.Context(fixture.User),quote,caller.Token);await entered.Task.WaitAsync(TimeSpan.FromSeconds(5));
        var recoveryDenied=false;try{await fixture.Market.RecoverAsync();}catch(InvalidOperationException){recoveryDenied=true;}Check.True(recoveryDenied,"Recovery cannot race live dispatch");
        caller.Cancel();Check.Equal(ResultCode.Pending,(await purchase).Code,"UI cancellation detaches after marker");Check.Equal(10L,(await fixture.WalletAsync()).HeldCredits,"Durable work remains reserved");
        var activeSlot=(await fixture.Market.GetSlotsAsync()).Single(slot=>slot.SlotId==stock.Slot.SlotId);
        Check.Success(await fixture.Market.SetEnabledAsync(fixture.Context(fixture.Superuser),activeSlot.SlotId,false,activeSlot.Revision),"Defer disable during active cycle");
        var rawPending=(await fixture.Market.Store.ReadAsync(tx=>tx.ByIdAsync<SlotRow>("SlotId",activeSlot.SlotId.ToString("D"))))!;Check.True(rawPending.Enabled==1&&rawPending.PendingDisable==1,"Effective disable deferred while cycle active");
        release.SetResult();await WaitUntilAsync(async()=> (await fixture.WalletAsync()).PostedCredits==990,"Detached worker settles");Check.Equal(1,fixture.Board.Commands.Count,"No extra detached dispatch");
        await WaitUntilAsync(async()=>!(await fixture.Market.GetSlotsAsync()).Single(slot=>slot.SlotId==stock.Slot.SlotId).Busy,"Detached cycle completes");
        var stoppedSlot=(await fixture.Market.GetSlotsAsync()).Single(slot=>slot.SlotId==stock.Slot.SlotId);Check.True(!stoppedSlot.Enabled,"Pending disable applied after cycle");
        Check.Success(await fixture.Market.SetEnabledAsync(fixture.Context(fixture.Superuser),stoppedSlot.SlotId,true,stoppedSlot.Revision),"Safe reactivation");
        fixture.Board.Boundary=null;
        var next=(await fixture.Market.GetSlotsAsync()).Single(slot=>slot.SlotId==stock.Slot.SlotId);var delayEntered=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        fixture.Clock.DelayBoundary=async(_,token)=>{delayEntered.TrySetResult();await Task.Delay(Timeout.Infinite,token);};
        var nextQuote=Check.Success(await fixture.Market.QuoteAsync(fixture.User.SessionId,next.SlotId,2),"Shutdown quote");var pending=fixture.Market.PurchaseAsync(fixture.Context(fixture.User),nextQuote);
        await delayEntered.Task.WaitAsync(TimeSpan.FromSeconds(5));var timer=Stopwatch.StartNew();await fixture.Market.DisposeAsync();var shutdownMs=timer.ElapsedMilliseconds;
        await pending;Check.True(shutdownMs<5000,"Bounded shutdown stops future reserved units");fixture.Clock.DelayBoundary=null;await fixture.ReopenAsync();
        var wallet=await fixture.WalletAsync();Check.Equal(980L,wallet.PostedCredits,"Two established units charged");Check.Equal(0L,wallet.HeldCredits,"Shutdown releases proven unstarted remainder");Check.Equal(2,fixture.Board.Commands.Count,"Shutdown causes no remaining pulse");
        var recoveredSlot=(await fixture.Market.GetSlotsAsync()).Single(slot=>slot.SlotId==stock.Slot.SlotId);Check.True(recoveredSlot.Busy,"Persisted cycle deadline conservative on restart");
        fixture.Clock.Advance(TimeSpan.FromSeconds(8));fixture.Market.CommandTimeout=TimeSpan.FromMilliseconds(100);
        var late=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);fixture.Board.Boundary=(_,_)=>late.Task;
        var latePurchase=await fixture.BuyAsync(recoveredSlot);Check.Equal(PurchaseState.RequiresAttention,latePurchase.State,"Bounded adapter timeout is Unknown");late.SetResult();
        await WaitUntilAsync(()=>Task.FromResult(fixture.Board.InFlight==0),"Late adapter completion drained");Check.Equal(980L,(await fixture.WalletAsync()).PostedCredits,"Late ACK never settles timed-out attempt");
        return new {UiCancellation="Detached",RecoveryDeniedWhileActive=true,ShutdownMs=shutdownMs,BeforeLate=wallet,AfterLate=await fixture.WalletAsync(),ActuationCommands=fixture.Board.Commands.Count,ReadOnlyProbes=fixture.Board.ProbeCount};
    }
    private static async Task WaitUntilAsync(Func<Task<bool>> condition,string name)
    {
        var timer=Stopwatch.StartNew();while(timer.Elapsed<TimeSpan.FromSeconds(5)){if(await condition())return;await Task.Delay(10);}throw new AssertionFailure(name);
    }
}
