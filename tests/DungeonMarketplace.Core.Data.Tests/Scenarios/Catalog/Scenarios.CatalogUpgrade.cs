using System.Data.OleDb;
using System.Security.Cryptography;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Persistence;
using NekoLib.Data.Connection;
using NekoLib.Data.Gateway;
using NekoLib.Data.Query;

namespace DungeonMarketplace.Core.Data.Tests;

internal static partial class Scenarios
{
    internal static IReadOnlyList<Scenario> IntegrationDataCases=>[
        new("I-V2-UPGRADE","Populated real ACE v1 upgrade, failure retention, SQL additive transaction",UpgradeAsync),
        new("I-CATALOG-ROWS","Real SQL/local locale variants, source attributes and local authority",CatalogRowsAsync),
        new("I-HTTP-FIXTURES","NekoLib.Http faults, verified media repair and real-store cache preservation",HttpFixturesAsync),
        new("I-HTTP-LIVE","Actual D&D category/member, spell and goblin through real SQL/ACE",HttpLiveAsync),
        new("B02-WELCOME","Durable signup and one welcome effect on v2",IdentityAsync),
        new("X17-PARTIAL","Original-price Unknown and D10 on v2",PartialAsync)
    ];
    private static async Task<object> UpgradeAsync(string root,SqlFixture sql)
    {
        var historical=Path.Combine(Directory.GetCurrentDirectory(),"work","core-data","core-sync-fix-attempt-02","sy06");
        var source=Path.Combine(historical,"local.accdb");var sourceHash=Hashing.Bytes(await File.ReadAllBytesAsync(source));
        var outcomes=new List<object>();
        foreach(var cut in new[]{"BeforeReplace","Replaced","Success"})
        {
            var directory=Path.Combine(root,"upgrade-"+cut);Directory.CreateDirectory(directory);var path=Path.Combine(directory,"local.accdb");var keyPath=Path.Combine(directory,"identity.dpapi");
            File.Copy(source,path);File.Copy(Path.Combine(historical,"identity.dpapi"),keyPath);
            var connection=new OleDbConnectionStringBuilder{Provider="Microsoft.ACE.OLEDB.16.0",DataSource=path}.ConnectionString;
            string terminal;List<OutboxRow> originalEvents;List<HoldRow> holds;List<LedgerRow> ledger;string protectedRows;
            using(var context=new QueryExecutionContext(new DbConnectionAbstractFactory<OleDbConnection>(connection),new AccessQueryTranslator()))
            {
                var gateway=new DatabaseGateway(context);terminal=(await gateway.GetDto<SchemaRow>("SELECT * FROM SchemaRow")).Single().TerminalId;
                // Explicit fixture staging: replay all retained original bytes to a fresh SQL receiver.
                await gateway.Update("UPDATE OutboxRow SET State=0,LeaseId='',LeaseUntilUtc='',NextAttemptUtc=''");
                originalEvents=await gateway.GetDto<OutboxRow>("SELECT * FROM OutboxRow ORDER BY EventSeq");holds=await gateway.GetDto<HoldRow>("SELECT * FROM HoldRow");ledger=await gateway.GetDto<LedgerRow>("SELECT * FROM LedgerRow");
                protectedRows=JsonSerializer.Serialize(new{Accounts=await gateway.GetDto<AccountRow>("SELECT * FROM AccountRow ORDER BY UserId"),Units=await gateway.GetDto<UnitRow>("SELECT * FROM UnitRow ORDER BY UnitId"),Attempts=await gateway.GetDto<AttemptRow>("SELECT * FROM AttemptRow ORDER BY AttemptId"),Purchases=await gateway.GetDto<PurchaseRow>("SELECT * FROM PurchaseRow ORDER BY PurchaseId")});
                Check.True(holds.Any(row=>row.Status==0)&& (await gateway.GetDto<UnitRow>("SELECT * FROM UnitRow")).Any(row=>row.State==(int)UnitState.Unknown),"Legacy fixture contains actual original hold and Unknown");
            }
            var blocked=false;try{await using var noImplicit=await AccessStore.OpenAsync(path,terminal);}catch(InvalidOperationException){blocked=true;}Check.True(blocked,"No implicit v1 reset/upgrade");
            var baselineHash=Hashing.Bytes(await File.ReadAllBytesAsync(path));var exclusive=false;
            AccessStore.UpgradeBoundary=stage=>
            {
                if(stage=="BeforeReplace")
                {
                    var competing=Path.Combine(directory,"competing-copy.accdb");File.Copy(path,competing);
                    try{AccessStore.OpenAsync(competing,terminal).GetAwaiter().GetResult().DisposeAsync().AsTask().GetAwaiter().GetResult();}catch(IOException){exclusive=true;}
                }
                if(stage==cut)throw new IOException("Injected maintenance cut");
            };
            var failed=false;try{await using var upgrading=await AccessStore.OpenUpgradedAsync(path,terminal,keyPath);}catch(IOException){failed=true;}finally{AccessStore.UpgradeBoundary=null;}
            Check.Equal(cut!="Success",failed,"Expected maintenance failure seam");
            Check.True(exclusive,"Same TerminalId authority is held across candidate validation/replacement");
            if(cut=="BeforeReplace")Check.Equal(baselineHash,Hashing.Bytes(await File.ReadAllBytesAsync(path)),"Interrupted candidate leaves original v1 file byte-identical");
            await using var store=cut=="BeforeReplace"?await AccessStore.OpenUpgradedAsync(path,terminal,keyPath):await AccessStore.OpenAsync(path,terminal);
            var current=await store.ReadAsync(async tx=>new{Events=await tx.QueryAsync<OutboxRow>("SELECT * FROM OutboxRow ORDER BY EventSeq"),Holds=await tx.AllAsync<HoldRow>(),Ledger=await tx.AllAsync<LedgerRow>(),Schema=(await tx.AllAsync<SchemaRow>()).Single()});
            Check.Equal(JsonSerializer.Serialize(originalEvents),JsonSerializer.Serialize(current.Events),"Upgrade preserves every original event byte/identity and pending metadata");
            Check.Equal(JsonSerializer.Serialize(holds),JsonSerializer.Serialize(current.Holds),"Original holds preserved");Check.Equal(JsonSerializer.Serialize(ledger),JsonSerializer.Serialize(current.Ledger),"Ledger preserved");Check.Equal(2,current.Schema.Version,"v2 maintenance result");
            var protectedAfter=await store.ReadAsync(async tx=>JsonSerializer.Serialize(new{Accounts=await tx.QueryAsync<AccountRow>("SELECT * FROM AccountRow ORDER BY UserId"),Units=await tx.QueryAsync<UnitRow>("SELECT * FROM UnitRow ORDER BY UnitId"),Attempts=await tx.QueryAsync<AttemptRow>("SELECT * FROM AttemptRow ORDER BY AttemptId"),Purchases=await tx.QueryAsync<PurchaseRow>("SELECT * FROM PurchaseRow ORDER BY PurchaseId")}));
            Check.Equal(protectedRows,protectedAfter,"Credentials/roles/protected email/purchases/Unknown/attempt fields preserved exactly");
            var backup=Directory.GetDirectories(Path.GetDirectoryName(path)!,"local.accdb.upgrade-v2-*").Single(dir=>File.Exists(Path.Combine(dir,"original-v1.accdb")));
            var currentKeyBytes=await File.ReadAllBytesAsync(keyPath);
            Check.True(File.ReadAllBytes(Path.Combine(backup,"identity.dpapi")).AsSpan().SequenceEqual(currentKeyBytes),"Compatible paired key backup retained");
            if(cut=="Success")
            {
                var sync=new SyncService(store,sql.Sink,new AcceleratedClock());await sync.TickAsync();Check.Equal(0,(await sync.GetStatusAsync()).PendingCount,"Original v1 events converge through v2 receiver");
            }
            outcomes.Add(new{Cut=cut,FailureRetained=failed,LedgerEntries=ledger.Count,ActiveHolds=holds.Count(row=>row.Status==0),OriginalEvents=originalEvents.Count,BackupRetained=true,CredentialsAndUnknownFieldsPreserved=true,ExclusiveAcrossReplacement=true});
        }
        Check.Equal(sourceHash,Hashing.Bytes(await File.ReadAllBytesAsync(source)),"Historical v1 source untouched");
        using var legacy=await SqlFixture.CreateAsync(Path.GetFileName(root)+"-upgrade-sql",Path.Combine(root,"upgrade-sql-private"),1);
        await legacy.ExecuteAdminAsync("INSERT INTO DmpCatalogMaster(ProductId,SourceKey,Provider,Ruleset,Collection,ResourceIndex,Name,Description,RequestedLanguage,ServedLanguage,Approved,Price,Revision,MasterRevision) VALUES(@p1,@p2,N'dnd5eapi',N'2014',N'monsters',N'legacy',N'Legacy',N'Preserved',N'pt-BR',N'',0,0,1,1)",Guid.NewGuid().ToString("D"),"dnd5eapi|2014|monsters|legacy");
        SqlSchemaMaintenance.BeforeUpgradeCommit=()=>throw new IOException("Injected SQL maintenance rollback");var rolled=false;
        try{await legacy.UpgradeAsync();}catch(IOException){rolled=true;}finally{SqlSchemaMaintenance.BeforeUpgradeCommit=null;}
        Check.True(rolled,"SQL maintenance rollback injected");Check.Equal(1,(await legacy.QueryAsync<SqlSchemaRow>("SELECT * FROM DmpSchema")).Single().Version,"SQL DDL+marker rollback together");
        await legacy.UpgradeAsync();Check.Equal(2,(await legacy.QueryAsync<SqlSchemaRow>("SELECT * FROM DmpSchema")).Single().Version,"SQL explicit v2 upgrade");
        Check.Equal(1,(await legacy.QueryAsync<ProductRow>("SELECT * FROM DmpCatalogMaster")).Count,"SQL original master retained");
        return new{Local=outcomes,HistoricalSourceSha256=sourceHash,HistoricalSourceUnchanged=true,SqlRollback=true,SqlUpgrade=true,Fixture="Copy of accepted real v1 Unknown fixture; delivery metadata explicitly staged pending before baseline; no source mutation"};
    }
    private static async Task<object> CatalogRowsAsync(string root,SqlFixture sql)
    {
        await using var fixture=await Fixture.CreateAsync(root,"catalog-v2",sql);var stock=await fixture.StockAsync();var before=await fixture.WalletAsync();
        fixture.Source.Projection=(key,lang)=>new ProductSnapshot(Guid.NewGuid(),key,"Source "+lang,"Verified synthetic provenance fixture",lang,lang=="pt-BR"?"en":null,false,0,1)
        {CatalogVariants=[new CatalogVariantSnapshot(lang,lang=="pt-BR"?"en":null,"Source "+lang,"Verified synthetic provenance fixture","https://www.dnd5eapi.co/api/2014/"+key.Collection+"/"+key.Index,Hashing.Text(lang),Hashing.Text(lang),fixture.Clock.UtcNow,new CatalogImageSnapshot("","","","",0,0,CatalogImageStatus.NotProvided),"UnverifiedSourceLicense","SRD source; artwork license not established",[new CatalogAttributeSnapshot("hit_points",CatalogAttributeKind.Number,"7"),new CatalogAttributeSnapshot("strength",CatalogAttributeKind.Number,"8")])]};
        var resource=stock.Product.Source;var pt=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),resource,"pt-BR"),"Locale pt import");var en=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),resource,"en"),"Locale en import");
        Check.Equal(pt.ProductId,en.ProductId,"Locale does not split identity");Check.Equal(2,en.CatalogVariants.Count,"Other locale retained");Check.True(en.CatalogVariants.Single(row=>row.RequestedLanguage=="en").ServedLanguage is null,"Absent Content-Language remains unknown");
        var products=await fixture.Market.GetProductsAsync();var product=products.Single(row=>row.ProductId==stock.Product.ProductId);Check.True(product.Approved&&product.PriceCredits==10,"Local price/approval preserved");Check.Equal(2,product.CatalogVariants.Count,"Read surface has durable variants");
        Check.Equal("7",product.CatalogVariants[0].Attributes.Single(row=>row.Name=="hit_points").Value,"Typed source HP persists");
        Check.Equal(before.PostedCredits,(await fixture.WalletAsync()).PostedCredits,"Catalog changes no wallet");Check.Equal(3,(await fixture.Market.GetSlotsAsync()).Single(row=>row.SlotId==stock.Slot.SlotId).OnHand,"Catalog changes no stock");
        await fixture.ReopenAsync();Check.Equal(2,(await fixture.Market.GetProductsAsync()).Single(row=>row.ProductId==stock.Product.ProductId).CatalogVariants.Count,"Offline reopen retains locale snapshots");
        return new{ProductId=product.ProductId,LocaleVariants=2,ImportedHitPoints=7,ApprovalPreserved=true,PricePreserved=10,StockPreserved=3,WalletPreserved=true,Source="Substitute fields; real ACE+SQL, no HTTP or media claim"};
    }
}
