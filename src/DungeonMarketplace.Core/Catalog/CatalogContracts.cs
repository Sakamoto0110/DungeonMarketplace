namespace DungeonMarketplace.Core;

public enum CatalogAttributeKind { Text, Number, Boolean, Structured }
public enum CatalogImageStatus { Verified, NotProvided, Unavailable, Invalid, RejectedOrigin }
public sealed record CatalogAttributeSnapshot(string Name,CatalogAttributeKind Kind,string Value);
public sealed record CatalogImageSnapshot(string SourceUrl,string Sha256,string CacheKey,string MediaType,int Width,int Height,CatalogImageStatus Status);
public sealed record CatalogVariantSnapshot
{
    public string RequestedLanguage {get;}
    public string? ServedLanguage {get;}
    public string Name {get;}
    public string Description {get;}
    public string SourceUrl {get;}
    public string ContentSha256 {get;}
    public string SourceRevision {get;}
    public DateTimeOffset FetchedUtc {get;}
    public CatalogImageSnapshot Image {get;}
    public string AttributionStatus {get;}
    public string AttributionNotice {get;}
    public IReadOnlyList<CatalogAttributeSnapshot> Attributes {get;}
    public CatalogVariantSnapshot(string requestedLanguage,string? servedLanguage,string name,string description,string sourceUrl,string contentSha256,
        string sourceRevision,DateTimeOffset fetchedUtc,CatalogImageSnapshot image,string attributionStatus,string attributionNotice,IEnumerable<CatalogAttributeSnapshot> attributes)
    {
        RequestedLanguage=requestedLanguage;ServedLanguage=servedLanguage;Name=name;Description=description;SourceUrl=sourceUrl;ContentSha256=contentSha256;
        SourceRevision=sourceRevision;FetchedUtc=fetchedUtc;Image=image;AttributionStatus=attributionStatus;AttributionNotice=attributionNotice;
        Attributes=Array.AsReadOnly(attributes.ToArray());
    }
}
public sealed record CatalogQuery(string Collection,string? Index=null,int? SpellLevel=null);
public sealed record CatalogMemberSnapshot(ExternalResourceKey Resource,string Name,string SourceUrl);
public interface ICatalogDiscoverySource
{
    Task<Result<IReadOnlyList<CatalogMemberSnapshot>>> GetMembersAsync(CatalogQuery query,string requestedLanguage,CancellationToken cancellationToken=default);
}
public interface ICatalogAssetVerifier
{
    Task<CatalogImageSnapshot> EnsureLocalAsync(CatalogImageSnapshot image,CancellationToken cancellationToken=default);
}
