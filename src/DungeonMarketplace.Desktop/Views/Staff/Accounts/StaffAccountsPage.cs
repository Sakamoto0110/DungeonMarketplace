using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;

namespace DungeonMarketplace.Desktop;

[RequireRole("Administrator")]
[PageReuse(PageReusePolicy.Transient)]
public sealed class StaffAccountsPage : StaffAreaPage
{
    protected override string Area => "Contas e créditos";
}
