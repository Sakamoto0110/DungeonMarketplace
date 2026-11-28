"""Private closed-export/trace analysis only; no provider or application action."""
import collections
import hashlib
import json
import pathlib

ROOT = pathlib.Path(r"C:\Users\Nekovih\dev\DungeonMarketplace")
WAVE = ROOT / "qualification/desktop/catalog-allocation-20261128-01"
PHASE = WAVE / "normal-smoke17"
PRIVATE = WAVE / "normal-observer17/private-exports"
def read(path): return json.loads(path.read_text(encoding="utf-8-sig"))
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest().upper()
def canon(rows): return sorted(json.dumps(row, sort_keys=True, separators=(",", ":")) for row in rows)
def digest(rows): return hashlib.sha256(json.dumps(canon(rows), separators=(",", ":")).encode()).hexdigest().upper()
def write(name, value): (PHASE / name).write_text(json.dumps(value, indent=2) + "\n")
checks = []
def check(id, passed, actual=None):
    checks.append({"Id": id, "Passed": bool(passed), "Actual": actual})
    if not passed:
        write("smoke-comparison.json", {"Passed": False, "Checks": checks, "Action": "Remain closed; no second application open or repair."})
        raise AssertionError(id)

base = read(PRIVATE / "before-activation01.json")
prepared = read(PRIVATE / "after-activation01.json")
after = read(PRIVATE / "after-normal-smoke01.json")
check("third-export-complete-same-binding", after["Passed"] and (after["TerminalId"], after["DatabaseName"]) == (base["TerminalId"], base["DatabaseName"]) and all(isinstance(rows, list) for side in ["Local", "Remote"] for rows in after[side].values()))
for side, changed in [("Local", {"SlotRow", "AuditRow", "OutboxRow"}), ("Remote", {"DmpSlotRow", "DmpAuditRow", "DmpInbox", "DmpSlotOfferRow"})]:
    check(side + "-same-selected-table-set", set(after[side]) == set(prepared[side]))
    for table in after[side]:
        if table not in changed: check("full-selected-" + table + "-same-as-prepare", canon(after[side][table]) == canon(prepared[side][table]), len(after[side][table]))

financial = ["AccountRow", "LedgerRow", "PurchaseRow", "UnitRow", "AttemptRow", "HoldRow", "MovementRow", "ResolutionRow", "PriceRow", "EvidenceRow"]
financial_digest = hashlib.sha256(json.dumps({table: digest(after["Local"][table]) for table in financial}, sort_keys=True, separators=(",", ":")).encode()).hexdigest().upper()
check("all-original-financial-selected-digest-identical", financial_digest == read(WAVE / "normal-preflight17/private-row-digests.json")["FinancialAggregateSha256"], financial_digest)
for table in financial + ["ProductRow", "ExemplarRow"]: check("original-preactivation-" + table + "-unchanged", canon(base["Local"][table]) == canon(after["Local"][table]))

old_slots = {row["SlotId"]: row for row in prepared["Local"]["SlotRow"]}
new_slots = {row["SlotId"]: row for row in after["Local"]["SlotRow"]}
check("all28-local-slot-identities-retained", len(new_slots) == len(old_slots) == 28 and set(new_slots) == set(old_slots))
changed_slots = []
for id, old in old_slots.items():
    new = new_slots[id]
    if old == new: continue
    changed_slots.append(old["Label"])
    fields = {key for key in old if old[key] != new[key]}
    check("recovery-only-slot-fields-" + old["Label"], fields == {"Revision", "BusyUntilUtc"} and new["Revision"] == old["Revision"] + 1 and old["LastDurationMs"] > 0)
check("exact-recovery-S2-E3", set(changed_slots) == {"S2", "E3"})

old_events = {row["EventId"]: row for row in prepared["Local"]["OutboxRow"]}
new_events = {row["EventId"]: row for row in after["Local"]["OutboxRow"]}
check("125-local-event-identities", len(new_events) == 125 and len(old_events) == 123 and set(old_events).issubset(new_events))
for id, old in old_events.items():
    new = new_events[id]
    expected = old.copy()
    if old["State"] != 2: expected.update(State=2, Attempts=old["Attempts"] + 1)
    check("old-outbox-immutable-payload-" + id, new == expected)
extra_events = [row for id, row in new_events.items() if id not in old_events]
check("two-recovery-events-only", len(extra_events) == 2 and all(row["EventType"] == "ConservativeReuseDeadline" for row in extra_events))
expected_streams = {"slot:" + id for id, row in old_slots.items() if row["Label"] in {"S2", "E3"}}
check("two-expected-recovery-streams", {row["StreamId"] for row in extra_events} == expected_streams)
for row in extra_events:
    previous = max(r["StreamVersion"] for r in old_events.values() if r["StreamId"] == row["StreamId"])
    check("recovery-next-stream-version-" + row["StreamId"], row["StreamVersion"] == previous + 1)
check("one-recovery-transaction", len({row["TransactionId"] for row in extra_events}) == 1)
check("no-pending-or-local-conflict", all(row["State"] == 2 for row in new_events.values()))

receipts = {row["EventId"]: row for row in after["Remote"]["DmpInbox"]}
old_receipts = {row["EventId"]: row for row in base["Remote"]["DmpInbox"]}
check("125-unique-receipts", len(receipts) == len(after["Remote"]["DmpInbox"]) == 125)
check("original119-receipts-full-rows-preserved", len(old_receipts) == 119 and all(receipts.get(id) == row for id, row in old_receipts.items()))
receipt_fields = ["EventId", "TransactionId", "StreamId", "StreamVersion", "PayloadHash", "EventType"]
check("125-exact-full-terminal-tuples", set(receipts) == set(new_events) and all(all(str(row[key]).lower() == str(receipts[id][key]).lower() for key in receipt_fields) and receipts[id]["TerminalId"] == after["TerminalId"] for id, row in new_events.items()))
remote_offers = after["Remote"]["DmpSlotOfferRow"]
check("three-exact-remote-offers", len(remote_offers) == 3 and all(row["TerminalId"] == after["TerminalId"] for row in remote_offers) and canon([{key: value for key, value in row.items() if key != "TerminalId"} for row in remote_offers]) == canon(after["Local"]["SlotOfferRow"]))
prices = {new_slots[row["SlotId"]]["Label"]: row["UnitPrice"] for row in after["Local"]["SlotOfferRow"]}
check("position-prices10-100-25", prices == {"S1": 10, "S2": 100, "A1": 25})

old_remote_slots = {row["SlotId"]: row for row in prepared["Remote"]["DmpSlotRow"]}
new_remote_slots = {row["SlotId"]: row for row in after["Remote"]["DmpSlotRow"]}
check("same-five-remote-slot-identities", set(old_remote_slots) == set(new_remote_slots) and len(new_remote_slots) == 5)
for id, old in old_remote_slots.items():
    row = new_remote_slots[id]
    changed = {key for key in old if old[key] != row[key]}
    check("remote-slot-allowed-feature-recovery-fields-" + old["Label"], changed.issubset({"Revision", "BusyUntilUtc"}))
    check("remote-slot-current-local-selected-fields-" + old["Label"], all(row[key] == new_slots[id][key] for key in row if key in new_slots[id]))
old_audit = {row["AuditId"]: row for row in prepared["Local"]["AuditRow"]}
new_audit = {row["AuditId"]: row for row in after["Local"]["AuditRow"]}
check("local61audits-preserved-one-recover", len(new_audit) == 62 and all(new_audit.get(id) == row for id, row in old_audit.items()) and [row["Kind"] for id, row in new_audit.items() if id not in old_audit] == ["Recover"])
old_remote_audit = {row["AuditId"]: row for row in base["Remote"]["DmpAuditRow"]}
remote_audit = {row["AuditId"]: row for row in after["Remote"]["DmpAuditRow"]}
check("remote60audit-preserved-now62", len(remote_audit) == 62 and all(remote_audit.get(id) == row for id, row in old_remote_audit.items()))
check("all-local-audits-projected", set(remote_audit) == set(new_audit) and all(all(remote_audit[id][key] == value for key, value in row.items() if key in remote_audit[id]) for id, row in new_audit.items()))

smoke = read(PHASE / "application-smoke.json")
binding = read(PHASE / "startup-runtime-binding.json")
ownership = read(PHASE / "launcher-ownership.json")
close = read(PHASE / "normal-close-request.json")
cleanup = read(PHASE / "application-cleanup.json")
operations = read(PHASE / "operations-cleanup.json")
check("normal-sidecar-startup-passed", smoke["Passed"] and smoke["ActiveHandshake"] and smoke["PingOk"] and smoke["StatusOk"] and smoke["ChildPidMatches"] and len(smoke["Hosts"]) == 1)
check("normal-flags-exact-data-noMCP-noDev-noInitialize", "--data-dir" in binding["CommandLine"] and str(ROOT / "work/fresh-demo/installation-20261125-01") in binding["CommandLine"] and all(flag not in binding["CommandLine"] for flag in ["--qualification-mcp", "--synthetic-demo-tools", "--initialize-fresh-demo"]))
check("four-actual-mapped-modules-exact", len(binding["MappedConsumerModules"]) == 4 and all(sha(pathlib.Path(row["Path"])) == row["Sha256"] for row in binding["MappedConsumerModules"]))
rect = smoke["NativeWindowRect"]
check("normal-maximized-physical-restore2700-minus200", rect["IsZoomed"] and rect["RestoreLeft"] == 2700 and rect["RestoreTop"] == -200)
check("one-session-one-normal-close-after120-before240", ownership["InitialExitCode"] == 0 and ownership["FamilyClosed"] and ownership["ObservedTargetPids"] == [6812] and len(ownership["ObservedHostPids"]) == 1 and ownership["EmulatorStoppedAfterFamilyClosed"] and not ownership["RemainingExactFamily"] and close["CloseMainWindowReturned"] and 130 <= close["ElapsedAfterStartupSeconds"] < 240 and close["ApplicationReopens"] == 0)
check("zero-cleanup-workers-providers-scroll", cleanup["CleanupCompletedBeforeWatchdogShutdown"] and all(cleanup[key] == 0 for key in ["PendingWorkers", "OpenProviderSessions", "ScrollChromeRegistrations"]))
check("operations-drained-disposed", operations["WorkerDrained"] and operations["WpfHookRemoved"] and operations["CrashHandlersRemoved"] and operations["InspectionDisposed"] and operations["LoggerDisposedOffDispatcher"] and operations["ProviderCallsAfterProbe"] == 0)
traffic = read(PHASE / "serial-lifecycle.json")
check("identification-only-zeroLIGHT-zeroActuation", len(traffic) == 4 and all(row["Traffic"]["Purpose"] == "Probe" for row in traffic) and not any(bytes.fromhex(row["Traffic"]["Hex"]).startswith(b"LIGHT[") for row in traffic) and collections.Counter(row["Traffic"]["Direction"] for row in traffic) == {"TX": 2, "RX": 2})
write("smoke-comparison.json", {"Passed": True, "Checks": checks, "PrivateAfterExport": {"Path": str(PRIVATE / "after-normal-smoke01.json"), "Sha256": sha(PRIVATE / "after-normal-smoke01.json")}, "FinancialDigestUnchanged": financial_digest, "MeasuredLifecycleEvents": extra_events, "Prices": prices, "LocalEventCount": 125, "ExactReceiptCount": 125, "PendingCount": 0, "LocalConflictCount": 0, "RemoteConflictJournal": "Not exported by the sealed observer; no historical remote journal claim. All current local events and terminal receipt tuples agree exactly.", "NoAdditionalAppOpen": True, "NoFinancialStockBusinessCommands": True, "Scope": "Post-judge normal readiness on same retained data, actual automatic120s scheduler, actual native frame and one normal close. Full selected keyed financial/business rows preserved; no credentials/private names in this comparison."})
write("orchestration-note.json", {"Kind": "Shell command footer typo after successful observer", "Text": "The normal-close/observer command ended with exit$code instead of exit $code. The owned app had already closed normally; observer export/execution.json recorded exit0. The footer failed to resolve a command. No application or successful observer was rerun and no business command was issued.", "ProductFailure": False})
print(json.dumps({"Passed": True, "Checks": len(checks), "ExactEventsReceipts": 125, "Pending": 0, "LocalConflicts": 0, "NormalRecoveryEvents": 2, "FinancialDigestUnchanged": financial_digest}))
