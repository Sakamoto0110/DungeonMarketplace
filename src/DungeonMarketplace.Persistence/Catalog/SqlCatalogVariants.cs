using System.Text.Json;
using DungeonMarketplace.Core;
using NekoLib.Data;

namespace DungeonMarketplace.Persistence;

public sealed partial class SqlEventSink
{
    private async Task<ProductSnapshot> EnrichMasterAsync(ProductSnapshot product,DbSession session,CancellationToken token)
    {
        var variants=new List<CatalogVariantSnapshot>();
        foreach(var row in await Gateway.GetDto<CatalogVariantRow>("SELECT * FROM DmpCatalogVariantRow WHERE ProductId=@p1",P(product.ProductId.ToString("D")),session,token))
            variants.Add(CatalogRows.Snapshot(row,await Gateway.GetDto<CatalogAttributeRow>("SELECT * FROM DmpCatalogAttributeRow WHERE VariantId=@p1",P(row.VariantId),session,token)));
        return product with{CatalogVariants=variants.AsReadOnly()};
    }
    private async Task<bool> MasterVariantsMatchAsync(string productId,ProductSnapshot source,DbSession session,CancellationToken token)
    {
        foreach(var variant in source.CatalogVariants)
        {
            var existing=(await Gateway.GetDto<CatalogVariantRow>("SELECT * FROM DmpCatalogVariantRow WHERE ProductId=@p1 AND RequestedLanguage=@p2",P(productId,variant.RequestedLanguage),session,token)).SingleOrDefault();
            if(existing is null)return false;
            var row=CatalogRows.Variant(productId,variant,checked((long)existing.MasterRevision));row.FetchedUtc=existing.FetchedUtc;
            if(JsonSerializer.Serialize(row)!=JsonSerializer.Serialize(existing))return false;
            var attributes=await Gateway.GetDto<CatalogAttributeRow>("SELECT * FROM DmpCatalogAttributeRow WHERE VariantId=@p1 ORDER BY Name",P(existing.VariantId),session,token);
            if(JsonSerializer.Serialize(attributes.OrderBy(attribute=>attribute.Name,StringComparer.Ordinal).ToArray())!=JsonSerializer.Serialize(variant.Attributes.Select(attribute=>CatalogRows.Attribute(existing.VariantId,attribute)).OrderBy(attribute=>attribute.Name,StringComparer.Ordinal).ToArray()))return false;
        }
        return true;
    }
    private async Task SaveMasterVariantsAsync(ProductSnapshot source,DbSession session,CancellationToken token)
    {
        foreach(var variant in source.CatalogVariants)
        {
            var row=CatalogRows.Variant(source.ProductId.ToString("D"),variant,source.Revision);
            var existing=await Gateway.GetDto<CatalogVariantRow>("SELECT * FROM DmpCatalogVariantRow WHERE VariantId=@p1",P(row.VariantId),session,token);
            await SaveMasterRowAsync("DmpCatalogVariantRow",row,existing.Count!=0,session,token);
            await Gateway.Update("DELETE FROM DmpCatalogAttributeRow WHERE VariantId=@p1",P(row.VariantId),session,token);
            foreach(var attribute in variant.Attributes)await SaveMasterRowAsync("DmpCatalogAttributeRow",CatalogRows.Attribute(row.VariantId,attribute),false,session,token);
        }
    }
    private async Task SaveMasterRowAsync<T>(string table,T row,bool exists,DbSession session,CancellationToken token)
    {
        var columns=typeof(T).GetProperties();var fields=exists?columns.Skip(1).ToArray():columns;
        var statement=exists?"UPDATE ["+table+"] SET "+string.Join(',',fields.Select((column,index)=>"["+column.Name+"]=@p"+(index+1)))+" WHERE ["+columns[0].Name+"]=@p"+(fields.Length+1)
            :"INSERT INTO ["+table+"] ("+string.Join(',',fields.Select(column=>"["+column.Name+"]"))+") VALUES ("+string.Join(',',fields.Select((_,index)=>"@p"+(index+1)))+")";
        var values=fields.Select(column=>column.GetValue(row));if(exists)values=values.Append(columns[0].GetValue(row));
        AccessTransaction.RequireAffected(exists?await Gateway.Update(statement,P(values.ToArray()),session,token):await Gateway.Insert(statement,P(values.ToArray()),session,token));
    }
}
