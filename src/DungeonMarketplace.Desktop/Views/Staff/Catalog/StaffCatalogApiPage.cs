using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;

namespace DungeonMarketplace.Desktop;

[RequireRole("Superuser")]
[PageMetadata(Name = "CatalogApi")]
[PageReuse(PageReusePolicy.Transient)]
public sealed class StaffCatalogApiPage : StaffAreaPage
{
    protected override string Area => "API do catálogo";
}
