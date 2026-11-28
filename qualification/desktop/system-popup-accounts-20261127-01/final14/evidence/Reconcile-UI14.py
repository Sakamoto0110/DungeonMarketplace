from pathlib import Path
import hashlib
import json

folder = Path(__file__).resolve().parent
before_file = folder / "before-ui14-external.json"
after_file = folder / "after-ui14-accounts-supplement02.json"
before = json.loads(before_file.read_text(encoding="utf-8-sig"))
after = json.loads(after_file.read_text(encoding="utf-8-sig"))
expected = {"popup-created-default": (1, 1000), "popup-created-zero": (0, 0), "popup-created-super": (3, 37)}
old_accounts = {row["UserId"]: row for row in before["Local"]["AccountRow"]}
new_accounts = {row["UserId"]: row for row in after["Local"]["AccountRow"]}
added_accounts = [row for key, row in new_accounts.items() if key not in old_accounts]
old_ledger = {row["EntryId"]: row for row in before["Local"]["LedgerRow"]}
new_ledger = {row["EntryId"]: row for row in after["Local"]["LedgerRow"]}
added_ledger = [row for key, row in new_ledger.items() if key not in old_ledger]
checks = {
    "Accounts209To212": len(old_accounts) == 209 and len(new_accounts) == 212,
    "OnlyExpectedNewAccounts": {row["Username"] for row in added_accounts} == set(expected),
    "ExistingAccountColumnsUnchanged": all(new_accounts[key] == row for key, row in old_accounts.items()),
    "ExistingLedgerExportedColumnsUnchanged": all(all(new_ledger[key][column] == value for column, value in row.items()) for key, row in old_ledger.items()),
    "TwoPositiveInitialEntries": len(added_ledger) == 2 and sorted(int(row["Amount"]) for row in added_ledger) == [37, 1000] and all(row["Kind"] == "InitialCredit" for row in added_ledger),
}
actors = {row["Username"]: row["UserId"] for row in before["Local"]["AccountRow"]}
effects = []
for account in added_accounts:
    role, amount = expected[account["Username"]]
    entries = [row for row in added_ledger if row["UserId"] == account["UserId"]]
    audits = [row for row in after["Local"]["AuditRow"] if row["Kind"] == "CreateAccount" and row["SubjectId"] == account["UserId"]]
    checks["RoleAmount-" + account["Username"]] = account["Role"] == role and sum(int(row["Amount"]) for row in entries) == amount and len(entries) == (1 if amount else 0)
    checks["OneAudit-" + account["Username"]] = len(audits) == 1
    if not audits:
        continue
    audit = audits[0]
    actor = actors["neko-su" if role == 3 else "neko-adm"]
    events = [row for row in after["Local"]["OutboxRow"] if row["OperationId"] == audit["OperationId"]]
    checks["AtomicActor-" + account["Username"]] = audit["ActorId"] == actor and audit["ActorRole"] == (3 if role == 3 else 2) and len(events) == (2 if amount else 1) and len({row["TransactionId"] for row in events}) == 1 and all(row["ActorId"] == actor and row["OperationId"] == audit["OperationId"] for row in entries)
    effects.append({"UserId": account["UserId"], "Username": account["Username"], "Role": role, "InitialCredits": amount, "ActorId": actor, "ActorRole": audit["ActorRole"], "OperationId": audit["OperationId"], "LedgerEntries": len(entries), "Events": len(events), "Transactions": sorted({row["TransactionId"] for row in events})})

unaffected = []
canonical = lambda rows: sorted(json.dumps(row, sort_keys=True, separators=(",", ":")) for row in rows)
for table in ["SlotRow", "HoldRow", "PurchaseRow", "UnitRow", "AttemptRow", "MovementRow", "ResolutionRow", "ProductRow", "ExemplarRow"]:
    equal = canonical(before["Local"][table]) == canonical(after["Local"][table])
    checks["Unchanged-" + table] = equal
    unaffected.append({"Table": table, "Equal": equal, "Rows": len(after["Local"][table])})

receipts = {row["EventId"]: row for row in after["Remote"]["DmpInbox"]}
failures = []
for event in after["Local"]["OutboxRow"]:
    receipt = receipts.get(event["EventId"])
    if not receipt or event["State"] != 2 or any(event[key] != receipt[key] for key in ["TransactionId", "StreamId", "StreamVersion", "EventType", "PayloadHash"]):
        failures.append(event["EventId"])
checks["ExactSqlReceipts"] = len(receipts) == len(after["Local"]["OutboxRow"]) and not failures
remote_accounts = {row["UserId"]: row for row in after["Remote"]["DmpAccountProjectionRow"]}
remote_ledger = {row["EntryId"]: row for row in after["Remote"]["DmpLedgerRow"]}
remote_audits = {row["AuditId"]: row for row in after["Remote"]["DmpAuditRow"]}
checks["SqlAccountIdentities"] = len(remote_accounts) == 212 and all(all(remote_accounts[key][column] == row[column] for column in ["UserId", "PersonalName", "Username", "Role", "Enabled", "CreatedUtc"]) for key, row in new_accounts.items())
checks["SqlLedgerIdentities"] = len(remote_ledger) == len(new_ledger) and all(all(remote_ledger[key][column] == row[column] for column in ["EntryId", "UserId", "Amount", "Kind", "EffectKey", "ActorId", "OperationId"]) for key, row in new_ledger.items())
checks["SqlAuditIdentities"] = all(row["AuditId"] in remote_audits and all(remote_audits[row["AuditId"]][column] == row[column] for column in ["Kind", "ActorId", "ActorRole", "OperationId", "Reason", "SubjectId"]) for row in after["Local"]["AuditRow"])
result = {"Passed": all(checks.values()), "Scope": "Expected authorized UI effects and selected exported projections, not whole-database byte equality. Setup precedes the baseline. Ledger ActorId comes from the final read-only supplement; prior exported columns remain the comparison basis for the old Welcome row.", "Checks": checks, "Effects": effects, "UnaffectedSets": unaffected, "LocalEvents": len(after["Local"]["OutboxRow"]), "SqlReceipts": len(receipts), "ReceiptFailures": failures, "LedgerBefore": len(old_ledger), "LedgerAfter": len(new_ledger), "Snapshots": [{"Path": path.name, "Sha256": hashlib.sha256(path.read_bytes()).hexdigest().upper()} for path in [before_file, after_file]]}
(folder / "expected-ui14-effects-and-sql.json").write_text(json.dumps(result, indent=2), encoding="utf-8")
print(json.dumps({"Passed": result["Passed"], "Checks": len(checks), "LocalEvents": result["LocalEvents"], "SqlReceipts": result["SqlReceipts"], "Effects": effects, "Failed": [key for key, passed in checks.items() if not passed]}))
