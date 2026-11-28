using System.Text.Json;
using DungeonMarketplace.Core;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private const string PopupCustomer = "popup-customer";
    private async Task SystemPopupSetupAsync()
    {
        await Check("popup-setup-normal-real-providers", !Runtime.DevelopmentToolsEnabled && Runtime.Serial is null,
            new { Runtime.DevelopmentToolsEnabled, Scope = "Explicit NEW fixture setup only. Real ACE/dedicatedSQL/public catalog adapter; no emulator or serial." });
        await Login("neko-su");
        var initial = Value(await Model.Work(token => Runtime.Market.BrowseAccountsAsync(Model.Session!.SessionId, new(), token)));
        await Check("popup-setup-new-account-fixture", initial.TotalCount == 3, new { initial.TotalCount });
        await Model.SignOutAsync(); var credential = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        var registered = await Model.AuthenticateAsync(true, "Repeated person", PopupCustomer, "popup-customer@example.com", credential, Guid.NewGuid());
        await Check("popup-setup-public-customer-welcome", registered && (await Wallet()).PostedCredits == 1000, new { Registered = registered, Wallet = registered ? await Wallet() : null });
        await Login("neko-su"); var actor = Model.Session!.SessionId;
        var created = new List<object>();
        for (var index = 0; index < 205; index++)
        {
            var username = "browse-" + index.ToString("D3"); var role = (Role)(index % 4);
            var request = new AccountRegistrationRequest { PersonalName = "Repeated account name", Username = username, Email = username + "@popup.example.com", Password = credential, Role = role, InitialCredits = 0 };
            var account = Value(await Model.Work(token => Runtime.Market.CreateAccountAsync(new(Guid.NewGuid(), actor, "Explicit zero-credit continuous-list fixture setup"), request, token)));
            if (account.Wallet.PostedCredits != 0 || account.Role != role) throw new CheckFailure("Explicit setup account role/zero balance");
            created.Add(new { account.UserId, account.Username, Role = role.ToString(), InitialCredits = 0 });
            if (index % 25 == 24) await Save("setup-account-progress.json", new { Completed = created.Count, Expected = 205, Effects = "Zero initial credits; no ledger entry" });
        }
        var browse = Value(await Model.Work(token => Runtime.Market.BrowseAccountsAsync(actor, new("", 200, 50), token)));
        await Check("popup-setup-real-browse-beyond200", browse.TotalCount == 209 && browse.Offset == 200 && browse.Accounts.Count == 9,
            new { browse.TotalCount, browse.Offset, Accounts = browse.Accounts.Select(account => new { account.UserId, account.Username, account.Role }), Created = created, Scope = "205 actual authorized zero-credit registrations, not an in-memory list or truncated search." });
        var product = Value(await Model.Work(token => Runtime.Market.ImportAsync(Model.Context("Explicit hidden-scroll fixture product"), new("dnd5eapi", "2014", "equipment", "rope-silk-50-feet"), "pt-BR", token)));
        product = Value(await Model.Work(token => Runtime.Market.ApproveAsync(Model.Context("Explicit hidden-scroll fixture approval"), product.ProductId, token)));
        product = Value(await Model.Work(token => Runtime.Market.SetPriceAsync(Model.Context("Explicit hidden-scroll fixture price23"), product.ProductId, 23, product.Revision, token)));
        var stock = new List<SlotSnapshot>();
        for (var address = 0; address < 16; address++)
        {
            var slots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); var existing = slots.SingleOrDefault(slot => slot.Kind == DispensingKind.Spring && slot.Address == address);
            var allocated = Value(await Model.Work(token => existing is null
                ? Runtime.Market.AllocatePhysicalPositionAsync(Model.Context("Explicit synthetic scroll setup allocation"), new(DispensingKind.Spring, address), product.ProductId, 5, token)
                : Runtime.Market.AllocateAsync(Model.Context("Explicit synthetic scroll setup allocation"), existing.SlotId, product.ProductId, 5, existing.Revision, token)));
            stock.Add(Value(await Model.Work(token => Runtime.Market.ReplenishAsync(Model.Context("Explicit synthetic scroll setup three units"), allocated.SlotId, product.ProductId, 3, null, allocated.Revision, token))));
        }
        await Check("popup-setup-scrollable-real-spring16", stock.Count == 16 && stock.All(slot => slot.OnHand == 3 && slot.Capacity == 5),
            new { ProductId = product.ProductId, Price = product.PriceCredits, Slots = stock, Scope = "One-time authorized synthetic fixture:16 allocations and16 explicit replenishments of3units, for genuine list scrolling. No purchase, debit, hardware test or actuation." });
        await Converge();
    }

    private async Task SystemPopupReopenAsync()
    {
        var credential = await DesktopCampaign.Credential(Runtime.DirectoryPath);
        foreach (var expected in new[] { ("popup-created-default", Role.Operator, 1000L), ("popup-created-zero", Role.Common, 0L), ("popup-created-super", Role.Superuser, 37L) })
        {
            await Model.SignOutAsync(); var signed = await Model.AuthenticateAsync(false, "", expected.Item1, "", credential, Guid.NewGuid());
            await Check("popup-new-account-reopen-" + expected.Item1, signed && Model.Session?.Role == expected.Item2 && (await Wallet()).PostedCredits == expected.Item3,
                new { Authenticated = signed, Role = Model.Session?.Role.ToString(), Wallet = signed ? await Wallet() : null });
        }
        await Login("neko-adm"); var page = Value(await Model.Work(token => Runtime.Market.BrowseAccountsAsync(Model.Session!.SessionId, new("", 200, 50), token)));
        await Check("popup-all-account-count-reopens", page.TotalCount == 212 && page.Offset == 200 && page.Accounts.Count == 12, new { page.TotalCount, page.Offset, Accounts = page.Accounts.Select(account => new { account.UserId, account.Username, account.Role }) });
        await Check("popup-reopen-no-hardware", Runtime.Serial is null && app.SerialObservations.Length == 0, new { Traffic = app.SerialObservations.Length });
        await Converge();
    }
}
