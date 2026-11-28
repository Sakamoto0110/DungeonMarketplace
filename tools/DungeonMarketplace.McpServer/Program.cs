using System.ComponentModel;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text.Json;
using DungeonMarketplace.Qualification;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using ModelContextProtocol.Server;
using NekoLib.Pipes;
using DungeonMarketplace.McpTools;

Environment.SetEnvironmentVariable("NEKOLIB_SQLSERVER_PASSWORD", null);
Environment.SetEnvironmentVariable("SQLCMDPASSWORD", null);
if (args.Length != 1) { Console.Error.WriteLine("Expected a run-owned protected bridge lease path."); return 2; }
BridgeConnection connection;
try { connection = await BridgeConnection.OpenAsync(args[0]); }
catch (Exception exception) { Console.Error.WriteLine("Qualification attachment rejected: " + exception.GetType().Name); return 2; }
var builder = Host.CreateApplicationBuilder();
builder.Logging.ClearProviders();
builder.Logging.AddConsole(options => options.LogToStandardErrorThreshold = LogLevel.Trace);
builder.Services.AddSingleton(connection);
builder.Services.AddMcpServer().WithStdioServerTransport().WithTools<MarketplaceTools>();
await builder.Build().RunAsync();
return 0;

internal sealed class BridgeConnection(BridgeLease lease)
{
    public static async Task<BridgeConnection> OpenAsync(string path)
    {
        return new(await BridgeLeaseReader.ReadAndVerifyAsync(path));
    }
    public async Task<BridgeReply> SendAsync(string operation, object arguments, string? correlation, CancellationToken token)
    {
        if (correlation is not null && !Guid.TryParse(correlation, out _)) throw new ArgumentException("correlation must be a GUID; retain it to inspect/retry the SAME admitted operation.");
        var request = new BridgeRequest { Capability = lease.Capability, RequestId = correlation is null ? Guid.NewGuid() : Guid.Parse(correlation), Operation = operation, Arguments = JsonSerializer.SerializeToElement(arguments) };
        var pipe = new PipeClient(new PipeClientOptions { PipeName = lease.PipeName, ConnectTimeout = TimeSpan.FromSeconds(2), RequestTimeout = TimeSpan.FromSeconds(30), MaxMessageBytes = 64 * 1024 });
        var result = await pipe.SendAsync("qualification.command", request, token);
        return result.Data?.Deserialize<BridgeReply>() ?? throw new InvalidOperationException("Bridge unavailable; do not replay mutations with a new correlation ID.");
    }
}

[McpServerToolType]
internal sealed class MarketplaceTools(BridgeConnection bridge)
{
    [McpServerTool(Name = "market_emulator_state", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read an actual Locker LED state through the existing release protocol, only on the active Superuser emulator page with a verified emulator anchor. Does not send a light/motor command or change stock/saldo.")]
    public Task<BridgeReply> EmulatorState(int address = 0, CancellationToken cancellationToken = default) => bridge.SendAsync("emulator-state", new { address }, null, cancellationToken);

    [McpServerTool(Name = "market_controls", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Inspect actual loaded current-page WPF button labels/enabled/touch geometry, headings and field names, bounded to80 buttons/12 headings/20 fields. Never returns field values or password/email contents. No UIA/Sky/native control.")]
    public Task<BridgeReply> Controls(CancellationToken cancellationToken) => bridge.SendAsync("controls", new { }, null, cancellationToken);

    [McpServerTool(Name = "market_wait", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Wait up to5000ms for an actual registered page type name, optionally condition history-complete for finished continuous loading; default condition page. Then settle Loaded/Render/ContextIdle. Never synthesizes user input or resets InputOnly Idle.")]
    public Task<BridgeReply> Wait(string page, int timeoutMs = 5000, string condition = "page", CancellationToken cancellationToken = default) => bridge.SendAsync("wait", new { page, timeoutMs, condition }, null, cancellationToken);

    [McpServerTool(Name = "market_route_guard", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Qualification-only test of an actual registered NekoLib PageView role guard. Calls SwitchPage directly; it can navigate when allowed and deliberately isolates the framework guard from UI entry/parent routing. Approved IDs: stock/catalog/sync/uncertain/supervision/accounts/history/spring-maintenance/locker-maintenance/emulator.")]
    public Task<BridgeReply> Guard(string route, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("guard", new { route }, correlation, cancellationToken);

    [McpServerTool(Name = "market_accounts", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read actual complete account browse batches, all roles, through the persisted Administrator-authorized service. Returns total and bounded rows; no email/password/verifier/session capability.")]
    public Task<BridgeReply> Accounts(string search = "", int offset = 0, int pageSize = 50, CancellationToken cancellationToken = default) => bridge.SendAsync("accounts", new { search, offset, pageSize }, null, cancellationToken);

    [McpServerTool(Name = "market_inventory", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read actual physical Spring/Locker slot state and joined product names: stock, holds, capacity, enabled/busy/Unknown and revision. No actuation or stock mutation.")]
    public Task<BridgeReply> Inventory(string kind = "All", CancellationToken cancellationToken = default) => bridge.SendAsync("inventory", new { kind }, null, cancellationToken);

    [McpServerTool(Name = "market_history", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Read persisted Admin/Superuser history in complete filtered batches. Ledger amounts include Welcome/InitialCredit/Charge/Adjustment/Refund and actor/reason/ref. Withdrawal summaries have amount0 and separate original-price/charge/hold detail. Pass returned revision for subsequent offsets; ResetRequired means restart from0. UTC end is exclusive.")]
    public Task<BridgeReply> History(string fromUtc, string toUtc, string search = "", string kind = "All", int offset = 0, int pageSize = 50, string? revision = null, CancellationToken cancellationToken = default)
        => bridge.SendAsync("history", new { FromUtc = DateTimeOffset.Parse(fromUtc, System.Globalization.CultureInfo.InvariantCulture), ToUtc = DateTimeOffset.Parse(toUtc, System.Globalization.CultureInfo.InvariantCulture), Search = search, Kind = kind, Offset = offset, PageSize = pageSize, Revision = revision }, null, cancellationToken);

    [McpServerTool(Name = "market_set_field", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Set actual active controls: Allocation product GUID(empty removes), price/capacity draft; API filter text; History search/from/to/kind; Maintenance reason; visible Stock exemplar name/category/hp/strength/dexterity/constitution/intelligence/wisdom/charisma/trait; qualification reason on existing Superuser+Dev page only. Field changes are local drafts. Quantity uses market_stock_step, movement note market_stock_note; actual commits require explicit invoke/save. No arbitrary property/eval, credential, SQL or role assignment.")]
    public Task<BridgeReply> Field(string target, string field, string value, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("field", new { target, field, value }, correlation, cancellationToken);

    [McpServerTool(Name = "market_select", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Select an actual public channel, staff maintenance, Stock or Allocation position. Stock Spring rows require an allocated product; Allocation contains all16Spring/25Locker positions including empty ones. Bounds Spring0..15/Locker0..24; kind is for staff positions, quantity for public Spring. No DB allocation/replenishment/actuation.")]
    public Task<BridgeReply> Select(string target, int address, string correlation, string kind = "Spring", int quantity = 1, CancellationToken cancellationToken = default) => bridge.SendAsync("select", new { target, address, kind, quantity }, correlation, cancellationToken);

    [McpServerTool(Name = "market_invoke", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Invoke actual WPF actions. Allocation: allocation.refresh/save/cancel/review/open-api/open-stock. Save commits one selected physical position's product/capacity/price at zero added units, revision/role/stock/hold/busy/Unknown guards; cancel is local, review explicitly acknowledges current baseline. API: catalog-api.search/import/download, Superuser only; explicit per-item import+approval adds zero stock. Other preserved actions: history.apply/load-more, accounts.load-more/create-open/create-cancel, stock.refresh, maintenance.refresh/toggle, auth.open/cancel, help.open/close, sync.now. Qualification stock.review-pre-save-for-test uses a genuine captured same-page/session view once; no caller payload or DML. session.expire-current-for-test invalidates only own session. No old Stock allocation or product-wide price bypass, role assignment or arbitrary action. Retain correlation after a lost reply; never automatically replay writes.")]
    public Task<BridgeReply> Invoke(string command, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("invoke", new { command }, correlation, cancellationToken);

    [McpServerTool(Name = "market_stock_step", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Invoke the actual Spring stock row +/- callback. Address0..15; delta only-1 or+1. Draft begins0, minus never removes stock and plus respects current capacity/busy/held/Unknown state. No stock movement. Retain correlation to avoid replaying a draft step after a lost reply.")]
    public Task<BridgeReply> StockStep(int address, int delta, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("stock-step", new { address, delta }, correlation, cancellationToken);

    [McpServerTool(Name = "market_stock_action", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Invoke a visible Stock row action: note-open prepares optional note only; save invokes actual Salvar and records ONE explicit replenishment using that row's draft and revalidated revision; cancel discards only that position/product pending quantity/note/exemplar draft with NO movement. Allocation is a separate page. Kind Spring/Locker and address0..15/0..24. Disabled during an admitted save; uncertain writes cannot be canceled/erased. Preserve SAME correlation after lost response; no automatic retry, stock removal or role bypass.")]
    public Task<BridgeReply> StockAction(string kind, int address, string action, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("stock-action", new { kind, address, action }, correlation, cancellationToken);

    [McpServerTool(Name = "market_stock_note", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Operate only the active actual Stock note prompt: set edits its text(max128, preserving room for automatic audit context), use invokes Usar observação and prepares the optional note(including empty), cancel discards the edit. None records a stock movement. Snapshot reads current prompt value/physical position. No arbitrary dialog, account field or financial action.")]
    public Task<BridgeReply> StockNote(string action, string correlation, string value = "", CancellationToken cancellationToken = default) => bridge.SendAsync("stock-note", new { action, value }, correlation, cancellationToken);

    [McpServerTool(Name = "market_allocation_combo", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Open/close the actual active Allocation product ComboBox for native visual capture only. Admin/Superuser and normal modal/lifetime guards; no selection, price or DB write.")]
    public Task<BridgeReply> AllocationCombo(bool open, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("allocation-combo", new { open }, correlation, cancellationToken);

    [McpServerTool(Name = "market_catalog_query", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Set the actual Superuser API page's query controls. route0=potions,1=level1spells,2=monsters,3=equipment; language pt-BR/en. This only changes local controls; invoke catalog-api.search explicitly for authorized discovery.")]
    public Task<BridgeReply> CatalogQuery(int route, string language, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("catalog-query", new { route, language }, correlation, cancellationToken);

    [McpServerTool(Name = "market_catalog_select", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Mark/unmark one actual member of the API page's current query/filter for multi-item import. Only a returned resource index is accepted. No network/import/approval/stock write. Invoke catalog-api.import explicitly after reviewing selection.")]
    public Task<BridgeReply> CatalogSelect(string index, bool selected, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("catalog-select", new { index, selected }, correlation, cancellationToken);

    [McpServerTool(Name = "market_purchase", ReadOnly = false, Destructive = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Actual public Spring/Locker purchase controller, ONLY a marked disposable fixture with verified release emulator. action open invokes the enabled real button and returns after the actual confirmation modal is shown; inspect its current item/quantity/credit text before action confirm. cancel closes that same modal without admission. confirm awaits the same controller/service outcome(max45seconds); it can debit balance/stock exactly once. Normal authentication/quote/revision/reservation/D10 rules apply. Preserve SAME correlation after lost reply; never automatically retry or act on physical hardware.")]
    public Task<BridgeReply> Purchase(string action, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("purchase", new { action }, correlation, cancellationToken);

    [McpServerTool(Name = "market_snapshot", ReadOnly = true, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Inspect actual WPF page, attribute descriptors, real back/forward stacks(top50+total counts), role, selected item/quantity, menu/panels and loaded scroll geometry. No passwords/email contents/session capabilities.")]
    public Task<BridgeReply> Snapshot(CancellationToken cancellationToken) => bridge.SendAsync("snapshot", new { }, null, cancellationToken);

    [McpServerTool(Name = "market_navigate", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Navigate actual registered pages through NavigationService. Allowed public IDs home/spring/locker/account or authorized Portuguese staff destination. Completes navigation lifecycle then Dispatcher Loaded/Render/ContextIdle.")]
    public Task<BridgeReply> Navigate([Description("Registered public semantic ID or authorized staff destination")] string route, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("navigate", new { route }, correlation, cancellationToken);

    [McpServerTool(Name = "market_system_menu", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Toggle the actual anchored System dropdown; normal footer/profile/modal guards apply. Retry only the same correlation.")]
    public Task<BridgeReply> Menu(string correlation, CancellationToken cancellationToken) => bridge.SendAsync("menu", new { }, correlation, cancellationToken);

    [McpServerTool(Name = "market_back", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Invoke the SAME Back controller as the WPF footer and wait for navigation lifecycle/render. Snapshot exposes real SDK back/forward stacks, not a simulated history.")]
    public Task<BridgeReply> Back(string correlation, CancellationToken cancellationToken) => bridge.SendAsync("back", new { }, correlation, cancellationToken);

    [McpServerTool(Name = "market_login", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Authenticate through the normal WPF view-model/identity service with an existing protected fixture credential reference; never sends or returns plaintext passwords. Does not create/reset/elevate accounts.")]
    public Task<BridgeReply> Login(string username, [Description("staff-seed or fixture-customer; no path/password input")] string credentialRef, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("login", new { username, credentialRef }, correlation, cancellationToken);

    [McpServerTool(Name = "market_logout", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Use normal WPF signout and Idle cleanup, clearing role/workspace/modal state.")]
    public Task<BridgeReply> Logout(string correlation, CancellationToken cancellationToken) => bridge.SendAsync("logout", new { }, correlation, cancellationToken);

    [McpServerTool(Name = "market_scroll", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Scroll an actual loaded WPF scroll viewer to a bounded vertical offset. Semantic targets page/accounts/history/channels resolve the actual owning control; existing disabled axes and pinned Spring summary remain unchanged.")]
    public Task<BridgeReply> Scroll(string target, double offset, string correlation, CancellationToken cancellationToken) => bridge.SendAsync("scroll", new { target, offset }, correlation, cancellationToken);

    [McpServerTool(Name = "market_close", ReadOnly = false, Destructive = false, Idempotent = true, OpenWorld = false, UseStructuredContent = true)]
    [Description("Schedule normal WPF shutdown, drain provider/navigation work and delete the per-run protected bridge lease. Does not kill processes or stop shared SQL.")]
    public Task<BridgeReply> Close(string correlation, CancellationToken cancellationToken) => bridge.SendAsync("close", new { }, correlation, cancellationToken);
}
