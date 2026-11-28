using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;

namespace DungeonMarketplace.Persistence;

internal static class CatalogRows
{
    internal static string StableId(string key)=>new Guid(SHA256.HashData(Encoding.UTF8.GetBytes(key)).AsSpan(0,16)).ToString("D");
    internal static void Validate(ProductSnapshot product)
    {
        if(product.CatalogVariants.Count>16)throw new BusinessFailure(ResultCode.Validation);
        var languages=new HashSet<string>(StringComparer.Ordinal);
        foreach(var variant in product.CatalogVariants)
        {
            if(variant.RequestedLanguage.Length is <1 or >20 || !languages.Add(variant.RequestedLanguage)||variant.ServedLanguage?.Length>20
                ||variant.Name.Length is <1 or >150||variant.Description.Length>100000||variant.SourceRevision.Length is <1 or >128
                ||!Uri.TryCreate(variant.SourceUrl,UriKind.Absolute,out var uri)||uri.Scheme!="https"||uri.Host!="www.dnd5eapi.co"||!uri.IsDefaultPort
                ||uri.UserInfo.Length!=0||!uri.AbsolutePath.StartsWith("/api/2014/",StringComparison.Ordinal)||!IsHash(variant.ContentSha256)
                ||variant.Attributes.Count>64||variant.AttributionStatus.Length>100||variant.AttributionNotice.Length>32768||!Enum.IsDefined(variant.Image.Status))throw new BusinessFailure(ResultCode.Validation);
            if(uri.AbsolutePath!="/api/2014/"+product.Source.Collection+"/"+product.Source.Index||uri.Fragment.Length!=0||uri.Query.Length!=0&&uri.Query!="?lang="+Uri.EscapeDataString(variant.RequestedLanguage))throw new BusinessFailure(ResultCode.Validation);
            var names=new HashSet<string>(StringComparer.Ordinal);
            foreach(var attribute in variant.Attributes)
            {
                if(attribute.Name.Length is <1 or >100||!names.Add(attribute.Name)||attribute.Value.Length>32768||!Enum.IsDefined(attribute.Kind))throw new BusinessFailure(ResultCode.Validation);
                if(attribute.Kind==CatalogAttributeKind.Number&&!decimal.TryParse(attribute.Value,NumberStyles.Float,CultureInfo.InvariantCulture,out _)
                    ||attribute.Kind==CatalogAttributeKind.Boolean&&attribute.Value is not ("true" or "false"))throw new BusinessFailure(ResultCode.Validation);
                if(attribute.Kind==CatalogAttributeKind.Structured){try{using var parsed=JsonDocument.Parse(attribute.Value);}catch(JsonException){throw new BusinessFailure(ResultCode.Validation);}}
            }
            var image=variant.Image;
            if(image.Status==CatalogImageStatus.Verified && (image.MediaType is not ("image/png" or "image/jpeg") || !IsHash(image.Sha256)||image.CacheKey!=image.Sha256+(image.MediaType=="image/png"?".png":".jpg")
                ||image.Width is <1 or >4096||image.Height is <1 or >4096||(long)image.Width*image.Height>16000000))throw new BusinessFailure(ResultCode.Validation);
        }
    }
    internal static bool IsHash(string value)=>value.Length==64&&value.All(character=>character is >= '0' and <= '9' or >= 'a' and <= 'f');
    internal static CatalogVariantRow Variant(string productId,CatalogVariantSnapshot source,long revision)=>new()
    {
        VariantId=StableId(productId+"|"+source.RequestedLanguage),ProductId=productId,RequestedLanguage=source.RequestedLanguage,ServedLanguage=source.ServedLanguage??"",
        Name=source.Name,Description=source.Description,SourceUrl=source.SourceUrl,ContentHash=source.ContentSha256,SourceRevision=source.SourceRevision,FetchedUtc=Time.Format(source.FetchedUtc),
        ImageUrl=source.Image.SourceUrl,ImageHash=source.Image.Sha256,ImageCacheKey=source.Image.CacheKey,ImageMediaType=source.Image.MediaType,ImageWidth=source.Image.Width,ImageHeight=source.Image.Height,ImageStatus=(int)source.Image.Status,
        AttributionStatus=source.AttributionStatus,AttributionNotice=source.AttributionNotice,MasterRevision=revision
    };
    internal static CatalogAttributeRow Attribute(string variant,CatalogAttributeSnapshot attribute)=>new(){AttributeId=StableId(variant+"|"+attribute.Name),VariantId=variant,Name=attribute.Name,Kind=(int)attribute.Kind,Value=attribute.Value};
    internal static CatalogVariantSnapshot Snapshot(CatalogVariantRow row,IEnumerable<CatalogAttributeRow> attributes)=>new(row.RequestedLanguage,row.ServedLanguage.Length==0?null:row.ServedLanguage,
        row.Name,row.Description,row.SourceUrl,row.ContentHash,row.SourceRevision,Time.Parse(row.FetchedUtc),new CatalogImageSnapshot(row.ImageUrl,row.ImageHash,row.ImageCacheKey,row.ImageMediaType,row.ImageWidth,row.ImageHeight,(CatalogImageStatus)row.ImageStatus),
        row.AttributionStatus,row.AttributionNotice,attributes.OrderBy(item=>item.Name,StringComparer.Ordinal).Select(item=>new CatalogAttributeSnapshot(item.Name,(CatalogAttributeKind)item.Kind,item.Value)));
    internal static async Task SaveAsync(AccessTransaction tx,ProductSnapshot source)
    {
        Validate(source);
        foreach(var variant in source.CatalogVariants)
        {
            var row=Variant(source.ProductId.ToString("D"),variant,source.Revision);
            if(await tx.ByIdAsync<CatalogVariantRow>("VariantId",row.VariantId) is null)await tx.InsertAsync(row);else await tx.UpdateAsync(row,"VariantId");
            await tx.ExecuteAsync("DELETE FROM [CatalogAttributeRow] WHERE [VariantId]=@p1",row.VariantId);
            foreach(var attribute in variant.Attributes)await tx.InsertAsync(Attribute(row.VariantId,attribute));
        }
    }
    internal static async Task<ProductSnapshot> EnrichAsync(AccessTransaction tx,ProductSnapshot product)
    {
        var variants=await tx.QueryAsync<CatalogVariantRow>("SELECT * FROM [CatalogVariantRow] WHERE [ProductId]=@p1",product.ProductId.ToString("D"));
        var snapshots=new List<CatalogVariantSnapshot>();foreach(var row in variants)snapshots.Add(Snapshot(row,await tx.QueryAsync<CatalogAttributeRow>("SELECT * FROM [CatalogAttributeRow] WHERE [VariantId]=@p1",row.VariantId)));
        return product with{CatalogVariants=snapshots.AsReadOnly()};
    }
}
