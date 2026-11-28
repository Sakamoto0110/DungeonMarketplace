from pathlib import Path
import hashlib
import json

root = Path(__file__).resolve().parent
def read(name): return json.loads((root / name).read_text(encoding="utf-8-sig"))
def calls(name): return {r["Id"]: r for r in read(name)["Calls"]}
def data(call): return call["Result"]["structuredContent"]["data"]
def canonical(value): return json.dumps(value, sort_keys=True, separators=(",", ":"), ensure_ascii=False)

context = calls("context01/mcp-transcript.json")
emulator = calls("emulator01/mcp-transcript.json")
checks = {}
for lane, rows in [("Context", context), ("Emulator", emulator)]:
    prefix = "retained-" if lane == "Context" else ""
    before_history = data(rows[prefix + "history-before"])["Page"]["Entries"]
    after_history = data(rows[prefix + "history-after"])["Page"]["Entries"]
    checks[lane + "LedgerEqual"] = canonical(before_history) == canonical(after_history)
    checks[lane + "LedgerFourSum3037"] = len(after_history) == 4 and sum(r["Amount"] for r in after_history) == 3037
    before = {r["Slot"]["SlotId"]: r for r in data(rows[prefix + "inventory-before"])["Slots"]}
    after = {r["Slot"]["SlotId"]: r for r in data(rows[prefix + "inventory-after"])["Slots"]}
    columns = ["SlotId", "Kind", "BoardId", "Address", "Label", "ProductId", "ExemplarId", "Capacity", "OnHand", "Held", "Enabled", "HasUnknown"]
    checks[lane + "PhysicalBusinessColumnsEqual"] = len(before) == len(after) == 41 and all(all(a["Slot"][c] == after[k]["Slot"][c] for c in columns) for k, a in before.items())
    if lane == "Context": checks["ContextFullInventoryEqual"] = canonical(before) == canonical(after)

accounts = [a for key, row in context.items() if key.startswith("account-query-offset") for a in data(row)["Page"]["Accounts"]]
checks["Complete213DistinctAccounts"] = len(accounts) == len({r["UserId"] for r in accounts}) == 213
checks["AllFourRoles"] = {r["Role"] for r in accounts} == {0, 1, 2, 3}
spring = data(emulator["one-spring-green-pulse"])["Diagnostic"]["Pulses"][0]
locker = data(emulator["one-locker-green-pulse"])["Diagnostic"]["Pulses"][0]
checks["ExactlyTwoAcceptedDiagnostics"] = spring["Delivery"] == locker["Delivery"] == 0 and spring["Target"]["DurationMs"] == 5000 and locker["Target"]["DurationMs"] == 7500
counters = data(emulator["locker-timer-off"])["Counters"]
checks["OneDiagnosticEachNoWithdrawalCommands"] = len(counters) == 2 and all(r["DiagnosticCommands"] == 1 and r["ActuationCommands"] == 0 and r["ActuationTxBytes"] == 0 for r in counters)
live = data(emulator["locker-live-green-state"])["Indicator"]
off = data(emulator["locker-timer-off"])["Indicator"]
checks["LockerActualGreenThenOff"] = live["On"] and live["Rgba"] == 0x00FF00FF and 0 < live["RemainingMs"] <= 7500 and not off["On"] and off["RemainingMs"] == 0
checks["DiagnosticSyncConverged"] = data(emulator["normal-manual-sync3"])["Sync"]["PendingCount"] == data(emulator["normal-manual-sync3"])["Sync"]["ConflictCount"] == 0
result = {"Passed": all(checks.values()), "Checks": checks,
    "Scope": "Selected actual MCP service projections. Ledger4/sum3037 and41 physical business columns preserved. Emulator diagnostic revisions, BusyUntil and audited/outbox lease effects are expected and excluded from business-column equality; not whole-database byte identity.",
    "Emulator": {"Release": "work/integrations/emulator-v1.2.1/NekoPcbEmulator.App.exe", "Sha256": "6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477", "Spring": "Actual green5000ms TX plus correlated ACK/counter; no Spring On/Off state readback or native visible-light observation in delivery15.", "Locker": {"LiveReadback": live, "OffReadback": off}},
    "Inputs": [{"Path": p, "Sha256": hashlib.sha256((root / p).read_bytes()).hexdigest().upper()} for p in ["context01/mcp-transcript.json", "emulator01/mcp-transcript.json"]]}
(root / "business-and-emulator-comparison.json").write_text(json.dumps(result, indent=2, ensure_ascii=False), encoding="utf-8")
print(json.dumps({"Passed": result["Passed"], "Checks": len(checks), "Failed": [k for k, v in checks.items() if not v]}))
