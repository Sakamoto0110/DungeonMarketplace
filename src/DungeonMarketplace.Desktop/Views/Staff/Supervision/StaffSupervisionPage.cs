using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;

namespace DungeonMarketplace.Desktop;

[RequireRole("Operator")]
[PageReuse(PageReusePolicy.Transient)]
public sealed class StaffSupervisionPage : StaffAreaPage
{
    protected override string Area => "Supervisão";
}
