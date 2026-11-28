using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;

namespace DungeonMarketplace.Desktop;

[RequireRole("Operator")]
[PageReuse(PageReusePolicy.Transient)]
public sealed class StaffUncertainPage : StaffAreaPage
{
    protected override string Area => "Retiradas incertas";
}
