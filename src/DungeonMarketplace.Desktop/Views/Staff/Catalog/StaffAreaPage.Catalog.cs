using System.Windows.Controls;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

public abstract partial class StaffAreaPage
{
    private void RenderCatalog(IReadOnlyList<ProductSnapshot> products)
    {
        var view = ++_catalogView; _installedCatalogView = view;
        _catalogPanel = new StaffCatalogPanel(_catalogState, products, () => Current && view == _catalogView, ImportCatalogResourceAsync, async (product, originCurrent) =>
        {
            // Validate and capture the explicit navigation intent before leaving the source page.
            // Never publish through an orphaned panel after navigation or session replacement.
            if (!Current || view != _catalogView || !originCurrent()) return;
            _stockSelection.PendingCatalogProductId = product;
            await SelectSectionAsync("Estoque");
        });
        AddSection("Catálogo", _catalogPanel);
    }
}
