namespace DungeonMarketplace.Desktop;

public abstract partial class StaffAreaPage
{
    private StaffAccountsPanel? _accountsPanel;
    private async Task RenderAccountsAsync()
    {
        _accountsPanel?.Dispose();
        _accountsPanel = new StaffAccountsPanel(() => Current, AdjustCreditsAsync, RefundCreditAsync);
        AddSection("Contas e créditos", _accountsPanel);
        await _accountsPanel.LoadAsync();
    }
}
