using System.IO;
using System.Reflection;
using System.Runtime.Loader;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using DungeonMarketplace.Core;
using DungeonMarketplace.Core.Persistence;

// Judge-owned evidence helper. Calls the frozen consumer's normal identity service;
// it never modifies product source, directly edits business rows, or actuates hardware.
var publication = @"C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261125-02";
var directory = @"C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-judge-20261125-01";
var recovery = args.Length == 1 && args[0] == "reconcile-original";
var verify = args.Length == 1 && args[0] is "verify-original" or "verify-after-fatal";
var evidenceRoot = @"C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-fresh-demo\final-runtime-01";
var evidence = Path.Combine(evidenceRoot, recovery ? "original-d10-result.json" : verify ? args[0] == "verify-after-fatal" ? "original-d10-after-final-fatal.json" : "original-d10-reopened.json" : "adverse-account-admission.json");
if (File.Exists(evidence)) return 2;
IAsyncDisposable? runtime = null;
try
{
    using var installation = JsonDocument.Parse(await File.ReadAllTextAsync(Path.Combine(directory, "installation.json")));
    if (installation.RootElement.GetProperty("TerminalId").GetString() != "DMP-FRESH-903d40056cd74f18") return 3;
    AssemblyLoadContext.Default.Resolving += (_, name) =>
    {
        var path = Path.Combine(publication, name.Name + ".dll");
        return File.Exists(path) ? AssemblyLoadContext.Default.LoadFromAssemblyPath(path) : null;
    };
    var assembly = AssemblyLoadContext.Default.LoadFromAssemblyPath(Path.Combine(publication, "DungeonMarketplace.Desktop.dll"));
    var runtimeType = assembly.GetType("DungeonMarketplace.Desktop.DemoRuntime", throwOnError: true)!;
    var open = runtimeType.GetMethod("OpenAsync", BindingFlags.Public | BindingFlags.Static)!;
    var task = (Task)open.Invoke(null, [directory, null, null, null, null, null, false])!;
    await task;
    var instance = task.GetType().GetProperty("Result")!.GetValue(task)!;
    runtime = (IAsyncDisposable)instance;
    var service = (IIdentityService)runtimeType.GetProperty("Market")!.GetValue(instance)!;
    if (recovery || verify)
        return await ReconcileOrVerifyAsync(instance, service, recovery, directory, evidenceRoot, evidence);
    var bytes = ProtectedData.Unprotect(await File.ReadAllBytesAsync(Path.Combine(directory, "synthetic-account.dpapi")), null, DataProtectionScope.CurrentUser);
    Result<SessionSnapshot> result;
    var operation = Guid.NewGuid();
    try
    {
        var password = Encoding.UTF8.GetString(bytes);
        result = await service.RegisterAsync(operation, "Ana", "adverse-adventurer", "adverse-adventurer@example.com", password);
    }
    finally { CryptographicOperations.ZeroMemory(bytes); }
    await File.WriteAllTextAsync(evidence, JsonSerializer.Serialize(new
    {
        Utc = DateTimeOffset.UtcNow, Passed = result.Code == ResultCode.Succeeded,
        OperationId = operation, Result = result.Code,
        User = result.Value is { } user ? new { user.UserId, user.PersonalName, user.Username, user.Role } : null,
        Publication = publication, Fixture = directory,
        Scope = "Judge synthetic account setup through the frozen normal IIdentityService.RegisterAsync. Headless, not native signup; existing users/keys/passwords/stock/prices not reset. No configured board/actuation. Secret decrypted only in memory, never printed."
    }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine(result.Code == ResultCode.Succeeded ? "JUDGE_ACCOUNT_SETUP_PASS" : "JUDGE_ACCOUNT_SETUP_FAIL");
    return result.Code == ResultCode.Succeeded ? 0 : 1;
}
catch (Exception exception)
{
    await File.WriteAllTextAsync(evidence, JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = false, SafeError = exception.GetType().Name, Scope = "Judge helper failed; no raw exception/credentials persisted." }));
    Console.WriteLine("JUDGE_ACCOUNT_SETUP_FAILED_" + exception.GetType().Name);
    return 1;
}
finally { if (runtime is not null) await runtime.DisposeAsync(); }

static async Task<int> ReconcileOrVerifyAsync(object instance, IIdentityService identity, bool reconcile, string directory, string root, string evidence)
{
    var market = instance.GetType().GetProperty("Market")!.GetValue(instance)!;
    var wallet = (IWalletService)market;
    var fulfillment = (IFulfillmentService)market;
    var inventory = (IInventoryService)market;
    var witnesses = (IReconciliationEvidenceService)market;
    var sync = (ISyncService)instance.GetType().GetProperty("Sync")!.GetValue(instance)!;
    var journalPath = Path.Combine(directory, "pcb-a-journal.json");
    var journalBefore = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(journalPath)));
    var bytes = ProtectedData.Unprotect(await File.ReadAllBytesAsync(Path.Combine(directory, "synthetic-account.dpapi")), null, DataProtectionScope.CurrentUser);
    Result<SessionSnapshot> login;
    try { login = await identity.LoginAsync("adverse-adventurer", Encoding.UTF8.GetString(bytes)); }
    finally { CryptographicOperations.ZeroMemory(bytes); }
    if (login.Code != ResultCode.Succeeded || login.Value is not { } customer) throw new InvalidOperationException("Existing judge customer required");
    var attempt = Guid.Parse("87381062-a82b-4fc0-b19b-391aa7f11f2e");
    var beforeWallet = (await wallet.GetOwnAsync(customer.SessionId)).Value!;
    var beforeHistory = await fulfillment.GetOwnHistoryAsync(customer.SessionId);
    var purchase = beforeHistory.Single(row => row.Units.Any(unit => unit.AttemptId == attempt));
    var unit = purchase.Units.Single(row => row.AttemptId == attempt);
    var beforeSlot = (await inventory.GetSlotsAsync()).Single(row => row.SlotId == purchase.SlotId);
    object? reconciliation = null;
    if (reconcile)
    {
        if (beforeWallet.PostedCredits != 1000 || beforeWallet.HeldCredits != 10 || unit.UnitPriceCredits != 10 || unit.State != UnitState.Unknown)
            throw new InvalidOperationException("Original unknown hold/price invariant failed");
        var denied = await fulfillment.ResolveAsync(new(Guid.NewGuid(), customer.SessionId, "Independent judge common role must not use colour as evidence"), new(attempt, ResolutionOutcome.NoEffect, []));
        var afterDenied = (await wallet.GetOwnAsync(customer.SessionId)).Value!;
        identity.Logout(customer.SessionId);
        var operatorLogin = await identity.LoginAsync("neko-op", "123456");
        if (operatorLogin.Code != ResultCode.Succeeded || operatorLogin.Value is not { } actor) throw new InvalidOperationException("Persisted operator login required");
        var missing = await fulfillment.ResolveAsync(new(Guid.NewGuid(), actor.SessionId, "Independent judge missing evidence denial"), new(attempt, ResolutionOutcome.NoEffect, []));
        await File.WriteAllTextAsync(Path.Combine(root, "original-d10-progress.json"), JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, BeforeWallet = beforeWallet, BeforeSlot = beforeSlot, OriginalUnit = unit, CommonDenied = denied.Code, AfterCommonDenial = afterDenied, MissingEvidence = missing.Code, Actor = new { actor.UserId, actor.Role } }, new JsonSerializerOptions { WriteIndented = true }));
        if (denied.Code != ResultCode.Forbidden || missing.Code != ResultCode.InsufficientEvidence || afterDenied != beforeWallet)
            throw new InvalidOperationException("Role/evidence denial failed");
        var rawPath = Path.Combine(root, "receive-no-reply", "serial-lifecycle.json");
        using var raw = JsonDocument.Parse(await File.ReadAllTextAsync(rawPath));
        var frames = raw.RootElement.EnumerateArray().Select(row => row.GetProperty("Traffic")).ToArray();
        var matching = frames.Where(row => row.GetProperty("Purpose").GetString() == "Actuation" && row.GetProperty("AttemptId").GetGuid() == attempt).ToArray();
        if (matching.Count(row => row.GetProperty("Direction").GetString() == "TX") != 1) throw new InvalidOperationException("Exactly one original TX required");
        var ack = matching.Single(row => row.GetProperty("Direction").GetString() == "RX");
        if (ack.GetProperty("Hex").GetString() != "4F4B3B0D0A") throw new InvalidOperationException("Retained exact contract ACK required");
        var rawHash = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(rawPath)));
        var summary = JsonSerializer.Serialize(new { Source = "Judge retained verified release emulator/actual COM ACK", AttemptId = attempt, RawSha256 = rawHash, ActualAck = "4F4B3B0D0A", PhysicalPcbHardware = false, Convention = "Approved emulator ACK convention only; no physical rotation sensor or colour evidence" });
        var witness = await witnesses.RecordWitnessAsync(new(Guid.NewGuid(), actor.SessionId, "Independent judge retained attempt-specific contract ACK witness"), new(attempt, "RotationObserved", ack.GetProperty("Utc").GetDateTimeOffset(), summary));
        if (witness.Code != ResultCode.Succeeded || witness.Value is not { } reference) throw new InvalidOperationException("Original witness admission failed");
        var context = new CommandContext(Guid.NewGuid(), actor.SessionId, "Independent judge resolve original10 hold from retained ACK, never colour or resend");
        var request = new ResolutionRequest(attempt, ResolutionOutcome.Fulfilled, [reference]);
        var first = await fulfillment.ResolveAsync(context, request);
        var replay = await fulfillment.ResolveAsync(context, request);
        var identical = first.Code == ResultCode.Succeeded && replay.Code == ResultCode.Succeeded && first.Value == replay.Value;
        reconciliation = new { Actor = new { actor.UserId, actor.Role }, CommonDenied = denied.Code, MissingEvidence = missing.Code, Witness = witness.Value, Context = context, First = first, Replay = replay, Identical = identical, RawTrafficSha256 = rawHash };
        await File.WriteAllTextAsync(Path.Combine(root, "original-d10-resolution-progress.json"), JsonSerializer.Serialize(reconciliation, new JsonSerializerOptions { WriteIndented = true }));
        if (!identical) throw new InvalidOperationException("Duplicate original resolution invariant failed");
        identity.Logout(actor.SessionId);
        bytes = ProtectedData.Unprotect(await File.ReadAllBytesAsync(Path.Combine(directory, "synthetic-account.dpapi")), null, DataProtectionScope.CurrentUser);
        try { login = await identity.LoginAsync("adverse-adventurer", Encoding.UTF8.GetString(bytes)); }
        finally { CryptographicOperations.ZeroMemory(bytes); }
        customer = login.Value!;
    }
    var afterWallet = (await wallet.GetOwnAsync(customer.SessionId)).Value!;
    var afterHistory = await fulfillment.GetOwnHistoryAsync(customer.SessionId);
    var afterSlot = (await inventory.GetSlotsAsync()).Single(row => row.SlotId == purchase.SlotId);
    var state = await sync.GetStatusAsync();
    for (var tick = 0; tick < 20 && state.PendingCount > 0; tick++) { state = await sync.TickAsync(); if (state.PendingCount > 0) await Task.Delay(2100); }
    await sync.TickAsync();
    var journalAfter = Convert.ToHexString(SHA256.HashData(await File.ReadAllBytesAsync(journalPath)));
    var passed = afterWallet.PostedCredits == 990 && afterWallet.HeldCredits == 0 && afterSlot.OnHand == 1 && afterHistory.Single(row => row.PurchaseId == purchase.PurchaseId).Units.Single().State == UnitState.Fulfilled && journalBefore == journalAfter && state.PendingCount == 0 && state.ConflictCount == 0;
    await File.WriteAllTextAsync(evidence, JsonSerializer.Serialize(new { Utc = DateTimeOffset.UtcNow, Passed = passed, Mode = reconcile ? "Original D10" : "Reopen existing resolved state", OriginalAttempt = attempt, BeforeWallet = beforeWallet, BeforeSlot = beforeSlot, AfterWallet = afterWallet, AfterSlot = afterSlot, AfterHistory = afterHistory, Reconciliation = reconciliation, Sync = state, JournalBefore = journalBefore, JournalAfter = journalAfter, JournalUnchanged = journalBefore == journalAfter, Scope = "Headless frozen normal consumer services; no configured serial adapter/emulator, no purchase, probe, status, resend or journal reset. Original persisted role/evidence/reason/price only. Existing users/effects retained." }, new JsonSerializerOptions { WriteIndented = true }));
    Console.WriteLine(passed ? "JUDGE_ORIGINAL_D10_PASS" : "JUDGE_ORIGINAL_D10_FAIL");
    return passed ? 0 : 1;
}
