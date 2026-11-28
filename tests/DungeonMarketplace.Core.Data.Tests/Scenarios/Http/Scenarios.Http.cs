using System.Net;
using System.Diagnostics;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;
using DungeonMarketplace.Persistence;
using DungeonMarketplace.Integrations;

namespace DungeonMarketplace.Core.Data.Tests;

internal sealed class CatalogHandler(Func<HttpRequestMessage,CancellationToken,Task<HttpResponseMessage>> send):HttpMessageHandler
{
    protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request,CancellationToken token)=>send(request,token);
}
internal sealed class EndlessImageBody:Stream
{
    public override bool CanRead=>true;public override bool CanSeek=>false;public override bool CanWrite=>false;
    public override long Length=>throw new NotSupportedException();public override long Position{get=>throw new NotSupportedException();set=>throw new NotSupportedException();}
    public override void Flush()=>throw new NotSupportedException();public override int Read(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer,CancellationToken token=default){await Task.Delay(Timeout.Infinite,token);return 0;}
    public override long Seek(long offset,SeekOrigin origin)=>throw new NotSupportedException();public override void SetLength(long value)=>throw new NotSupportedException();public override void Write(byte[] buffer,int offset,int count)=>throw new NotSupportedException();
}
internal sealed class CatalogTestTime:TimeProvider
{
    private DateTimeOffset _now=DateTimeOffset.UtcNow;
    public override DateTimeOffset GetUtcNow()=>_now;
    internal void Advance(TimeSpan duration)=>_now+=duration;
}
internal sealed class AssetBoundary(CatalogMediaCache actual):ICatalogAssetVerifier
{
    internal bool Unavailable;
    public Task<CatalogImageSnapshot> EnsureLocalAsync(CatalogImageSnapshot image,CancellationToken token=default)=>Unavailable?Task.FromResult(image with{Status=CatalogImageStatus.Unavailable,CacheKey=""}):actual.EnsureLocalAsync(image,token);
}
internal sealed class CatalogStoreBoundary(IRemoteCatalogStore actual):IRemoteCatalogStore
{
    internal bool WrongIdentity;
    public async Task<Result<ProductSnapshot>> ImportAsync(ProductSnapshot source,CancellationToken token=default)
    {var result=await actual.ImportAsync(source,token);return WrongIdentity&&result.Value is not null?result with{Value=result.Value with{ProductId=Guid.NewGuid()}}:result;}
    public Task<Result<IReadOnlyList<ProductSnapshot>>> DownloadAsync(CancellationToken token=default)=>actual.DownloadAsync(token);
}
internal static partial class Scenarios
{
    private static byte[] ImageFixture()
    {
        var bitmap=BitmapSource.Create(1,1,96,96,PixelFormats.Bgra32,null,new byte[]{77,184,255,255},4);bitmap.Freeze();
        var encoder=new PngBitmapEncoder();encoder.Frames.Add(BitmapFrame.Create(bitmap));using var stream=new MemoryStream();encoder.Save(stream);return stream.ToArray();
    }
    private static async Task<object> HttpFixturesAsync(string root,SqlFixture sql)
    {
        var mode="success";var apiCalls=0;var mediaCalls=0;var png=ImageFixture();var providerTime=new CatalogTestTime();
        using var media=new CatalogMediaCache(Path.Combine(root,"http-media"),new CatalogHandler((request,token)=>
        {mediaCalls++;return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new ByteArrayContent(png){Headers={ContentType=new("image/png")}}});}));
        using var source=new DndCatalogSource(media,new CatalogHandler(async(request,token)=>
        {
            Check.True(request.Headers.Authorization is null,"Anonymous catalog GET");apiCalls++;
            if(mode=="timeout"){await Task.Delay(Timeout.Infinite,token);throw new OperationCanceledException(token);}
            if(mode=="404")return new(HttpStatusCode.NotFound){Content=new StringContent("{}")};
            if(mode=="429"){mode="success";var limited=new HttpResponseMessage((HttpStatusCode)429){Content=new StringContent("{}")};limited.Headers.TryAddWithoutValidation("Retry-After","0");return limited;}
            if(mode=="429-long"){var limited=new HttpResponseMessage((HttpStatusCode)429){Content=new StringContent("{}")};limited.Headers.TryAddWithoutValidation("Retry-After","60");return limited;}
            if(mode=="429-huge"){var limited=new HttpResponseMessage((HttpStatusCode)429){Content=new StringContent("{}")};limited.Headers.TryAddWithoutValidation("Retry-After","999999999999999999999999999");return limited;}
            if(mode=="malformed")return new(HttpStatusCode.OK){Content=new StringContent("{")};
            if(mode=="oversized")return new(HttpStatusCode.OK){Content=new StringContent(new string('x',1024*1024+1))};
            var parts=request.RequestUri!.AbsolutePath.Split('/',StringSplitOptions.RemoveEmptyEntries);var index=parts[^1];
            var body=JsonSerializer.Serialize(new{index,name="Synthetic "+index,url=request.RequestUri.AbsolutePath,desc=new[]{"Fixture source data"},image="/api/images/fixture.png",hit_points=7,strength=8,dexterity=14,constitution=10,intelligence=10,wisdom=8,charisma=8,level=1,school=new{index="abjuration",name="Abjuration"}});
            var response=new HttpResponseMessage(HttpStatusCode.OK){Content=new StringContent(body,Encoding.UTF8,"application/json")};response.Content.Headers.ContentLanguage.Add("en");return response;
        }),TimeSpan.FromMilliseconds(100),providerTime);
        var observations=new List<CatalogHttpObservation>();source.Observe=observations.Add;var assets=new AssetBoundary(media){Unavailable=true};var remote=new CatalogStoreBoundary(sql.Sink);
        await using var fixture=await Fixture.CreateAsync(root,"http-fixture",sql,assets:assets,catalogStore:remote,actualSource:source);
        var key=new ExternalResourceKey("dnd5eapi","2014","monsters","goblin");var first=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),key,"pt-BR"),"Actual NekoLib.Http fixture path");
        Check.Equal(CatalogImageStatus.Unavailable,first.CatalogVariants.Single().Image.Status,"Unavailable local file not activated as verified");
        var masterBefore=(await sql.QueryAsync<ProductRow>("SELECT * FROM DmpCatalogMaster WHERE ProductId=@p1",first.ProductId.ToString("D"))).Single().Revision;
        assets.Unavailable=false;var callsBeforeRepair=apiCalls;Check.Success(await fixture.Market.RefreshCatalogAsync(fixture.Administrator.SessionId),"Repair same source revision cache");
        var repaired=(await fixture.Market.GetProductsAsync()).Single(row=>row.ProductId==first.ProductId);var artwork=repaired.CatalogVariants.Single().Image;
        Check.Equal(CatalogImageStatus.Verified,artwork.Status,"Verified asset repairs same-master-revision activation");Check.Equal(callsBeforeRepair,apiCalls,"Cache repair does not refetch JSON");
        Check.Equal(masterBefore,(await sql.QueryAsync<ProductRow>("SELECT * FROM DmpCatalogMaster WHERE ProductId=@p1",first.ProductId.ToString("D"))).Single().Revision,"Availability repair invents no source revision");
        Check.True(await media.IsVerifiedAsync(artwork),"Hash/type/dimensions verified from actual fixture bytes");
        var path=await media.ResolveVerifiedPathAsync(artwork);await File.WriteAllBytesAsync(path!,[0,1,2]);Check.True(!await media.IsVerifiedAsync(artwork),"Corruption detected before render");
        var recovered=await media.EnsureLocalAsync(artwork);Check.Equal(artwork.Sha256,recovered.Sha256,"Content-addressed repair matches original hash");
        var priorMedia=mediaCalls;var traversal=await media.EnsureLocalAsync(artwork with{CacheKey="../escape.png"});Check.Equal(CatalogImageStatus.Invalid,traversal.Status,"SQL path traversal rejected");Check.Equal(priorMedia,mediaCalls,"Invalid key performs no download");
        var invalid=first with{CatalogVariants=[new CatalogVariantSnapshot("pt-BR","en","Bad MIME","",first.CatalogVariants[0].SourceUrl,first.CatalogVariants[0].ContentSha256,"fixture",DateTimeOffset.UtcNow,artwork with{MediaType="image/gif",CacheKey=artwork.Sha256+".invalid"},"Unverified","",[])]};
        Check.Equal(ResultCode.Validation,(await sql.Sink.ImportAsync(invalid)).Code,"Unsupported Verified MIME cannot reach persistence");
        var before=JsonSerializer.Serialize(await fixture.Market.GetProductsAsync());
        var faultEvidence=new List<object>();
        foreach(var fault in new[]{"404","malformed","oversized","timeout"})
        {mode=fault;var outcome=await fixture.Market.ImportAsync(fixture.Context(),key,"pt-BR");Check.Equal(ResultCode.RemoteUnavailable,outcome.Code,"HTTP fault classified "+fault);Check.Equal(before,JsonSerializer.Serialize(await fixture.Market.GetProductsAsync()),"Last verified cache preserved "+fault);faultEvidence.Add(new{Fault=fault,Result=outcome.Code.ToString(),LastCachePreserved=true});}
        mode="429";Check.Success(await fixture.Market.ImportAsync(fixture.Context(),key,"pt-BR"),"Consumer Retry-After retry");Check.True(observations.Any(row=>row.Status==429)&&observations.Any(row=>row.Attempt==2&&row.Status==200),"429 and later attempt recorded");
        mode="429-long";var callsBeforeDeferral=apiCalls;var suppressed=await Task.WhenAll(source.FetchAsync(key,"pt-BR"),source.FetchAsync(key,"pt-BR"));Check.True(suppressed.All(result=>result.Code==ResultCode.RemoteUnavailable),"Long Retry-After defers concurrent calls");Check.Equal(callsBeforeDeferral+1,apiCalls,"Only one send across calls before valid Retry-After");Check.Equal(providerTime.GetUtcNow().AddSeconds(60),source.RetryNotBeforeUtc!.Value,"Exact long provider deadline retained");Check.True(observations.Any(row=>row.Outcome=="RetryAfterDeferred")&&observations.Any(row=>row.Outcome=="ProviderNotBefore"),"Retry deferral/suppression visible");providerTime.Advance(TimeSpan.FromSeconds(61));mode="success";
        using var stalledMedia=new CatalogMediaCache(Path.Combine(root,"stalled-media"),new CatalogHandler((request,token)=>Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK){Content=new StreamContent(new EndlessImageBody()){Headers={ContentType=new("image/png")}}})),TimeSpan.FromMilliseconds(50));
        var stalledTimer=Stopwatch.StartNew();var stalled=await stalledMedia.FetchAsync("https://www.dnd5eapi.co/api/images/stalled.png");stalledTimer.Stop();Check.Equal(CatalogImageStatus.Unavailable,stalled.Status,"Media body deadline covers immediate headers and endless body");Check.True(stalledTimer.ElapsedMilliseconds<1500,"Media body deadline is bounded");
        remote.WrongIdentity=true;Check.Equal(ResultCode.Conflict,(await fixture.Market.ImportAsync(fixture.Context(),key,"en")).Code,"Same source key cannot silently remap product identity");remote.WrongIdentity=false;
        Check.True(!fixture.Market.Store.IsDegraded,"Invalid source/identity requests leave store healthy");
        await fixture.ReopenAsync();var offline=(await fixture.Market.GetProductsAsync()).Single(row=>row.ProductId==first.ProductId);Check.True(await media.IsVerifiedAsync(offline.CatalogVariants.Single().Image),"Offline reopen keeps usable verified image");
        mode="429-huge";var beforeHuge=apiCalls;await source.FetchAsync(key,"pt-BR");await source.FetchAsync(key,"pt-BR");Check.Equal(beforeHuge+1,apiCalls,"Huge Retry-After stays suppressed without numeric overflow");Check.Equal(DateTimeOffset.MaxValue,source.RetryNotBeforeUtc!.Value,"Unrepresentable provider deadline saturates conservatively");
        return new{ProductId=first.ProductId,ApiCalls=apiCalls,MediaCalls=mediaCalls,Faults=faultEvidence,Observations=observations,ImageHash=artwork.Sha256,ImageWidth=1,ImageHeight=1,SameRevisionRepair=true,PathTraversalRejected=true,IdentityMismatchRejected=true,OfflineReopen=true,LongRetryAfterDeferred=true,EndlessMediaBodyDeadlineMs=stalledTimer.ElapsedMilliseconds,Classification="Real NekoLib.Http via injected handlers; real ACE/SQL; synthetic one-pixel PNG; no live provider"};
    }
    private static async Task<object> HttpLiveAsync(string root,SqlFixture sql)
    {
        using var media=new CatalogMediaCache(Path.Combine(root,"live-media"));using var source=new DndCatalogSource(media);var observations=new List<CatalogHttpObservation>();
        source.Observe=observation=>{observations.Add(observation);File.WriteAllText(Path.Combine(root,"http-live-observations.json"),JsonSerializer.Serialize(observations,new JsonSerializerOptions{WriteIndented=true}));};
        await using var fixture=await Fixture.CreateAsync(root,"http-live",sql,assets:media,actualSource:source);
        var category=Check.Success(await source.GetMembersAsync(new CatalogQuery("equipment-categories","potion"),"pt-BR"),"Live potion category");
        var potion=category.First(row=>row.Resource.Collection=="magic-items"&&row.Resource.Index=="potion-of-healing-common");
        var potionProduct=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),potion.Resource,"pt-BR"),"Live category member import");
        var spells=Check.Success(await source.GetMembersAsync(new CatalogQuery("spells",SpellLevel:1),"pt-BR"),"Live level-one spell list");var spell=spells.First(row=>row.Resource.Index=="alarm");
        var spellProduct=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),spell.Resource,"pt-BR"),"Live spell import");
        Check.Equal("1",spellProduct.CatalogVariants.Single().Attributes.Single(row=>row.Name=="level").Value,"Imported spell level persists");
        var goblinKey=new ExternalResourceKey("dnd5eapi","2014","monsters","goblin");
        var goblin=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),goblinKey,"pt-BR"),"Live goblin import");
        var english=Check.Success(await fixture.Market.ImportAsync(fixture.Context(),goblinKey,"en"),"Live English locale same identity");Check.Equal(goblin.ProductId,english.ProductId,"Live locales preserve product identity");Check.Equal(2,english.CatalogVariants.Count,"Both live locale snapshots persist");
        var pt=english.CatalogVariants.Single(row=>row.RequestedLanguage=="pt-BR");
        Check.True(pt.Attributes.Any(row=>row.Name=="hit_points"&&int.TryParse(row.Value,out var hp)&&hp>0)&&new[]{"strength","dexterity","constitution","intelligence","wisdom","charisma"}.All(name=>pt.Attributes.Any(row=>row.Name==name)),"Imported goblin HP and six abilities");
        Check.True((await fixture.Market.GetSlotsAsync()).All(row=>row.OnHand==0),"All actual imports add zero physical stock");
        spellProduct=Check.Success(await fixture.Market.ApproveAsync(fixture.Context(),spellProduct.ProductId),"Approve imported spell without stock");
        spellProduct=Check.Success(await fixture.Market.SetPriceAsync(fixture.Context(),spellProduct.ProductId,10,spellProduct.Revision),"Assign spell retail price without physical mapping");
        var spring=(await fixture.Market.GetSlotsAsync()).First(row=>row.Kind==DispensingKind.Spring);
        Check.Equal(ResultCode.UnsupportedConfiguration,(await fixture.Market.AllocateAsync(fixture.Context(),spring.SlotId,spellProduct.ProductId,10,spring.Revision)).Code,"Imported spell remains physically unconfigured");
        await fixture.ReopenAsync();var offline=(await fixture.Market.GetProductsAsync()).Single(row=>row.ProductId==goblin.ProductId);Check.Equal(2,offline.CatalogVariants.Count,"Real imported locale data survives offline reopen");
        var art=offline.CatalogVariants.Single(row=>row.RequestedLanguage=="pt-BR").Image;var verified=art.Status==CatalogImageStatus.Verified&&await media.IsVerifiedAsync(art);
        Check.True(verified||art.Status!=CatalogImageStatus.Verified,"Verified image status requires actual cached file proof");
        return new{PotionMember=potion,Spell=spell.Resource,Goblin=goblinKey,ProductIds=new[]{potionProduct.ProductId,spellProduct.ProductId,goblin.ProductId},GoblinHitPoints=pt.Attributes.Single(row=>row.Name=="hit_points").Value,RequestedLanguage=pt.RequestedLanguage,ServedLanguage=pt.ServedLanguage,LocaleSnapshots=2,ImageStatus=art.Status.ToString(),ImageHash=art.Sha256,ImageFileVerified=verified,ImportAddedStock=0,Observations=observations,Classification="Actual anonymous D&D HTTP and media when available; real SQL master and ACE cache; no WPF import-flow claim"};
    }
}
