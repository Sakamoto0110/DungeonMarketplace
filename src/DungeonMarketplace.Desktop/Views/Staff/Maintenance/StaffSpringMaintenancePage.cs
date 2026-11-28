using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;

namespace DungeonMarketplace.Desktop;

[RequireRole("Superuser")]
[PageReuse(PageReusePolicy.Transient)]
public sealed class StaffSpringMaintenancePage : StaffAreaPage
{
    protected override string Area => "Manutenção de Springs";
}
