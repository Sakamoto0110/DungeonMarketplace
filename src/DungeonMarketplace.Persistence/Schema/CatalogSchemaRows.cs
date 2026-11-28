namespace DungeonMarketplace.Persistence;

public sealed class CatalogVariantRow
{
    public string VariantId {get;set;}="";
    public string ProductId {get;set;}="";
    public string RequestedLanguage {get;set;}="";
    public string ServedLanguage {get;set;}="";
    public string Name {get;set;}="";
    public string Description {get;set;}="";
    public string SourceUrl {get;set;}="";
    public string ContentHash {get;set;}="";
    public string SourceRevision {get;set;}="";
    public string FetchedUtc {get;set;}="";
    public string ImageUrl {get;set;}="";
    public string ImageHash {get;set;}="";
    public string ImageCacheKey {get;set;}="";
    public string ImageMediaType {get;set;}="";
    public int ImageWidth {get;set;}
    public int ImageHeight {get;set;}
    public int ImageStatus {get;set;}
    public string AttributionStatus {get;set;}="";
    public string AttributionNotice {get;set;}="";
    public decimal MasterRevision {get;set;}
}
public sealed class CatalogAttributeRow
{
    public string AttributeId {get;set;}="";
    public string VariantId {get;set;}="";
    public string Name {get;set;}="";
    public int Kind {get;set;}
    public string Value {get;set;}="";
}
