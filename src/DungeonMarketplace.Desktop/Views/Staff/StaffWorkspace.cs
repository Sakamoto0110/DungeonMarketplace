using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

/// <summary>Session-owned drafts and physical selection, without retained page or control instances.</summary>
internal sealed class StaffWorkspace
{
    internal StaffStockSelection Stock { get; } = new();
    internal StaffCatalogState Catalog { get; } = new();
    internal StaffAllocationState Allocation { get; } = new();
    internal StaffCatalogApiState CatalogApi { get; } = new();
    internal DateTimeOffset KnownStockExpiry;
}

internal static class StaffNavigation
{
    internal static bool CanOpen(string area, Role? role, bool development = false) => area switch
    {
        "Alocação" or "Catálogo" or "Contas e créditos" or "Histórico" => role >= Role.Administrator,
        "API do catálogo" => role == Role.Superuser,
        "Testes do emulador" or "Manutenção de Springs" or "Manutenção de Lockers" => role == Role.Superuser,
        "Qualificação" => role == Role.Superuser && development,
        "Estoque" or "Sincronização" or "Retiradas incertas" or "Supervisão" or "Configurar controladores" => role >= Role.Operator,
        _ => false
    };

    internal static string[] Destinations(Role? role) => new[]
    { "Estoque", "Alocação", "Sincronização", "Retiradas incertas", "Supervisão", "Contas e créditos" }
        .Where(area => CanOpen(area, role)).ToArray();

    internal static async Task OpenAsync(string area)
    {
        var model = Ui.Model;
        await model.WaitForIdleCleanupAsync();
        if (!CanOpen(area, model.Session?.Role, model.Runtime.DevelopmentToolsEnabled))
        { model.Status = "Acesso restrito. Entre com uma conta autorizada para continuar."; return; }
        if (area is "Testes do emulador" or "Manutenção de Springs" or "Manutenção de Lockers" or "Histórico" or "Qualificação" or "Configurar controladores"
            && NavigationService.Current is not StaffSupervisionPage)
            await model.NavigateAsync<StaffSupervisionPage>();
        if (area == "API do catálogo" && NavigationService.Current is not StaffAllocationPage)
            await model.NavigateAsync<StaffAllocationPage>();
        switch (area)
        {
            case "Estoque": await model.NavigateAsync<StaffStockPage>(); break;
            case "Catálogo":
            case "Alocação": await model.NavigateAsync<StaffAllocationPage>(); break;
            case "API do catálogo": await model.NavigateAsync<StaffCatalogApiPage>(); break;
            case "Sincronização": await model.NavigateAsync<StaffSyncPage>(); break;
            case "Retiradas incertas": await model.NavigateAsync<StaffUncertainPage>(); break;
            case "Supervisão": await model.NavigateAsync<StaffSupervisionPage>(); break;
            case "Configurar controladores": await model.NavigateAsync<StaffControllerConfigurationPage>(); break;
            case "Contas e créditos": await model.NavigateAsync<StaffAccountsPage>(); break;
            case "Testes do emulador": await model.NavigateAsync<StaffEmulatorPage>(); break;
            case "Manutenção de Springs": await model.NavigateAsync<StaffSpringMaintenancePage>(); break;
            case "Manutenção de Lockers": await model.NavigateAsync<StaffLockerMaintenancePage>(); break;
            case "Histórico": await model.NavigateAsync<StaffHistoryPage>(); break;
            case "Qualificação": await model.NavigateAsync<StaffQualificationPage>(); break;
        }
    }
}
