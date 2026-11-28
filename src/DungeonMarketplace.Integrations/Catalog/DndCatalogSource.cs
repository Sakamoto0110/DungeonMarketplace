using System.Globalization;
using System.Net;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using DungeonMarketplace.Core;
using NekoLib.Http;
using NekoLib.Http.Serialization;

namespace DungeonMarketplace.Integrations;

public sealed record CatalogHttpObservation(DateTimeOffset Utc,string Endpoint,int? Status,string RequestedLanguage,string? ServedLanguage,int BodyUtf8Bytes,string? BodySha256,string Outcome,int Attempt);
internal sealed record DndRequest(string[] Segments,string Language,int? Level=null);
internal sealed class DndDocument
{
    [JsonPropertyName("index")] public string? Index{get;set;}
    [JsonPropertyName("name")] public string? Name{get;set;}
    [JsonPropertyName("url")] public string? Url{get;set;}
    [JsonExtensionData] public Dictionary<string,JsonElement> Fields{get;set;}=[];
}
internal sealed class CatalogJsonSerializer:IHttpBodySerializer
{
    public string MediaType=>"application/json";
    public string Serialize(object value,Type declaredType)=>JsonSerializer.Serialize(value,declaredType);
    public object Deserialize(string content,Type declaredType)=>JsonSerializer.Deserialize(content,declaredType,new JsonSerializerOptions{MaxDepth=32})??throw new JsonException();
}
public sealed class DndCatalogSource:ICatalogSource,ICatalogDiscoverySource,IDisposable
{
    private static readonly Uri Base=new("https://www.dnd5eapi.co/api/2014/");
    private static readonly HttpEndpoint<DndRequest,DndDocument> Endpoint=HttpEndpoint.Get<DndRequest,DndDocument>("dnd2014.document",request=>
    {var uri=RelativeUriBuilder.Create(request.Segments).AddQuery("lang",request.Language);if(request.Level is not null)uri.AddQuery("level",request.Level.Value);return uri.Build();});
    private readonly HttpClient _client;
    private readonly HttpApiClient _api;
    private readonly CatalogMediaCache _media;
    private readonly TimeSpan _requestBudget;
    private readonly TimeProvider _time;
    private readonly SemaphoreSlim _sendGate=new(1,1);
    private long _retryNotBeforeUtcTicks;
    public DateTimeOffset? RetryNotBeforeUtc=>Interlocked.Read(ref _retryNotBeforeUtcTicks) is var ticks&&ticks>0?new DateTimeOffset(ticks,TimeSpan.Zero):null;
    public Action<CatalogHttpObservation>? Observe{get;set;}
    public DndCatalogSource(CatalogMediaCache media,HttpMessageHandler? handler=null,TimeSpan? requestBudget=null,TimeProvider? timeProvider=null)
    {
        _media=media;_requestBudget=requestBudget??TimeSpan.FromSeconds(8);_time=timeProvider??TimeProvider.System;
        if(_requestBudget<=TimeSpan.Zero||_requestBudget>TimeSpan.FromSeconds(30))throw new ArgumentOutOfRangeException(nameof(requestBudget));
        _client=new HttpClient(handler??new SocketsHttpHandler{AllowAutoRedirect=false},true){BaseAddress=Base,Timeout=Timeout.InfiniteTimeSpan};
        _client.DefaultRequestHeaders.Accept.ParseAdd("application/json");
        _client.DefaultRequestHeaders.AcceptLanguage.ParseAdd("pt-BR");
        _api=new HttpApiClient(_client,HttpApiCatalog.Create(builder=>builder.Register(Endpoint)),new HttpApiClientOptions{BodySerializer=new CatalogJsonSerializer(),MaxResponseContentBytes=1024*1024});
    }
    public async Task<Result<ProductSnapshot>> FetchAsync(ExternalResourceKey resource,string requestedLanguage,CancellationToken token=default)
    {
        if(resource.Provider!="dnd5eapi"||resource.Ruleset!="2014"||!DetailCollection(resource.Collection)||!Segment(resource.Index)||!Language(requestedLanguage))return new(ResultCode.Validation,null);
        var request=new DndRequest([resource.Collection,resource.Index],requestedLanguage);var response=await SendAsync(request,token);if(response is null)return new(ResultCode.RemoteUnavailable,null,"CatalogRequestFailed");
        try
        {
            var value=response.RequireValue();if(value.Index!=resource.Index||value.Name is not{Length:>0 and <=150}||value.Url is null||ParseLink(value.Url)!=resource)throw new JsonException();
            var description=value.Fields.TryGetValue("desc",out var desc)?desc.ValueKind==JsonValueKind.Array?string.Join('\n',desc.EnumerateArray().Select(item=>item.GetString())):desc.GetString()??"":"";
            if(description.Length>100000)throw new JsonException();
            var attributes=new List<CatalogAttributeSnapshot>();
            foreach(var field in value.Fields.OrderBy(pair=>pair.Key,StringComparer.Ordinal))
            {
                if(field.Key is "desc" or "image"||field.Value.ValueKind==JsonValueKind.Null)continue;
                var kind=field.Value.ValueKind switch{JsonValueKind.String=>CatalogAttributeKind.Text,JsonValueKind.Number=>CatalogAttributeKind.Number,JsonValueKind.True or JsonValueKind.False=>CatalogAttributeKind.Boolean,_=>CatalogAttributeKind.Structured};
                var text=kind==CatalogAttributeKind.Text?field.Value.GetString()??"":field.Value.GetRawText();
                if(field.Key.Length>100||text.Length>32768||attributes.Count>=64)throw new JsonException();attributes.Add(new(field.Key,kind,text));
            }
            var sourceImage=value.Fields.TryGetValue("image",out var image)&&image.ValueKind==JsonValueKind.String?image.GetString()??"":"";
            var artwork=await _media.FetchAsync(sourceImage,token);var hash=Hash(response.Body);var served=Header(response,"Content-Language");var revision=Header(response,"ETag")??hash;if(revision.Length>128)revision=hash;
            var sourceUrl=new Uri(Base,RelativeUriBuilder.Create(resource.Collection,resource.Index).AddQuery("lang",requestedLanguage).Build().Value).AbsoluteUri;
            var variant=new CatalogVariantSnapshot(requestedLanguage,served,value.Name,description,sourceUrl,hash,revision,DateTimeOffset.UtcNow,artwork,"SourceAttributionRecorded_LicenseUnverified","D&D 5e SRD 2014 via dnd5eapi.co; artwork licensing not independently established.",attributes);
            return new(ResultCode.Succeeded,new ProductSnapshot(Guid.NewGuid(),resource,value.Name,description,requestedLanguage,served,false,0,1){CatalogVariants=[variant]});
        }
        catch(Exception exception)when(exception is JsonException or InvalidOperationException or ArgumentException){return new(ResultCode.RemoteUnavailable,null,"InvalidCatalogDocument");}
    }
    public async Task<Result<IReadOnlyList<CatalogMemberSnapshot>>> GetMembersAsync(CatalogQuery query,string requestedLanguage,CancellationToken token=default)
    {
        if(!Language(requestedLanguage)||!(DetailCollection(query.Collection)||query.Collection=="equipment-categories")||query.Index is not null&&!Segment(query.Index)||query.SpellLevel is <0 or >9||query.SpellLevel is not null&&query.Collection!="spells")return new(ResultCode.Validation,null);
        var segments=query.Index is null?new[]{query.Collection}:new[]{query.Collection,query.Index};var response=await SendAsync(new(segments,requestedLanguage,query.SpellLevel),token);if(response is null)return new(ResultCode.RemoteUnavailable,null);
        try
        {
            var document=response.RequireValue();var rows=document.Fields.TryGetValue("results",out var results)?results:document.Fields.TryGetValue("equipment",out var equipment)?equipment:throw new JsonException();
            if(rows.ValueKind!=JsonValueKind.Array||rows.GetArrayLength()>4096)throw new JsonException();
            var members=new Dictionary<ExternalResourceKey,CatalogMemberSnapshot>();
            foreach(var item in rows.EnumerateArray())
            {
                var key=ParseLink(item.GetProperty("url").GetString()??"");if(item.GetProperty("index").GetString()!=key.Index)throw new JsonException();
                var name=item.GetProperty("name").GetString()??"";if(name.Length is <1 or >150)throw new JsonException();members[key]=new(key,name,new Uri(Base,"/api/2014/"+key.Collection+"/"+key.Index).AbsoluteUri);
            }
            return new(ResultCode.Succeeded,Array.AsReadOnly(members.Values.ToArray()));
        }
        catch(Exception exception)when(exception is JsonException or InvalidOperationException or ArgumentException or KeyNotFoundException){return new(ResultCode.RemoteUnavailable,null,"InvalidCatalogMembers");}
    }
    private async Task<HttpApiResponse<DndDocument>?> SendAsync(DndRequest request,CancellationToken token)
    {
        var elapsed=System.Diagnostics.Stopwatch.StartNew();using var admission=CancellationTokenSource.CreateLinkedTokenSource(token);admission.CancelAfter(_requestBudget);var acquired=false;
        try
        {
        try{await _sendGate.WaitAsync(admission.Token);acquired=true;}catch(OperationCanceledException)when(!token.IsCancellationRequested){Report(new(_time.GetUtcNow(),string.Join('/',request.Segments),null,request.Language,null,0,null,"QueueDeadline",0));return null;}
        if(_time.GetUtcNow().UtcTicks<Interlocked.Read(ref _retryNotBeforeUtcTicks))
        {Report(new(_time.GetUtcNow(),string.Join('/',request.Segments),429,request.Language,null,0,null,"ProviderNotBefore",0));return null;}
        for(var attempt=1;attempt<=3;attempt++)
        {
            var remaining=_requestBudget-elapsed.Elapsed;if(remaining<=TimeSpan.Zero)return null;
            using var deadline=CancellationTokenSource.CreateLinkedTokenSource(token);deadline.CancelAfter(remaining);
            try
            {
                var response=await _api.SendAsync(Endpoint,request,deadline.Token);var served=Header(response,"Content-Language");
                Report(new(_time.GetUtcNow(),string.Join('/',request.Segments),(int)response.StatusCode,request.Language,served,Encoding.UTF8.GetByteCount(response.Body),Hash(response.Body),response.IsSuccessStatusCode?"Received":"HttpFailure",attempt));
                if(response.IsSuccessStatusCode)return response;
                if(response.StatusCode==(HttpStatusCode)429||(int)response.StatusCode>=500)
                {
                    var retry=Header(response,"Retry-After");var delay=TimeSpan.FromMilliseconds(100*attempt);
                    var boundary=RetryBoundary(retry,_time.GetUtcNow());
                    if(boundary is not null){Interlocked.Exchange(ref _retryNotBeforeUtcTicks,boundary.Value.UtcTicks);delay=boundary.Value<=_time.GetUtcNow()?TimeSpan.Zero:boundary.Value-_time.GetUtcNow();}
                    if(attempt>=3)return null;
                    if(delay>TimeSpan.FromSeconds(2)||delay>=_requestBudget-elapsed.Elapsed)
                    {Report(new(_time.GetUtcNow(),string.Join('/',request.Segments),(int)response.StatusCode,request.Language,served,0,null,"RetryAfterDeferred",attempt));return null;}
                    await Task.Delay(delay,token);continue;
                }
                return null;
            }
            catch(OperationCanceledException)when(!token.IsCancellationRequested){Report(new(_time.GetUtcNow(),string.Join('/',request.Segments),null,request.Language,null,0,null,"Deadline",attempt));return null;}
            catch(Exception exception)when(exception is HttpRequestException or HttpResponseContentTooLargeException or HttpResponseDeserializationException)
            {Report(new(_time.GetUtcNow(),string.Join('/',request.Segments),null,request.Language,null,0,null,exception.GetType().Name,attempt));return null;}
        }
        return null;
        }
        finally{if(acquired)_sendGate.Release();}
    }
    private static DateTimeOffset? RetryBoundary(string? value,DateTimeOffset now)
    {
        if(string.IsNullOrEmpty(value))return null;
        if(value.All(character=>character is >= '0' and <= '9'))
        {
            if(!ulong.TryParse(value,out var seconds)||seconds>(ulong)((DateTimeOffset.MaxValue.UtcTicks-now.UtcTicks)/TimeSpan.TicksPerSecond))return DateTimeOffset.MaxValue;
            return now.AddTicks(checked((long)seconds*TimeSpan.TicksPerSecond));
        }
        return DateTimeOffset.TryParseExact(value,"r",CultureInfo.InvariantCulture,System.Globalization.DateTimeStyles.AssumeUniversal,out var date)?date.ToUniversalTime():null;
    }
    private void Report(CatalogHttpObservation observation){try{Observe?.Invoke(observation);}catch{/* Passive evidence cannot replace the HTTP outcome. */}}
    private static string? Header(HttpApiResponse<DndDocument> response,string key)=>response.Headers.TryGetValue(key,out var values)?values.FirstOrDefault():null;
    private static bool DetailCollection(string value)=>value is "equipment" or "magic-items" or "monsters" or "spells";
    private static bool Segment(string value)=>value.Length is >0 and <=100&&value.All(character=>char.IsAsciiLetterOrDigit(character)||character=='-');
    private static bool Language(string value)=>value.Length is >0 and <=20&&value.All(character=>char.IsAsciiLetterOrDigit(character)||character=='-');
    public static ExternalResourceKey ParseLink(string value)
    {
        if(!Uri.TryCreate(Base,value,out var uri)||!CatalogMediaCache.Allowed(uri)||uri.Query.Length!=0)throw new ArgumentException("Foreign or malformed catalog link.");
        var parts=uri.AbsolutePath.Split('/',StringSplitOptions.RemoveEmptyEntries);
        if(parts.Length!=4||parts[0]!="api"||parts[1]!="2014"||!DetailCollection(parts[2])||!Segment(parts[3])||parts[3]!=Uri.UnescapeDataString(parts[3]))throw new ArgumentException("Catalog collection link rejected.");
        return new("dnd5eapi","2014",parts[2],parts[3]);
    }
    private static string Hash(string value)=>Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value))).ToLowerInvariant();
    public void Dispose(){_client.Dispose();_sendGate.Dispose();}
}
