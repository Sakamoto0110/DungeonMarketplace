using NekoLib.Navigation.Metadata;
using NekoLib.Navigation.Metadata.Attributes;

namespace DungeonMarketplace.Desktop;

[RequireRole("Superuser")]
[PageReuse(PageReusePolicy.Transient)]
public sealed class StaffEmulatorPage : StaffAreaPage
{
    protected override string Area => "Testes do emulador";
}
