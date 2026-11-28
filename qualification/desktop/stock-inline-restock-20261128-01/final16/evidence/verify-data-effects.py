"""Reconcile immutable SELECT-only exports. No database, credentials, application or provider is opened."""
import hashlib
import json
from pathlib import Path
root = Path(__file__).parent
def read(name): return json.loads((root / name).read_text(encoding="utf-8-sig"))
def digest(name): return hashlib.sha256((root / name).read_bytes()).hexdigest().upper()
checks = []
def check(name, value): checks.append({"Name": name, "Passed": bool(value)})
def rows(data, scope, table, key): return {row[key]: row for row in data[scope][table]}
def unchanged(name, before, after): check(name, before == after)
before = read("functional01/before-two-saves-external.json")
after = read("functional01/after-two-saves-external.json")
final = read("functional03/after-final-readonly09-external.json")
for table in ["AccountRow", "LedgerRow", "HoldRow", "PurchaseRow", "UnitRow", "AttemptRow", "ResolutionRow", "ProductRow"]:
    unchanged("Two saves preserve " + table, before["Local"][table], after["Local"][table])
    unchanged("Final readonly reopens preserve " + table, after["Local"][table], final["Local"][table])
old_moves = rows(before, "Local", "MovementRow", "MovementId")
new_moves = rows(after, "Local", "MovementRow", "MovementId")
check("All original movements preserved", all(new_moves.get(key) == value for key, value in old_moves.items()))
added_moves = [value for key, value in new_moves.items() if key not in old_moves]
check("Exactly two explicit replenishment movements", len(added_moves) == 2)
before_slots = rows(before, "Local", "SlotRow", "SlotId")
after_slots = rows(after, "Local", "SlotRow", "SlotId")
operator = next(row for row in before["Local"]["AccountRow"] if row["Username"] == "neko-op")
expected_notes = {"S1": "Delivery16 explicit Spring entry, one unit; retained stock fixture verification.", "A1": "Delivery16 explicit Locker entry, one exemplar; retained stock fixture verification."}
for movement in added_moves:
    slot = before_slots[movement["SlotId"]]; label = slot["Label"]
    check(label + " one unit/actual operator/product", label in expected_notes and movement["Delta"] == 1 and movement["ActorId"] == operator["UserId"] and operator["Role"] == 1 and movement["ProductId"] == slot["ProductId"])
    check(label + " automatic context plus exact optional note", movement["Reason"] == f"Replenish {label}: product {slot['ProductId']}, units 1. Observation: {expected_notes[label]}" and len(movement["Reason"]) <= 256)
    check(label + " one durable operation/effect key", movement["EffectKey"] == "replenish:" + movement["OperationId"] and sum(row["OperationId"] == movement["OperationId"] for row in added_moves) == 1)
check("Only intended physical positions changed", {row["SlotId"] for row in added_moves} == {row["SlotId"] for row in before_slots.values() if row["Label"] in expected_notes})
slot_deltas = []
for key, row in after_slots.items():
    old = before_slots[key]
    diff = {field: {"Before": old.get(field), "After": value} for field, value in row.items() if old.get(field) != value}
    if diff:
        slot_deltas.append({"SlotId": key, "Label": row["Label"], "Differences": diff})
        allowed = {"OnHand", "Revision"} | ({"ExemplarId"} if row["Label"] == "A1" else set())
        check(row["Label"] + " exact quantity/revision delta", row["Label"] in expected_notes and set(diff) == allowed and row["OnHand"] == old["OnHand"] + 1 and row["Revision"] == old["Revision"] + 1)
check("Only S1/A1 slot rows changed during commits", len(slot_deltas) == 2)
old_exemplars = rows(before, "Local", "ExemplarRow", "ExemplarId")
new_exemplars = rows(after, "Local", "ExemplarRow", "ExemplarId")
check("Existing exemplar history preserved", all(new_exemplars.get(key) == value for key, value in old_exemplars.items()))
added_exemplars = [value for key, value in new_exemplars.items() if key not in old_exemplars]
check("Exactly one named Locker exemplar/individual trait", len(added_exemplars) == 1 and added_exemplars[0]["Name"] == "Grik • reposição16" and added_exemplars[0]["Trait"] == "Delivery16 individual exemplar identity")
remote_moves = rows(after, "Remote", "DmpMovementRow", "MovementId")
for movement in added_moves:
    remote = remote_moves.get(movement["MovementId"], {})
    for field in ["SlotId", "Delta", "EffectKey", "OperationId", "ProductId", "ExemplarId", "ActorId", "Reason"]:
        check(before_slots[movement["SlotId"]]["Label"] + " SQL movement " + field, (remote.get(field) or "") == (movement.get(field) or ""))
    audit = [row for row in after["Local"]["AuditRow"] if row["OperationId"] == movement["OperationId"] and row["Kind"] == "Replenish"]
    check(before_slots[movement["SlotId"]]["Label"] + " persisted operator audit", len(audit) == 1 and audit[0]["ActorId"] == operator["UserId"] and audit[0]["ActorRole"] == 1 and audit[0]["Reason"] == movement["Reason"])
for table in ["MovementRow", "ExemplarRow", "OperationRow"]:
    unchanged("Final readonly reopens add no " + table, after["Local"][table], final["Local"][table])
def receipts(data, expected, name):
    remote = rows(data, "Remote", "DmpInbox", "EventId")
    fields = ["EventId", "TransactionId", "StreamId", "StreamVersion", "EventType", "PayloadHash"]
    bad = [row["EventId"] for row in data["Local"]["OutboxRow"] if row["EventId"] not in remote or any(row[field] != remote[row["EventId"]][field] for field in fields)]
    check(name, len(data["Local"]["OutboxRow"]) == len(remote) == expected and not bad)
receipts(before, 96, "Before saves96/96 exact receipts")
receipts(after, 98, "After saves98/98 exact receipts")
receipts(final, 102, "Final f5 closed102/102 exact receipts")
old_events = rows(after, "Local", "OutboxRow", "EventId")
extra_events = [row for row in final["Local"]["OutboxRow"] if row["EventId"] not in old_events]
check("Readonly reopens only four conservative deadline events", len(extra_events) == 4 and all(row["EventType"] == "ConservativeReuseDeadline" for row in extra_events))
old_audit = rows(after, "Local", "AuditRow", "AuditId")
extra_audit = [row for row in final["Local"]["AuditRow"] if row["AuditId"] not in old_audit]
check("Readonly reopens only two system Recover audits", len(extra_audit) == 2 and all(row["Kind"] == "Recover" and row["ActorRole"] == -1 for row in extra_audit))
readonly_slot_deltas = []
final_slots = rows(final, "Local", "SlotRow", "SlotId")
for key, row in final_slots.items():
    old = after_slots[key]; diff = {field: {"Before": old.get(field), "After": value} for field, value in row.items() if old.get(field) != value}
    if diff:
        readonly_slot_deltas.append({"Label": row["Label"], "Differences": diff})
        check(row["Label"] + " readonly metadata only", row["Label"] in ["S2", "S3"] and set(diff) == {"Revision", "BusyUntilUtc"} and row["Revision"] == old["Revision"] + 2)
check("Readonly slot deltas only S2/S3", len(readonly_slot_deltas) == 2)
check("Final f5 accounts/ledger/movements unchanged except two entries", len(final["Local"]["AccountRow"]) == 6 and len(final["Local"]["LedgerRow"]) == 7 and sum(row["Amount"] for row in final["Local"]["LedgerRow"]) == 966 and len(final["Local"]["MovementRow"]) == 9)
e_before = read("before-e313-readonly-external.json"); e_after = read("after-e313-readonly-external.json")
def canonical(value): return json.dumps(value, sort_keys=True, separators=(",", ":"), ensure_ascii=False)
for scope in ["Local", "Remote"]:
    for table in e_before[scope]:
        check("e313 unchanged " + scope + "." + table, sorted(map(canonical, e_before[scope][table])) == sorted(map(canonical, e_after[scope][table])))
receipts(e_after, 342, "e313342/342 exact receipts")
check("e313213accounts/4ledger3037/16movements", len(e_after["Local"]["AccountRow"]) == 213 and len(e_after["Local"]["LedgerRow"]) == 4 and sum(row["Amount"] for row in e_after["Local"]["LedgerRow"]) == 3037 and len(e_after["Local"]["MovementRow"]) == 16)
result = {"Passed": all(row["Passed"] for row in checks), "Scope": "Selected exported ACE/SQL columns, not entire files/tables. Exactly two owner stock entries on candidate06; later consumer08/09/final16 reads/cancels do not replay them. Existing normal f5 deadline recovery is declared separately. e313 has no exported data delta.", "Checks": checks, "DeclaredStockMovements": added_moves, "NewExemplar": added_exemplars, "CommitSlotDeltas": slot_deltas, "ReadonlySlotMetadataDeltas": readonly_slot_deltas, "ReadonlyConservativeEvents": extra_events, "ReadonlyRecoverAudit": extra_audit, "Bindings": [{"Path": name, "Sha256": digest(name)} for name in ["functional01/before-two-saves-external.json", "functional01/after-two-saves-external.json", "functional03/after-final-readonly09-external.json", "before-e313-readonly-external.json", "after-e313-readonly-external.json"]]}
(root / "declared-effects-and-provider-preservation.json").write_text(json.dumps(result, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(json.dumps({"Passed": result["Passed"], "Checks": len(checks), "Failed": [row["Name"] for row in checks if not row["Passed"]]}))
raise SystemExit(0 if result["Passed"] else 1)
