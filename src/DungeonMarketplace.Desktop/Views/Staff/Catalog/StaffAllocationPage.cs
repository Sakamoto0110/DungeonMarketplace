using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;

namespace DungeonMarketplace.Desktop;

[RequireRole("Administrator")]
[PageMetadata(Name = "Allocation")]
[PageReuse(PageReusePolicy.Transient)]
public sealed class StaffAllocationPage : StaffAreaPage
{
    protected override string Area => "Alocação";
}
