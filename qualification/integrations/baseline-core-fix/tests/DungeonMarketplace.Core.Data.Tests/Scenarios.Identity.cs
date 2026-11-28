using System.Diagnostics;
using System.Data.OleDb;
using System.Security.Cryptography;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;

namespace DungeonMarketplace.Core.Data.Tests;

internal static partial class Scenarios
{
    private static IReadOnlyList<Scenario> IdentityCases => [
        new("I02-STAFF","Staff provisioning preservation and persisted role authorization",StaffAsync),
        new("I04-KEYS","Protected key restore/rotation/collision/missing-key failure",KeysAsync),
        new("T03-CLAIMS","Real provider uniqueness and second-process writer lease",ClaimsAsync),
        new("T03-SCHEMA","Incompatible schema and corrupt durable state stop admission",SchemaGuardsAsync)
    ];

    private static async Task<object> StaffAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"staff",sql);
        var stock=await fixture.StockAsync();
        var iterations=new List<long>();
        for(var index=0;index<3;index++){var timer=Stopwatch.StartNew();IdentityKeys.HashPassword(fixture.Password);iterations.Add(timer.ElapsedMilliseconds);}
        var generationProfile=IdentityKeys.HashPassword(fixture.Password);
        var legacySalt=RandomNumberGenerator.GetBytes(24);
        var changed=new DungeonMarketplace.Core.Persistence.CredentialWrite(Convert.ToBase64String(legacySalt),
            Convert.ToBase64String(Rfc2898DeriveBytes.Pbkdf2(fixture.Password,legacySalt,120000,HashAlgorithmName.SHA256,32)),120000,"PBKDF2-SHA256",1);
        await fixture.Market.Store.WriteAsync("QualificationCredentialChange",Guid.NewGuid(),fixture.Clock.UtcNow,async tx=>
        {
            var row=(await tx.ByIdAsync<AccountRow>("UserId",fixture.Operator.UserId.ToString("D")))!;
            row.Salt=changed.Salt;row.Verifier=changed.Verifier;row.Iterations=changed.Iterations;row.Algorithm=changed.Algorithm;row.CredentialVersion=changed.Version;row.Role=(int)Role.Common;
            await tx.UpdateAsync(row,"UserId");tx.Touch("account",row.UserId,"QualificationRoleChange");return true;
        });
        await fixture.Market.ProvisionDemoStaffAsync();
        Check.Equal(ResultCode.InvalidCredentials,(await fixture.Market.LoginAsync("neko-op","123456")).Code,"Seed did not reset password");
        var login=Check.Success(await fixture.Market.LoginAsync("neko-op",fixture.Password),"Changed staff password retained");Check.Equal(Role.Common,login.Role,"Seed preserved changed persisted role");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.FindAccountsAsync(fixture.Operator.SessionId,"",10)).Code,"Stale operator snapshot does not authorize admin query");
        Check.Equal(ResultCode.Forbidden,(await fixture.Market.ReplenishAsync(fixture.Context(fixture.Operator),stock.Slot.SlotId,stock.Product.ProductId,1,null,stock.Slot.Revision)).Code,"Persisted role defeats stale capability role");
        var held=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);var release=new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var pending=fixture.Market.Store.ReadAsync(async _=>{held.SetResult();await release.Task;return true;});await held.Task;
        var snapshotTimer=Stopwatch.StartNew();var snapshot=fixture.Market.GetSession(fixture.User.SessionId);var snapshotMs=snapshotTimer.ElapsedMilliseconds;release.SetResult();await pending;
        Check.True(snapshot is not null && snapshotMs<100,"Synchronous session snapshot does not wait on held transaction");
        var ledger=await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<LedgerRow>());
        Check.Equal(1,ledger.Count(row=>row.Kind=="Welcome"),"Staff never receives public grant");
        var preserved=(await fixture.Market.Store.ReadAsync(tx=>tx.ByIdAsync<AccountRow>("UserId",fixture.Operator.UserId.ToString("D"))))!;Check.Equal(120000,preserved.Iterations,"New seed generation never overwrites legacy verifier parameters");
        return new {SeedPreservedPassword=true,SeedPreservedRole=login.Role.ToString(),SnapshotReadMs=snapshotMs,Algorithm=generationProfile.Algorithm,Version=generationProfile.Version,Iterations=generationProfile.Iterations,LegacyVerificationIterations=preserved.Iterations,
            ProfileMs=iterations,MedianProfileMs=iterations.Order().ElementAt(1),WorkFactorScope="Demo interactive default; actual timing, no test acceleration of password hashing",WelcomeEntries=1};
    }

    private static async Task<object> KeysAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"keys",sql);
        var keyPath=Path.Combine(fixture.DirectoryPath,"identity.dpapi");var originalKeys=await File.ReadAllBytesAsync(keyPath);
        var originalRow=await fixture.Market.Store.ReadAsync(tx=>tx.ByIdAsync<AccountRow>("UserId",fixture.User.UserId.ToString("D")));
        await fixture.Market.DisposeAsync();
        var originalDatabase=Path.Combine(fixture.DirectoryPath,"paired-v1.accdb");File.Copy(Path.Combine(fixture.DirectoryPath,"local.accdb"),originalDatabase);
        File.Move(keyPath,keyPath+".missing-case-backup");await fixture.ReopenAsync();
        Check.True(!fixture.Market.Keys.Available && !File.Exists(keyPath),"Missing key not regenerated");
        Check.Equal(ResultCode.LocalStoreUnavailable,(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","blocked","blocked@example.com",fixture.Password)).Code,"Missing key identity mutation closed");
        await fixture.Market.DisposeAsync();await File.WriteAllBytesAsync(keyPath,originalKeys);await fixture.ReopenAsync();
        Check.Equal(ResultCode.DuplicateEmail,(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","collision"," ANA-ONE@EXAMPLE.COM ",fixture.Password)).Code,"Protected canonical collision after restore");
        var version=await fixture.Market.Keys.RotateAsync(fixture.Market.Store);
        var rotated=await fixture.Market.Store.ReadAsync(tx=>tx.ByIdAsync<AccountRow>("UserId",fixture.User.UserId.ToString("D")));
        Check.True(rotated!.KeyVersion==version && rotated.EmailIndex!=originalRow!.EmailIndex && rotated.EmailCiphertext!=originalRow.EmailCiphertext,"Atomic reindex/encryption version change");
        Check.Equal(ResultCode.DuplicateEmail,(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","rotated-collision","ana-one@example.com",fixture.Password)).Code,"Collision after key rotation");
        var currentKeys=await File.ReadAllBytesAsync(keyPath);
        fixture.Market.Store.BeforeCommit=kind=>{if(kind=="RotateKeys")throw new IOException("Injected precommit key-rotation failure");};
        var injected=false;try{await fixture.Market.Keys.RotateAsync(fixture.Market.Store);}catch(LocalStoreException){injected=true;}
        Check.True(injected,"Candidate persisted before failed rotation commit");await fixture.ReopenAsync();
        var selected=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<SchemaRow>())).Single().IdentityKeyVersion;Check.Equal(version,selected,"DB version remains authority after candidate failure");
        Check.Equal(ResultCode.DuplicateEmail,(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","candidate-collision","ana-one@example.com",fixture.Password)).Code,"Candidate failure retains uniqueness");
        await fixture.Market.DisposeAsync();await File.WriteAllBytesAsync(keyPath,originalKeys);await fixture.ReopenAsync();
        Check.Equal(ResultCode.LocalStoreUnavailable,(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","missing-version","missing-version@example.com",fixture.Password)).Code,"Old-only key backup rejected with newer DB");
        await fixture.Market.DisposeAsync();await File.WriteAllBytesAsync(keyPath,currentKeys);await fixture.ReopenAsync();
        Check.Equal(1000L,(await fixture.WalletAsync()).PostedCredits,"Key operations do not change ledger");
        await fixture.Market.DisposeAsync();
        var restoredKeyPath=Path.Combine(fixture.DirectoryPath,"paired-v1.dpapi");await File.WriteAllBytesAsync(restoredKeyPath,originalKeys);
        var store=await AccessStore.OpenAsync(originalDatabase,fixture.Terminal);var keys=await IdentityKeys.OpenAsync(restoredKeyPath,false);
        await using(var restored=new Marketplace(store,keys,fixture.Clock,fixture.Board,fixture.Source,sql.Sink))
        {await restored.RecoverAsync();var login=Check.Success(await restored.LoginAsync("ana-one",fixture.Password),"Paired restore login");Check.Equal(1000L,Check.Success(await restored.GetOwnAsync(login.SessionId),"Paired restore wallet").PostedCredits,"Paired restore ledger");}
        return new {RotatedVersion=version,DatabaseAuthorityVersionAfterFailedCandidate=selected,MissingKeysFailedClosed=true,CanonicalCollisionPreserved=true,PairedBackupRestore=true,PostedCredits=1000};
    }

    private static async Task<bool> RejectDuplicateAsync<T>(Fixture fixture,T duplicate)
    {
        using var session=await fixture.Market.Store.Gateway.OpenSessionAsync();session.BeginTransaction();
        var tx=new AccessTransaction(fixture.Market.Store,session,"ConstraintProbe",Guid.NewGuid(),fixture.Clock.UtcNow);
        try{await tx.InsertAsync(duplicate);session.Rollback();return false;}
        catch(OleDbException){session.Rollback();return true;}
    }
    private static T Clone<T>(T value)=>JsonSerializer.Deserialize<T>(JsonSerializer.Serialize(value))!;

    private static async Task<object> ClaimsAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"claims",sql);
        var account=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<AccountRow>())).Single(row=>row.UserId==fixture.User.UserId.ToString("D"));
        var duplicate=Clone(account);duplicate.UserId=Guid.NewGuid().ToString("D");duplicate.EmailIndex=Hashing.Text("new synthetic index");
        Check.True(await RejectDuplicateAsync(fixture,duplicate),"Real ACE username unique claim");
        duplicate=Clone(account);duplicate.UserId=Guid.NewGuid().ToString("D");duplicate.UsernameKey="DIFFERENT";
        Check.True(await RejectDuplicateAsync(fixture,duplicate),"Real ACE email-index unique claim");
        var slot=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<SlotRow>())).First();var alias=Clone(slot);alias.SlotId=Guid.NewGuid().ToString("D");
        Check.True(await RejectDuplicateAsync(fixture,alias),"Real ACE physical board/address uniqueness");
        var ledger=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<LedgerRow>())).Single();var duplicatedEffect=Clone(ledger);duplicatedEffect.EntryId=Guid.NewGuid().ToString("D");
        Check.True(await RejectDuplicateAsync(fixture,duplicatedEffect),"Real ACE welcome effect uniqueness");
        var row=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<OutboxRow>())).First();var duplicatedVersion=Clone(row);duplicatedVersion.EventId=Guid.NewGuid().ToString("D");
        Check.True(await RejectDuplicateAsync(fixture,duplicatedVersion),"Real ACE stream/version uniqueness");
        var start=new ProcessStartInfo(Environment.ProcessPath!){UseShellExecute=false,CreateNoWindow=true,RedirectStandardOutput=true,RedirectStandardError=true,WorkingDirectory=Directory.GetCurrentDirectory()};
        start.Environment.Remove("NEKOLIB_SQLSERVER_PASSWORD");start.ArgumentList.Add("lease");start.ArgumentList.Add(fixture.Market.Store.DatabasePath);start.ArgumentList.Add(fixture.Terminal);
        using var child=Process.Start(start)!;await child.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));Check.Equal(17,child.ExitCode,"Second process cannot acquire writer");
        await fixture.Market.DisposeAsync();var copiedPath=Path.Combine(fixture.DirectoryPath,"same-terminal-copy.accdb");File.Copy(Path.Combine(fixture.DirectoryPath,"local.accdb"),copiedPath);await fixture.ReopenAsync();
        start.ArgumentList[1]=copiedPath;
        using(var copied=Process.Start(start)!){await copied.WaitForExitAsync().WaitAsync(TimeSpan.FromSeconds(5));Check.Equal(17,copied.ExitCode,"A different database path cannot create a second terminal writer");}
        await fixture.Market.DisposeAsync();start.ArgumentList[0]="lease-hold";start.ArgumentList[1]=Path.Combine(fixture.DirectoryPath,"local.accdb");
        using(var owner=Process.Start(start)!)
        {
            Mutex? observer=null;
            try
            {
                Check.Equal("TERMINAL_WRITER_READY",await owner.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(5)),"Child owns terminal writer");
                observer=Mutex.OpenExisting(TerminalWriterLease.NameFor(fixture.Terminal));
                var denied=false;try{await using var impossible=await AccessStore.OpenAsync(copiedPath,fixture.Terminal);}catch(IOException){denied=true;}
                Check.True(denied,"Active child owns copied terminal authority");owner.Kill(true);await owner.WaitForExitAsync();await fixture.ReopenAsync();
                Check.True(fixture.Market.Store.AcquiredAbandonedWriterLease,"Abandoned kernel mutex is acquired and startup recovery runs");
            }
            finally{observer?.Dispose();if(!owner.HasExited){owner.Kill(true);await owner.WaitForExitAsync();}}
        }
        Check.True(!fixture.Market.Store.IsDegraded,"Direct failed constraint probes do not corrupt operational store");
        var stock=await fixture.StockAsync();var purchase=await fixture.BuyAsync(stock.Slot);
        var attempt=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<AttemptRow>())).Single();var attemptDuplicate=Clone(attempt);attemptDuplicate.AttemptId=Guid.NewGuid().ToString("D");
        Check.True(await RejectDuplicateAsync(fixture,attemptDuplicate),"One real attempt claim per unit");
        var hold=(await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<HoldRow>())).Single();Check.True(await RejectDuplicateAsync(fixture,hold),"One real hold per unit");
        await fixture.Sync.TickAsync();
        var sqlAliasRejected=false;try{await sql.Sink.Gateway.Insert("INSERT INTO DmpSlotRow SELECT TerminalId,@p1,Kind,BoardId,Address,Label,ProductId,ExemplarId,Capacity,OnHand,Enabled,PendingDisable,Revision,BusyUntilUtc,LastDurationMs FROM DmpSlotRow WHERE TerminalId=@p2 AND SlotId=@p3",SqlEventSink.P(Guid.NewGuid().ToString("D"),fixture.Terminal,stock.Slot.SlotId.ToString("D")));}catch(Microsoft.Data.SqlClient.SqlException error)when(error.Number is 2601 or 2627){sqlAliasRejected=true;}
        Check.True(sqlAliasRejected,"Real SQL terminal/board/address unique constraint");
        return new {ProviderClaims=new[]{"username","email-index","board-address","welcome-effect","stream-version","unit-attempt","unit-hold"},SecondProcessExit=child.ExitCode,DifferentPathSameTerminalDenied=true,AbandonedWriterReacquired=true,SqlPhysicalAliasRejected=true,Purchase=purchase.PurchaseId,Counts=await fixture.CountsAsync()};
    }
    private static async Task<object> SchemaGuardsAsync(string root,SqlFixture sql)
    {
        var variants=new List<object>();
        foreach(var kind in new[]{"Version","Fingerprint"})
        {
            await using var fixture=await Fixture.CreateAsync(root,"schema-"+kind,sql);
            await fixture.Market.Store.WriteAsync("QualificationSchemaCorruption",Guid.NewGuid(),fixture.Clock.UtcNow,async tx=>
            {var row=(await tx.AllAsync<SchemaRow>()).Single();if(kind=="Version")row.Version=999;else row.SchemaHash=new string('0',64);await tx.UpdateAsync(row,"SchemaId");return true;});
            var path=fixture.Market.Store.DatabasePath;await fixture.Market.DisposeAsync();var denied=false;
            try{await using var impossible=await AccessStore.OpenAsync(path,fixture.Terminal);}catch(InvalidOperationException){denied=true;}
            Check.True(denied,"Incompatible schema cannot be silently migrated or reset");
            using(var lease=new FileStream(path+".writer.lock",FileMode.Open,FileAccess.ReadWrite,FileShare.None)){Check.True(lease.CanWrite,"Failed open releases only its owned writer lease");}
            variants.Add(new{Kind=kind,OpenRejected=true,WriterLeaseReleased=true,ActuationCommands=fixture.Board.Commands.Count});
        }
        await using(var fixture=await Fixture.CreateAsync(root,"corrupt-stock",sql))
        {
            var stock=await fixture.StockAsync();await fixture.Market.Store.WriteAsync("QualificationStockCorruption",Guid.NewGuid(),fixture.Clock.UtcNow,async tx=>
            {var row=(await tx.ByIdAsync<SlotRow>("SlotId",stock.Slot.SlotId.ToString("D")))!;row.OnHand++;await tx.UpdateAsync(row,"SlotId");return true;});
            var failed=false;try{await fixture.ReopenAsync();}catch(LocalStoreException exception)when(exception.Stage=="StartupValidation"){failed=true;}
            Check.True(failed&&fixture.Market.Store.IsDegraded,"Stock/movement divergence inhibits operational startup");
            Check.Equal(ResultCode.LocalStoreUnavailable,(await fixture.Market.PurchaseAsync(new CommandContext(Guid.NewGuid(),Guid.Empty,"Rejected corrupted fixture"),new QuoteSnapshot(Guid.NewGuid(),stock.Slot.SlotId,stock.Product.ProductId,null,1,10,10,stock.Slot.Revision,stock.Product.Revision))).Code,"Corrupt store cannot admit physical work");
            Check.Equal(0,fixture.Board.Commands.Count,"Corruption triggers zero actuation");variants.Add(new{Kind="StockMovementDivergence",StartupRejected=true,ActuationCommands=0});
        }
        await using(var fixture=await Fixture.CreateAsync(root,"remote-schema",sql))
        {
            var rows=await fixture.Market.Store.ReadAsync(tx=>tx.AllAsync<OutboxRow>());var batch=SyncService.ToBatch(rows.Where(row=>row.TransactionId==rows[0].TransactionId).ToList());
            await sql.ExecuteAdminAsync("UPDATE DmpSchema SET Version=999");
            try{using var separate=new SqlEventSink(sql.ApplicationConnection);Check.Equal(ResultCode.Conflict,(await separate.ApplyAsync(batch)).Code,"Remote incompatible schema is a permanent visible conflict");}
            finally{await sql.ExecuteAdminAsync("UPDATE DmpSchema SET Version=1");}
            Check.Equal(0,(await sql.QueryAsync<SqlInboxRow>("SELECT * FROM DmpInbox WHERE TerminalId=@p1",fixture.Terminal)).Count,"Bad schema receives no business mutation");
            variants.Add(new{Kind="RemoteVersion",ApplyRejected=true,RemoteEffects=0});
        }
        return new{Variants=variants};
    }
}
