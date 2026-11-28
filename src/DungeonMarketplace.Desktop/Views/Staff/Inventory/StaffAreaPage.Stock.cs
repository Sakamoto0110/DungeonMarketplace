using System.Windows.Controls;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

public abstract partial class StaffAreaPage
{
    private void RenderStock(IReadOnlyList<SlotSnapshot> slots, IReadOnlyList<ProductSnapshot> products)
    {
        AddSection("Estoque", ActionButton("Atualizar estoque", () => _stockRefresh = RefreshStockAsync()));
        _stockPanel = new StaffStockPanel(_stockSelection, slots, products, () => Current, () => _stockRefresh = RefreshStockAsync());
        if (_stockSelection.PendingCatalogProductId is { } offered) _stockPanel.OfferCatalogProduct(offered);
        AddSection("Estoque", _stockPanel);
    }
}
