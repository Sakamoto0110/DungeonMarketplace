using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using DungeonMarketplace.Persistence;
using DungeonMarketplace.Integrations;
using Microsoft.Data.SqlClient;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class AssertionFailure(string message) : Exception(message);
internal static class Check
{
    internal static void True(bool value, string name) { if (!value) throw new AssertionFailure(name); }
    internal static void Equal<T>(T expected, T actual, string name) { if (!EqualityComparer<T>.Default.Equals(expected,actual)) throw new AssertionFailure(name + $": expected {expected}, observed {actual}"); }
    internal static T Success<T>(Result<T> result, string name) { Equal(ResultCode.Succeeded,result.Code,name+(result.SafeMessage is null?"":" ["+result.SafeMessage+"]")); return result.Value!; }
}
internal sealed class AcceleratedClock : IClock
{
    private long _utc = DateTimeOffset.UtcNow.UtcTicks; private long _elapsed;
    internal Func<TimeSpan,CancellationToken,Task>? DelayBoundary;
    public DateTimeOffset UtcNow => new(Interlocked.Read(ref _utc), TimeSpan.Zero);
    public long Timestamp => Interlocked.Read(ref _elapsed);
    public TimeSpan GetElapsed(long startTimestamp) => TimeSpan.FromTicks(Timestamp-startTimestamp);
    public async Task DelayAsync(TimeSpan duration, CancellationToken cancellationToken = default) { cancellationToken.ThrowIfCancellationRequested();if(DelayBoundary is not null)await DelayBoundary(duration,cancellationToken);Advance(duration); }
    internal void Advance(TimeSpan duration) { Interlocked.Add(ref _utc,duration.Ticks); Interlocked.Add(ref _elapsed,duration.Ticks); }
}
internal sealed class ScriptedBoard(AcceleratedClock clock) : IBoardAdapter
{
    internal readonly Queue<HardwareOutcome> Outcomes = new();
    internal readonly List<(DispatchWorkItem Work, DateTimeOffset Utc)> Commands = [];
    internal int ProbeCount;
    internal int HandoffCount;
    internal int InFlight;
    internal Func<DispatchWorkItem,CancellationToken,Task>? Boundary;
    internal Func<bool>? OutsideTransaction;
    public Task<BoardStatus> ProbeAsync(string boardId, CancellationToken cancellationToken = default)
    { ProbeCount++; return Task.FromResult(new BoardStatus(boardId,true,true,"Substitute peer",boardId=="PCB-A"?16:25,null)); }
    public async Task<ActuationEvidence> ActuateOnceAsync(DispatchWorkItem work, CancellationToken cancellationToken = default)
    {
        Check.True(OutsideTransaction?.Invoke() != false,"No local transaction across board handoff");
        HandoffCount++;
        HardwareOutcome outcome; lock(Outcomes) outcome=Outcomes.Count>0?Outcomes.Dequeue():HardwareOutcome.Accepted;
        if(outcome!=HardwareOutcome.NoEffectProven)lock (Commands) Commands.Add((work,clock.UtcNow));
        Interlocked.Increment(ref InFlight);
        try {if (Boundary is not null) await Boundary(work,cancellationToken);}
        finally{Interlocked.Decrement(ref InFlight);}
        var reference="substitute-attempt:"+work.AttemptId.ToString("D");
        return new ActuationEvidence(outcome,work.AttemptId,clock.UtcNow,outcome==HardwareOutcome.Unknown?[]:
            [new EvidenceReference(outcome==HardwareOutcome.Accepted?"SubstituteAck":"NoSendProof",reference,Hashing.Text(reference),"Explicitly substituted controller evidence")],"FixtureOutcome");
    }
}
internal sealed class CatalogSource : ICatalogSource
{
    internal int Calls;
    internal Func<ExternalResourceKey,string,ProductSnapshot>? Projection;
    internal Func<bool>? OutsideTransaction;
    public Task<Result<ProductSnapshot>> FetchAsync(ExternalResourceKey resource,string requestedLanguage,CancellationToken cancellationToken=default)
    {
        Calls++;
        Check.True(OutsideTransaction?.Invoke()!=false,"Catalog HTTP/source port outside local transaction");
        if(Projection is not null)return Task.FromResult(new Result<ProductSnapshot>(ResultCode.Succeeded,Projection(resource,requestedLanguage)));
        return Task.FromResult(new Result<ProductSnapshot>(ResultCode.Succeeded,new ProductSnapshot(Guid.NewGuid(),resource,
            resource.Collection=="monsters"?"Goblin":"Potion", "Substitute SRD data; no live HTTP request",requestedLanguage,resource.Collection=="monsters"?"pt-BR":"en",false,0,1)));
    }
}
internal sealed class RemoteBoundary(SqlEventSink actual) : IRemoteEventSink
{
    internal bool Offline;
    internal int Calls;
    internal Func<EventBatch,CancellationToken,Task<Result<IReadOnlyList<RemoteReceipt>>>>? Intercept;
    public async Task<Result<IReadOnlyList<RemoteReceipt>>> ApplyAsync(EventBatch batch,CancellationToken cancellationToken=default)
    { Calls++; return Offline?new(ResultCode.RemoteUnavailable,null):Intercept is not null?await Intercept(batch,cancellationToken):await actual.ApplyAsync(batch,cancellationToken); }
}

internal sealed class SqlFixture : IDisposable
{
    internal string DatabaseName { get; }
    internal string LoginName { get; }
    private readonly string _adminConnection;
    internal string ApplicationConnection { get; }
    internal SqlEventSink Sink { get; }
    private SqlFixture(string database,string login,string admin,string application) { DatabaseName=database;LoginName=login;_adminConnection=admin;ApplicationConnection=application;Sink=new SqlEventSink(application); }
    internal static async Task<SqlFixture> CreateAsync(string runName,string directory,int schemaVersion=2)
    {
        var password=Environment.GetEnvironmentVariable("NEKOLIB_SQLSERVER_PASSWORD"); if(string.IsNullOrEmpty(password))throw new InvalidOperationException("Authorized SQL route missing.");
        var suffix=Hashing.Text(runName)[..12]; var database="DungeonMarketplace_CoreData_"+suffix; var login="dmp_core_"+suffix;
        var masterBuilder=new SqlConnectionStringBuilder { DataSource="127.0.0.1,1433",InitialCatalog="master",UserID="sa",Password=password,Encrypt=true,TrustServerCertificate=true,ConnectTimeout=5,Pooling=false };
        await using var master=new SqlConnection(masterBuilder.ConnectionString);await master.OpenAsync();
        using(var exists=new SqlCommand("SELECT COUNT(*) FROM sys.databases WHERE name=@name",master))
        { exists.Parameters.AddWithValue("@name",database); if(Convert.ToInt32(await exists.ExecuteScalarAsync())!=0)throw new InvalidOperationException("Fresh qualification database already exists."); }
        await ExecuteAsync(master,"CREATE DATABASE ["+database+"]");
        var adminBuilder=new SqlConnectionStringBuilder(masterBuilder.ConnectionString){InitialCatalog=database};
        await using var admin=new SqlConnection(adminBuilder.ConnectionString);await admin.OpenAsync();
        foreach(var statement in AccessStore.ReadSchema("SqlV"+schemaVersion+".sql"))await ExecuteAsync(admin,statement);
        await ExecuteAsync(admin,"INSERT INTO DmpSchema(Marker,Version,SchemaHash) VALUES(N'DungeonMarketplace.CoreData.v"+schemaVersion+"',"+schemaVersion+",N'"+AccessStore.SchemaDigest("SqlV"+schemaVersion+".sql")+"')");
        var applicationPassword="Dmp!"+Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        Directory.CreateDirectory(directory);
        var plain=Encoding.UTF8.GetBytes(applicationPassword);
        try { await File.WriteAllBytesAsync(Path.Combine(directory,"sql-credential.dpapi"),ProtectedData.Protect(plain,null,DataProtectionScope.CurrentUser)); }
        finally { CryptographicOperations.ZeroMemory(plain); }
        using(var create=new SqlCommand("DECLARE @s nvarchar(max)=N'CREATE LOGIN ["+login+"] WITH PASSWORD='+QUOTENAME(@password,'''')+N', CHECK_POLICY=ON, DEFAULT_DATABASE=["+database+"]';EXEC(@s);",master))
        { create.Parameters.AddWithValue("@password",applicationPassword);await create.ExecuteNonQueryAsync(); }
        await ExecuteAsync(admin,"CREATE USER ["+login+"] FOR LOGIN ["+login+"]");
        var immutable=new HashSet<string>{"DmpInbox","DmpLedgerRow","DmpMovementRow","DmpResolutionRow","DmpAuditRow","DmpRemoteConflict","DmpExemplarRow"};
        using(var tables=new SqlCommand("SELECT name FROM sys.tables",admin))
        {
            var names=new List<string>();using(var reader=await tables.ExecuteReaderAsync()){while(await reader.ReadAsync())names.Add(reader.GetString(0));}
            foreach(var name in names)await ExecuteAsync(admin,"GRANT "+(name=="DmpSchema"?"SELECT":name=="DmpCatalogAttributeRow"?"SELECT,INSERT,UPDATE,DELETE":immutable.Contains(name)?"SELECT,INSERT":"SELECT,INSERT,UPDATE")+" ON OBJECT::dbo.["+name+"] TO ["+login+"]");
        }
        var application=new SqlConnectionStringBuilder { DataSource="127.0.0.1,1433",InitialCatalog=database,UserID=login,Password=applicationPassword,Encrypt=true,TrustServerCertificate=true,ConnectTimeout=5,Pooling=false };
        return new SqlFixture(database,login,adminBuilder.ConnectionString,application.ConnectionString);
    }
    internal async Task ExecuteAdminAsync(string sql,params object?[] values)
    {
        await using var connection=new SqlConnection(_adminConnection);await connection.OpenAsync();using var command=new SqlCommand(sql,connection){CommandTimeout=5};
        foreach(var value in values.Select((item,index)=>(item,index)))command.Parameters.AddWithValue("@p"+(value.index+1),value.item??DBNull.Value);await command.ExecuteNonQueryAsync();
    }
    internal Task UpgradeAsync()=>SqlSchemaMaintenance.UpgradeVersion1Async(_adminConnection,LoginName);
    private static async Task ExecuteAsync(SqlConnection connection,string sql){using var command=new SqlCommand(sql,connection){CommandTimeout=15};await command.ExecuteNonQueryAsync();}
    internal Task<List<T>> QueryAsync<T>(string sql,params object?[] values) where T:new()=>Sink.Gateway.GetDto<T>(sql,SqlEventSink.P(values));
    public void Dispose()=>Sink.Dispose();
}

internal sealed class Fixture : IAsyncDisposable
{
    internal readonly string DirectoryPath;
    internal readonly string Terminal;
    internal readonly SqlFixture Sql;
    internal readonly AcceleratedClock Clock=new();
    internal readonly ScriptedBoard Board;
    internal readonly CatalogSource Source=new();
    internal Marketplace Market=null!;
    internal SessionSnapshot Operator=null!,Administrator=null!,Superuser=null!,User=null!;
    internal readonly string Password="Qualification!"+Guid.NewGuid().ToString("N");
    internal RemoteBoundary Remote;
    internal SyncService Sync=null!;
    internal ICatalogAssetVerifier? Assets;
    internal IRemoteCatalogStore? CatalogStore;
    internal ICatalogSource? ActualSource;
    internal IBoardAdapter? ActualBoard;
    internal IClock? ActualClock;
    internal bool DevelopmentTools;
    internal int ActuationCount=>(ActualBoard is SerialControllerAdapter adapter?adapter:ActualBoard is SwitchedBoard switched?switched.Target as SerialControllerAdapter:null)?.Counters.Sum(row=>row.ActuationCommands)??Board.Commands.Count;
    internal int ProbeCount=>(ActualBoard is SerialControllerAdapter adapter?adapter:ActualBoard is SwitchedBoard switched?switched.Target as SerialControllerAdapter:null)?.Counters.Sum(row=>row.ReadOnlyProbes)??Board.ProbeCount;
    private Fixture(string path,string terminal,SqlFixture sql){DirectoryPath=path;Terminal=terminal;Sql=sql;Board=new ScriptedBoard(Clock);Remote=new RemoteBoundary(sql.Sink);}
    internal static async Task<Fixture> CreateAsync(string root,string name,SqlFixture sql,bool createUser=true,ICatalogAssetVerifier? assets=null,IRemoteCatalogStore? catalogStore=null,ICatalogSource? actualSource=null,IBoardAdapter? actualBoard=null,IClock? actualClock=null,bool developmentTools=false)
    {
        var path=Path.Combine(root,name);Directory.CreateDirectory(path);var fixture=new Fixture(path,"DMP-"+Hashing.Text(path)[..24],sql);
        fixture.Assets=assets;fixture.CatalogStore=catalogStore;fixture.ActualSource=actualSource;
        fixture.ActualBoard=actualBoard;fixture.ActualClock=actualClock;
        fixture.DevelopmentTools=developmentTools;
        await fixture.OpenAsync();await fixture.Market.ProvisionDemoStaffAsync();await fixture.LoginStaffAsync();
        if(createUser)fixture.User=Check.Success(await fixture.Market.RegisterAsync(Guid.NewGuid(),"Ana","ana-one","ana-one@example.com",fixture.Password),"Fixture signup");
        return fixture;
    }
    private async Task OpenAsync()
    {
        var store=await AccessStore.OpenAsync(Path.Combine(DirectoryPath,"local.accdb"),Terminal);
        var keys=await IdentityKeys.OpenAsync(Path.Combine(DirectoryPath,"identity.dpapi"),store.CreatedNew);
        Market=new Marketplace(store,keys,ActualClock??Clock,ActualBoard??Board,ActualSource??Source,CatalogStore??Sql.Sink,Assets,developmentFaultsEnabled:DevelopmentTools);Board.OutsideTransaction=()=>Market.Store.ActiveTransactions==0;
        Source.OutsideTransaction=()=>Market.Store.ActiveTransactions==0;
        await Market.RecoverAsync();Sync=new SyncService(store,Remote,Clock);
    }
    internal async Task ReopenAsync(){await Market.DisposeAsync();await OpenAsync();await LoginStaffAsync();var login=await Market.LoginAsync("ana-one",Password);if(login.Code==ResultCode.Succeeded)User=login.Value!;}
    internal async Task LoginStaffAsync()
    {
        Operator=Check.Success(await Market.LoginAsync("neko-op","123456"),"Operator login");Administrator=Check.Success(await Market.LoginAsync("neko-adm","123456"),"Admin login");Superuser=Check.Success(await Market.LoginAsync("neko-su","123456"),"Superuser login");
    }
    internal CommandContext Context(SessionSnapshot? user=null,string reason="Synthetic qualification command",Guid? operation=null)=>new(operation??Guid.NewGuid(),(user??Administrator).SessionId,reason);
    internal async Task<(ProductSnapshot Product,SlotSnapshot Slot)> StockAsync(DispensingKind kind=DispensingKind.Spring,int quantity=3,long price=10,int ordinal=0)
    {
        var key=new ExternalResourceKey("dnd5eapi","2014",kind==DispensingKind.Spring?"magic-items":"monsters",kind==DispensingKind.Spring?"potion-of-healing-common":"goblin");
        var product=Check.Success(await Market.ImportAsync(Context(),key,"pt-BR"),"Import");
        product=Check.Success(await Market.ApproveAsync(Context(),product.ProductId),"Approve");
        product=Check.Success(await Market.SetPriceAsync(Context(),product.ProductId,price,product.Revision),"Price");
        var slot=(await Market.GetSlotsAsync()).Where(slot=>slot.Kind==kind).OrderBy(slot=>slot.Address).ElementAt(ordinal);
        slot=Check.Success(await Market.AllocateAsync(Context(),slot.SlotId,product.ProductId,kind==DispensingKind.Spring?Math.Max(quantity,10):1,slot.Revision),"Allocate");
        var exemplar=kind==DispensingKind.Spring?null:new ExemplarSnapshot(Guid.NewGuid(),product.ProductId,"Grik","Goblin",7,"{\"str\":8,\"dex\":14}","Synthetic individual");
        slot=Check.Success(await Market.ReplenishAsync(Context(Operator),slot.SlotId,product.ProductId,quantity,exemplar,slot.Revision),"Replenish");return(product,slot);
    }
    internal async Task<PurchaseSnapshot> BuyAsync(SlotSnapshot slot,int quantity=1,SessionSnapshot? user=null)
    { var actor=user??User;var quote=Check.Success(await Market.QuoteAsync(actor.SessionId,slot.SlotId,quantity),"Quote");return Check.Success(await Market.PurchaseAsync(Context(actor,"Purchase qualification"),quote),"Purchase"); }
    internal async Task<WalletSnapshot> WalletAsync()=>Check.Success(await Market.GetOwnAsync(User.SessionId),"Wallet");
    internal async Task<object> CountsAsync()=>await Market.Store.ReadAsync(async tx=>new
    { Terminal,Ledger=(await tx.AllAsync<LedgerRow>()).Count,Holds=(await tx.AllAsync<HoldRow>()).Count(row=>row.Status==0),OnHand=(await tx.AllAsync<SlotRow>()).Sum(row=>row.OnHand),
      OutboxPending=(await tx.AllAsync<OutboxRow>()).Count(row=>row.State is 0 or 1),OutboxConflicts=(await tx.AllAsync<OutboxRow>()).Count(row=>row.State==3),ActuationCommands=ActuationCount,ReadOnlyProbes=ProbeCount });
    public async ValueTask DisposeAsync()=>await Market.DisposeAsync();
}
