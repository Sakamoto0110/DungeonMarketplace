"""Compare existing SELECT-only exports; never connect to a provider or change data."""
import json
from pathlib import Path

root = Path(__file__).parent
before = json.loads((root / "before-display-fix-external.json").read_text(encoding="utf-8-sig"))
after = json.loads((root / "after-display-fix-external.json").read_text(encoding="utf-8-sig"))
checks = []
def check(name, value):
    checks.append({"Name": name, "Passed": bool(value)})

business = ["AccountRow", "LedgerRow", "HoldRow", "PurchaseRow", "UnitRow", "AttemptRow", "MovementRow", "ResolutionRow", "ProductRow", "ExemplarRow"]
check("Same terminal and database", before["TerminalId"] == after["TerminalId"] and before["DatabaseName"] == after["DatabaseName"])
for table in business + ["OperationRow"]:
    check("Unchanged local " + table, before["Local"][table] == after["Local"][table])
for table in before["Remote"]:
    if table not in ["DmpInbox", "DmpSlotRow", "DmpAuditRow"]:
        check("Unchanged remote " + table, before["Remote"][table] == after["Remote"][table])

slot_changes = []
expected_slots = {"0aa4dcd4-21bc-4338-a349-4a7ba4ed78cd", "a0712b0c-ab3f-4e55-bea8-310c4085aaea"}
for scope, table in [("Local", "SlotRow"), ("Remote", "DmpSlotRow")]:
    old = {row["SlotId"]: row for row in before[scope][table]}
    new = {row["SlotId"]: row for row in after[scope][table]}
    check(scope + " slot identities unchanged", old.keys() == new.keys())
    changed = set()
    for key, row in new.items():
        differences = {field: {"Before": old[key].get(field), "After": value} for field, value in row.items() if old[key].get(field) != value}
        if differences:
            changed.add(key)
            slot_changes.append({"Scope": scope, "SlotId": key, "Label": row["Label"], "Differences": differences})
            check(scope + " " + row["Label"] + " metadata-only recovery", set(differences) == {"Revision", "BusyUntilUtc"} and row["Revision"] == old[key]["Revision"] + 1)
    check(scope + " only S2/S3 metadata changed", changed == expected_slots)

added = {}
for scope, table, key, expected_count in [("Local", "OutboxRow", "EventId", 2), ("Local", "AuditRow", "AuditId", 1), ("Remote", "DmpInbox", "EventId", 2), ("Remote", "DmpAuditRow", "AuditId", 1)]:
    old = {row[key]: row for row in before[scope][table]}
    new = {row[key]: row for row in after[scope][table]}
    check(scope + " " + table + " prior records unchanged", all(new.get(k) == v for k, v in old.items()))
    extra = [v for k, v in new.items() if k not in old]
    added[scope + "." + table] = extra
    check(scope + " " + table + " declared additions only", len(extra) == expected_count)

new_events = added["Local.OutboxRow"]
check("Two conservative recovery events", all(row["EventType"] == "ConservativeReuseDeadline" and row["StreamId"].removeprefix("slot:") in expected_slots and row["State"] == 2 for row in new_events))
check("One system Recover audit", all(row["Kind"] == "Recover" and row["ActorRole"] == -1 and row["Reason"] == "System transaction" for row in added["Local.AuditRow"]))
receipts = {row["EventId"]: row for row in after["Remote"]["DmpInbox"]}
fields = ["EventId", "TransactionId", "StreamId", "StreamVersion", "EventType", "PayloadHash"]
bad = [row["EventId"] for row in after["Local"]["OutboxRow"] if row["EventId"] not in receipts or any(row[f] != receipts[row["EventId"]][f] for f in fields)]
check("88 local events and 88 exact SQL receipts", len(after["Local"]["OutboxRow"]) == len(receipts) == 88 and not bad)
ledger = after["Local"]["LedgerRow"]
check("Six accounts and seven ledger entries", len(after["Local"]["AccountRow"]) == 6 and len(ledger) == 7)
amount_key = "Amount" if "Amount" in ledger[0] else "AmountCredits"
ledger_sum = sum(row[amount_key] for row in ledger)
check("Ledger sum remains 966", ledger_sum == 966)
result = {"Passed": all(x["Passed"] for x in checks), "Scope": "Supplemental declared-lifecycle comparison; original strict whole-export FAIL is retained unchanged. Normal app startup recovery changed only S2/S3 deadline/revision plus two ConservativeReuseDeadline events and one system Recover audit; no financial, inventory quantity, or withdrawal changes.", "Checks": checks, "SlotChanges": slot_changes, "Added": added, "BusinessSetsUnchanged": business, "ReceiptMismatches": bad, "AccountCount": 6, "LedgerCount": len(ledger), "LedgerSum": ledger_sum, "LocalEvents": len(after["Local"]["OutboxRow"]), "ExactSqlReceipts": len(receipts)}
(root / "declared-lifecycle-and-business-parity.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"Passed": result["Passed"], "Checks": len(checks), "Failed": [x["Name"] for x in checks if not x["Passed"]]}))
raise SystemExit(0 if result["Passed"] else 1)
