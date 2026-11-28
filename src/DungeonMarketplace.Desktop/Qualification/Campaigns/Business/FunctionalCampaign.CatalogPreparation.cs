using System.Collections.Concurrent;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Integrations;
using Microsoft.Data.SqlClient;
using NekoLib.Navigation;

namespace DungeonMarketplace.Desktop;

internal sealed partial class FunctionalCampaign
{
    private async Task CatalogPreparationAsync(bool reopen, bool captureOnly = false)
    {
        await Check("catalog-normal-no-hardware", !Runtime.DevelopmentToolsEnabled && Runtime.Serial is null, new { Runtime.DevelopmentToolsEnabled, Hardware = "Unavailable board; no serial/emulator opened. All catalog/stock paths use real ACE/dedicatedSQL/publicHTTP." });
        await Login("neko-adm"); await Model.NavigateAsync<StaffStockPage>(); var staff = (StaffStockPage)NavigationService.Current!;
        await staff.SelectSectionAsync("Catálogo"); var panel = staff.CatalogEditor!;
        var http = new ConcurrentQueue<CatalogHttpObservation>(); var oldObserver = Runtime.Source.Observe; Runtime.Source.Observe = row => { http.Enqueue(row); oldObserver?.Invoke(row); };
        try
        {
            if (reopen)
            {
                var products = await Products(); var rope = products.Single(product => product.Source.Index == "rope-hempen-50-feet"); var rat = products.Single(product => product.Source.Index == "giant-rat"); var retainedSentinel = products.Single(product => product.Source.Index == "oil-of-etherealness"); var slots = await Slots();
                await Check("catalog-same-store-reopen", products.Count == 3 && rope is { Approved: true, PriceCredits: 37 } && rat is { Approved: true, PriceCredits: 23 } && retainedSentinel is { Approved: true, PriceCredits: 19 } && slots.Single(slot => slot.Label == "S4") is { OnHand: 3, Capacity: 5 } spring && spring.ProductId == rope.ProductId && slots.Single(slot => slot.Label == "A4") is { OnHand: 1 } locker && locker.ProductId == rat.ProductId, new { Products = products.Select(Identity), Slots = slots, Scope = "Same new fixture; no import/allocation/replenish replay on restart" });
                if (captureOnly)
                {
                    panel.ChooseProduct(Guid.Empty); panel.PriceDraft = ""; await panel.ApproveSelectedAsync();
                    await Check("missing-local-product-feedback", panel.Notice.Contains("Selecione o Produto cadastrado"), panel.Evidence());
                    await panel.SavePriceAsync(); await Check("missing-product-and-price-feedback", panel.Notice.Contains("Produto cadastrado") && panel.Notice.Contains("preço em créditos inteiros"), panel.Evidence());
                    var syntheticSpell = new ProductSnapshot(Guid.NewGuid(), new("dnd5eapi", "2014", "spells", "synthetic-view-only"), "Synthetic catalog-only spell", "", "pt-BR", null, true, 11, 1);
                    panel.ApplyProducts(products.Append(syntheticSpell).ToArray(), syntheticSpell.ProductId); await panel.UseStockAsync();
                    await Check("spell-remains-catalog-only-view", JsonSerializer.Serialize(panel.Evidence()).Contains("Feiti") && !JsonSerializer.Serialize(panel.Evidence()).Contains("\"ReadyForStock\":true"), new { Ui = panel.Evidence(), Scope = "Explicit synthetic VIEW ONLY product; never imported/persisted, no physical representation invented" });
                    panel.ApplyProducts(products, rope.ProductId); panel.ChooseRoute(3, "pt-BR"); await panel.DiscoverAsync(); panel.ChooseMember("rope-hempen-50-feet");
                    await OperatorCaptureGate("catalog-ready-final", panel.Evidence());
                    await staff.SelectSectionAsync("Estoque"); var stock = staff.StockEditor!; stock.Select(DispensingKind.Spring, 3); stock.SetDraft("quantity", "2"); stock.ScrollDetailsForQualification(); await Task.Delay(250);
                    await OperatorCaptureGate("catalog-stock-final", new { Ui = stock.Evidence(), Scroll = "Programmatic ScrollToEnd, no native wheel/touch claim" });
                    stock.Select(DispensingKind.Locker, 3); stock.ScrollDetailsForQualification(); await Task.Delay(250);
                    await OperatorCaptureGate("catalog-Locker-final", stock.Evidence());
                    await Check("catalog-final-views-no-domain-effects", JsonSerializer.Serialize(products) == JsonSerializer.Serialize(await Products()) && JsonSerializer.Serialize(slots) == JsonSerializer.Serialize(await Slots()) && Runtime.Serial is null && app.SerialObservations.Length == 0, new { Products = (await Products()).Select(Identity), Slots = await Slots(), Scope = "Read-only same-build views; public discovery plus explicitly synthetic UI-only spell negative; no import/approval/price/allocation/replenish/hardware action" });
                }
                await Converge(); await Save("reopened-catalog-sql-identities.json", await SqlCatalogIdentities()); return;
            }
            var baseline = await Products(); var slotsBefore = await Slots(); var walletBefore = await Wallet();
            await Check("new-catalog-fixture-baseline", baseline.Count == 0 && slotsBefore.All(slot => slot.OnHand == 0 && slot.ProductId is null), new { Products = baseline.Select(Identity), Slots = slotsBefore });
            panel.ChooseRoute(0, "pt-BR"); await panel.DiscoverAsync(); panel.ChooseMember("oil-of-etherealness"); await panel.ImportSelectedAsync();
            var sentinel = panel.SelectedProduct!; await panel.ApproveSelectedAsync(); panel.PriceDraft = "19"; await panel.SavePriceAsync(); sentinel = panel.SelectedProduct!;
            await Check("first-cached-sentinel-prepared", sentinel is { Approved: true, PriceCredits: 19 }, new { Product = Identity(sentinel), Ui = panel.Evidence() });
            panel.PriceDraft = "21"; // Unsent sentinel draft must never become the new item's price.
            staff.StockEditor!.Select(DispensingKind.Spring, 3);
            panel.ChooseRoute(3, "pt-BR"); await panel.DiscoverAsync(); panel.ChooseMember(null); await panel.ImportSelectedAsync();
            await Check("missing-api-selection-visible-zero-import", panel.Notice.Contains("Selecione um Item da API") && (await Products()).Count == 1, panel.Evidence());
            panel.ChooseMember("rope-hempen-50-feet"); await panel.ImportSelectedAsync(); var ropeProduct = panel.SelectedProduct!; var ropeId = ropeProduct.ProductId;
            await Check("new-live-resource-retained-after-import", ropeProduct.Source == new ExternalResourceKey("dnd5eapi", "2014", "equipment", "rope-hempen-50-feet") && ropeId != sentinel.ProductId && !ropeProduct.Approved && ropeProduct.PriceCredits == 0 && panel.PriceDraft == "" && JsonSerializer.Serialize(panel.Evidence()).Contains("rope-hempen-50-feet") && (await Slots()).All(slot => slot.ProductId is null && slot.OnHand == 0), new { Product = Identity(ropeProduct), Ui = panel.Evidence(), Http = http.ToArray() });
            await OperatorCaptureGate("catalog-imported-selected", panel.Evidence());
            foreach (var invalid in new[] { "", "0", "-1", "1.5", "text" }) { panel.PriceDraft = invalid; await panel.SavePriceAsync(); await Check("invalid-price-" + (invalid.Length == 0 ? "empty" : invalid), (await Products()).Single(product => product.ProductId == ropeId).PriceCredits == 0 && panel.Notice.Contains("preço"), new { Draft = invalid, Ui = panel.Evidence() }); }
            panel.PriceDraft = "37"; await panel.ApproveSelectedAsync(); var approvedRevision = panel.SelectedProduct!.Revision;
            await panel.SavePriceAsync();
            await Check("same-new-id-approval-and-price", panel.SelectedProduct is { Approved: true, PriceCredits: 37 } priced && priced.ProductId == ropeId && priced.Revision > approvedRevision && panel.PriceDraft == "37", new { Product = Identity(panel.SelectedProduct!), ApprovedRevision = approvedRevision, Ui = panel.Evidence() });
            panel.ChooseProduct(sentinel.ProductId); await Check("price-draft-belongs-to-product", panel.PriceDraft == "21" && panel.SelectedProduct!.PriceCredits == 19, panel.Evidence()); panel.ChooseProduct(ropeId);
            await panel.ImportSelectedAsync(); await panel.DownloadAsync();
            await Check("reimport-single-resource-preserves-target-and-sentinel", (await Products()).Count == 2 && panel.SelectedProduct!.ProductId == ropeId && panel.SelectedProduct is { Approved: true, PriceCredits: 37 } && panel.PriceDraft == "37" && (await Products()).Single(product => product.ProductId == sentinel.ProductId) is { Approved: true, PriceCredits: 19 }, new { Products = (await Products()).Select(Identity), Ui = panel.Evidence(), RemoteCatalog = await SqlCatalogIdentities() });
            var staleQuery = panel.DiscoverAsync(); panel.ChooseRoute(2, "en"); await staleQuery;
            await Check("late-query-cannot-replace-new-route", panel.Members.Count == 0 && panel.SelectedProduct!.ProductId == ropeId && JsonSerializer.Serialize(panel.Evidence()).Contains("\"Route\":2"), panel.Evidence());
            panel.ChooseRoute(3, "pt-BR"); var obsoletePanel = panel; var obsoleteQuery = panel.DiscoverAsync(); await staff.RefreshForQualificationAsync(); await obsoleteQuery; panel = staff.CatalogEditor!;
            await Check("old-panel-completion-does-not-reset-target", !ReferenceEquals(panel, obsoletePanel) && panel.SelectedProduct!.ProductId == ropeId && panel.PriceDraft == "37", panel.Evidence());
            var firstRead = staff.RefreshForQualificationAsync(); var secondRead = staff.RefreshForQualificationAsync(); await Task.WhenAll(firstRead, secondRead); panel = staff.CatalogEditor!;
            await Check("concurrent-parent-reads-keep-current-target", panel.SelectedProduct?.ProductId == ropeId && panel.PriceDraft == "37", new { Lifetime = staff.CatalogLifetimeEvidence(), Ui = panel.Evidence() });
            var retiredPanel = panel; await panel.UseStockAsync();
            var currentStock = staff.StockEditor!; var offered = JsonSerializer.Serialize(currentStock.Evidence());
            retiredPanel.ChooseProduct(sentinel.ProductId); await retiredPanel.UseStockAsync();
            await Check("retired-catalog-shortcut-cannot-replace-captured-target", offered == JsonSerializer.Serialize(currentStock.Evidence()), new { Stock = currentStock.Evidence(), Scope = "The explicit route handoff captures the eligible product before leaving; a disposed source panel cannot change that intent." });
            await staff.SelectSectionAsync("Catálogo"); panel = staff.CatalogEditor!; panel.ChooseProduct(ropeId);
            await panel.UseStockAsync(); var editor = staff.StockEditor!;
            await Check("prepared-product-preserves-physical-position", editor.SelectedSlot is { Label: "S4", OnHand: 0 } && JsonSerializer.Serialize(editor.Evidence()).Contains(ropeId.ToString()), editor.Evidence());
            editor.SetDraft("capacity", "5"); editor.SetDraft("reason", ""); await editor.SubmitAsync(true);
            await Check("new-product-zero-stock-allocation", editor.SelectedSlot is { Label: "S4", OnHand: 0, Capacity: 5 } assigned && assigned.ProductId == ropeId && (await Slots()).All(slot => slot.OnHand == 0), editor.Evidence());
            editor.SetDraft("quantity", "3"); await OperatorCaptureGate("catalog-stock-preview", editor.Evidence()); await editor.SubmitAsync(false);
            await Check("explicit-new-product-replenishment", editor.SelectedSlot is { Label: "S4", OnHand: 3, Capacity: 5 } stocked && stocked.ProductId == ropeId, editor.Evidence());
            editor.Select(DispensingKind.Locker, 3); await staff.SelectSectionAsync("Catálogo"); panel = staff.CatalogEditor!; panel.ChooseRoute(2, "pt-BR"); await panel.DiscoverAsync(); panel.ChooseMember("giant-rat"); await panel.ImportSelectedAsync(); var ratId = panel.SelectedProduct!.ProductId;
            await panel.ApproveSelectedAsync(); panel.PriceDraft = "23"; await panel.SavePriceAsync(); await panel.UseStockAsync(); editor = staff.StockEditor!;
            await Check("distinct-live-Locker-product-position", editor.SelectedSlot is { Label: "A4", OnHand: 0 } && JsonSerializer.Serialize(editor.Evidence()).Contains(ratId.ToString()), new { ProductId = ratId, Ui = editor.Evidence() });
            editor.SetDraft("name", ""); await editor.SubmitAsync(true); editor.SetDraft("name", "Catalog qualification unit"); editor.SetDraft("category", ""); editor.SetDraft("hp", ""); editor.SetDraft("trait", ""); foreach (var stat in new[] { "strength", "dexterity", "constitution", "intelligence", "wisdom", "charisma" }) editor.SetDraft(stat, ""); await editor.SubmitAsync(false);
            await Check("live-Locker-name-only-optional-empty", editor.SelectedSlot is { Label: "A4", OnHand: 1 } placed && placed.ProductId == ratId, editor.Evidence());
            await Login("neko-op"); var operatorRole = Model.Session!.Role; var forbidden = await Model.Work(token => Runtime.Market.SetPriceAsync(Model.Context("Synthetic operator price denial"), ropeId, 99, 1, token));
            await Check("operator-cannot-prepare-new-catalog", operatorRole == Role.Operator && forbidden.Code == ResultCode.Forbidden && (await Products()).Single(product => product.ProductId == ropeId).PriceCredits == 37, new { forbidden.Code, Products = (await Products()).Select(Identity) });
            await Login("neko-adm"); await Check("catalog-finance-and-hardware-unchanged", (await Wallet()) == walletBefore && Runtime.Serial is null && app.SerialObservations.Length == 0, new { BeforeWallet = walletBefore, AfterWallet = await Wallet(), Hardware = "No serial adapter or emulator created", Products = (await Products()).Select(Identity), Slots = await Slots() });
            await Converge(); await Save("final-catalog-sql-identities.json", await SqlCatalogIdentities());
        }
        finally { Runtime.Source.Observe = oldObserver; await Save("catalog-http-observations.json", http.ToArray()); }
        Task<IReadOnlyList<ProductSnapshot>> Products() => Model.Work(token => Runtime.Market.GetProductsAsync(token));
        Task<IReadOnlyList<SlotSnapshot>> Slots() => Model.Work(token => Runtime.Market.GetSlotsAsync(token));
        static object Identity(ProductSnapshot product) => new { product.ProductId, product.Source, product.Name, product.Approved, product.PriceCredits, product.Revision, Variants = product.CatalogVariants.Select(variant => new { variant.RequestedLanguage, variant.ServedLanguage, variant.SourceUrl, variant.ContentSha256 }) };
    }
    private Task<object> SqlCatalogIdentities() => Model.Work(async token =>
    {
        await using var connection = new SqlConnection(Runtime.Configuration.SqlConnection); await connection.OpenAsync(token);
        await using var command = new SqlCommand("SELECT ProductId,Provider,Ruleset,Collection,ResourceIndex FROM DmpCatalogMaster ORDER BY SourceKey", connection); await using var reader = await command.ExecuteReaderAsync(token); var rows = new List<object>();
        while (await reader.ReadAsync(token)) rows.Add(new { ProductId = reader.GetString(0), Provider = reader.GetString(1), Ruleset = reader.GetString(2), Collection = reader.GetString(3), Index = reader.GetString(4) }); return (object)rows;
    });

    private async Task CatalogImportFenceAsync(bool controlled)
    {
        await Check("import-fence-composition", Runtime.DevelopmentToolsEnabled == controlled && Runtime.Serial is null, new { Runtime.DevelopmentToolsEnabled, Controlled = controlled, Scope = controlled ? "Explicit marked fixture/Administrator, bounded UI continuation gates only; no authorization/transport bypass" : "Normal development-tools-OFF existing-identity import completion" });
        await Login("neko-adm"); await Model.NavigateAsync<StaffAllocationPage>(); var staff = (StaffAllocationPage)NavigationService.Current!;
        var editor = staff.CatalogEditor!; var before = await Model.Work(token => Runtime.Market.GetProductsAsync(token)); var slots = await Model.Work(token => Runtime.Market.GetSlotsAsync(token)); var wallet = await Wallet();
        var sentinel = before.Single(product => product.Source.Index == "oil-of-etherealness"); var rope = before.Single(product => product.Source.Index == "rope-hempen-50-feet");
        editor.ChooseProduct(sentinel.ProductId); editor.PriceDraft = "31";
        var http = new ConcurrentQueue<CatalogHttpObservation>(); var oldObserver = Runtime.Source.Observe; Runtime.Source.Observe = row => { http.Enqueue(row); oldObserver?.Invoke(row); };
        try
        {
            if (controlled)
            {
                var imported = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var releaseImport = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                var read = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously); var releaseRead = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                Task<Result<ProductSnapshot>>? importing = null; Task? refreshing = null;
                try
                {
                    staff.ImportPublicationForQualification = async () => { imported.TrySetResult(); await releaseImport.Task; };
                    staff.ParentPublicationForQualification = async () => { read.TrySetResult(); await releaseRead.Task; };
                    importing = staff.ImportCatalogResourceAsync(rope.Source, "pt-BR"); await imported.Task.WaitAsync(TimeSpan.FromSeconds(12));
                    refreshing = staff.RefreshForQualificationAsync(); await read.Task.WaitAsync(TimeSpan.FromSeconds(8));
                    var lifetime = JsonSerializer.SerializeToElement(staff.CatalogLifetimeEvidence());
                    await Check("exact-old-installed-invalidated-interval", ReferenceEquals(editor, staff.CatalogEditor) && !refreshing.IsCompleted && lifetime.GetProperty("CatalogView").GetInt64() != lifetime.GetProperty("InstalledCatalogView").GetInt64(), new { Lifetime = staff.CatalogLifetimeEvidence(), OldEditor = editor.Evidence(), Scope = "Real import service has returned; parent DB read completed but replacement deliberately awaits. Old editor identity/version still installed." });
                    releaseImport.TrySetResult(); var result = await importing;
                    await Check("old-import-result-cannot-mutate-shared-target-or-draft", result.Code == ResultCode.Succeeded && result.Value?.ProductId == rope.ProductId && ReferenceEquals(editor, staff.CatalogEditor) && !refreshing.IsCompleted && editor.SelectedProduct?.ProductId == sentinel.ProductId && editor.PriceDraft == "31", new { Result = new { result.Code, ProductId = result.Value?.ProductId, Source = result.Value?.Source }, Lifetime = staff.CatalogLifetimeEvidence(), Ui = editor.Evidence() });
                    releaseRead.TrySetResult(); await refreshing;
                    await Check("replacement-keeps-newer-selection-and-draft", !ReferenceEquals(editor, staff.CatalogEditor) && staff.CatalogEditor!.SelectedProduct?.ProductId == sentinel.ProductId && staff.CatalogEditor.PriceDraft == "31", new { Lifetime = staff.CatalogLifetimeEvidence(), Ui = staff.CatalogEditor!.Evidence() });
                }
                finally
                {
                    releaseImport.TrySetResult(); releaseRead.TrySetResult(); staff.ImportPublicationForQualification = null; staff.ParentPublicationForQualification = null;
                    if (importing is not null) try { await importing; } catch (Exception) { }
                    if (refreshing is not null) try { await refreshing; } catch (Exception) { }
                }
            }
            else
            {
                var result = await staff.ImportCatalogResourceAsync(rope.Source, "pt-BR");
                await Check("valid-current-import-selects-real-target", result.Code == ResultCode.Succeeded && result.Value?.ProductId == rope.ProductId && editor.SelectedProduct?.ProductId == rope.ProductId && editor.PriceDraft == "37", new { ProductId = result.Value?.ProductId, Source = result.Value?.Source, Lifetime = staff.CatalogLifetimeEvidence(), Ui = editor.Evidence(), Scope = "Normal DevOFF helper; existing external identity reimport, no new resource or unit" });
                editor.ChooseProduct(sentinel.ProductId); await Check("valid-import-keeps-other-product-draft", editor.PriceDraft == "31" && editor.SelectedProduct?.PriceCredits == 19, editor.Evidence());
            }
            var after = await Model.Work(token => Runtime.Market.GetProductsAsync(token));
            string Facts(IEnumerable<ProductSnapshot> products) => JsonSerializer.Serialize(products.OrderBy(product => product.ProductId).Select(product => new { product.ProductId, product.Source, product.Approved, product.PriceCredits }));
            await Check("import-fence-no-duplicate-stock-or-financial-effect", before.Count == 3 && after.Count == 3 && Facts(before) == Facts(after) && JsonSerializer.Serialize(slots) == JsonSerializer.Serialize(await Model.Work(token => Runtime.Market.GetSlotsAsync(token))) && await Wallet() == wallet && app.SerialObservations.Length == 0, new { Before = before.Select(product => new { product.ProductId, product.Source, product.Approved, product.PriceCredits }), After = after.Select(product => new { product.ProductId, product.Source, product.Approved, product.PriceCredits }), Slots = slots, WalletBefore = wallet, WalletAfter = await Wallet(), Http = http.ToArray(), Hardware = "No serial/emulator opened; zero hardware traffic" });
            await Converge();
        }
        finally { Runtime.Source.Observe = oldObserver; await Save("import-fence-http-observations.json", http.ToArray()); }
    }
}
