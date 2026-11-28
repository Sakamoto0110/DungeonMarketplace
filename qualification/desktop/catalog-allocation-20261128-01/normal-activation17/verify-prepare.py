"""Analyze two closed normal SELECT exports; never opens a provider."""
import collections
import hashlib
import json
import pathlib

ROOT = pathlib.Path(r"C:\Users\Nekovih\dev\DungeonMarketplace")
WAVE = ROOT / "qualification/desktop/catalog-allocation-20261128-01"
PHASE = WAVE / "normal-activation17"
PRIVATE = WAVE / "normal-observer17/private-exports"

def read(path): return json.loads(path.read_text(encoding="utf-8-sig"))
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest().upper()
def canonical(rows): return sorted(json.dumps(row, sort_keys=True, separators=(",", ":")) for row in rows)
def write(name, value): (PHASE / name).write_text(json.dumps(value, indent=2) + "\n")
checks = []
def check(id, passed, actual=None):
    checks.append({"Id": id, "Passed": bool(passed), "Actual": actual})
    if not passed:
        write("prepare-comparison.json", {"Passed": False, "Checks": checks, "Action": "Stop; preserve committed state; no automatic repair or retry"})
        raise AssertionError(id)

before = read(PRIVATE / "before-activation01.json")
after = read(PRIVATE / "after-activation01.json")
prepared = read(PRIVATE / "feature-activation01.json")
budget = read(WAVE / "normal-preflight17/activation-effect-budget.json")
check("one-explicit-prepare-succeeded-initialized3", prepared["Passed"] and not prepared["Preparation"]["AlreadyActive"] and prepared["Preparation"]["InitializedOffers"] == 3)
check("same-known-terminal-database", (before["TerminalId"], before["DatabaseName"]) == (after["TerminalId"], after["DatabaseName"]))
check("both-complete-selected-exports", before["Passed"] and after["Passed"] and all(isinstance(rows, list) for s in [before, after] for side in ["Local", "Remote"] for rows in s[side].values()))
local_changes = {"SchemaRow", "SlotRow", "SlotOfferRow", "CurrentFreshFeatureRow", "AuditRow", "OperationRow", "OutboxRow"}
remote_changes = {"DmpSchema", "DmpCurrentFreshFeature"}
for side, changes in [("Local", local_changes), ("Remote", remote_changes)]:
    check(side + "-selected-table-set-preserved", set(before[side]) == set(after[side]))
    for table in before[side]:
        if table not in changes:
            check("full-selected-" + table + "-unchanged", canonical(before[side][table]) == canonical(after[side][table]), len(after[side][table]))

slot_before = {row["SlotId"]: row for row in before["Local"]["SlotRow"]}
slot_after = {row["SlotId"]: row for row in after["Local"]["SlotRow"]}
check("all28-slot-identities-retained", len(slot_before) == len(slot_after) == 28 and set(slot_before) == set(slot_after))
offers = {row["SlotId"]: row for row in after["Local"]["SlotOfferRow"]}
check("exact-three-new-offers", not before["Local"]["SlotOfferRow"] and len(offers) == 3)
expected_ids = {row["SlotId"] for row in budget["AllocatedPriceSourcesAndExpectedOffers"]}
check("offer-identities-match-allocated-three", set(offers) == expected_ids)
for id, row in slot_before.items():
    expected = row.copy()
    if id in expected_ids: expected["Revision"] += 1
    check("slot-revision-only-" + row["Label"], slot_after[id] == expected)
for expected in budget["AllocatedPriceSourcesAndExpectedOffers"]:
    row = offers[expected["SlotId"]]
    check("offer-price-product-revision-" + expected["Position"], row == {"SlotId": expected["SlotId"], "ProductId": expected["ProductId"], "UnitPrice": expected["ExpectedOfferUnitPrice"], "Revision": 1})

for side, table, digest in [("Local", "SchemaRow", prepared["Preparation"]["AccessDigest"]), ("Remote", "DmpSchema", prepared["Preparation"]["SqlDigest"])]:
    expected = [row.copy() for row in before[side][table]]
    check(side + "-one-schema-marker", len(expected) == 1)
    expected[0]["SchemaHash"] = digest
    check(side + "-schema-only-known-hash-cas", after[side][table] == expected)

additions = {}
for table, key, count in [("AuditRow", "AuditId", 1), ("OperationRow", "OperationKey", 1), ("OutboxRow", "EventId", 4)]:
    old = {row[key]: row for row in before["Local"][table]}
    new = {row[key]: row for row in after["Local"][table]}
    check(table + "-all-old-keyed-rows-unchanged", all(new.get(id) == row for id, row in old.items()))
    extra = [row for id, row in new.items() if id not in old]
    check(table + "-exact-addition-count", len(extra) == count and len(new) == len(old) + count)
    additions[table] = extra
operation = "4470aa28-d1a0-4b20-a849-33d857ebbd84"
check("one-fixed-feature-operation", additions["OperationRow"] == [{"OperationKey": "feature:PositionOffers.v1", "ResultId": operation, "Kind": "PositionOffersActivation"}])
check("activation-audit-only", additions["AuditRow"][0]["Kind"] == "PositionOffersActivation" and additions["AuditRow"][0]["OperationId"] == operation)
events = additions["OutboxRow"]
check("four-event-types-exact", collections.Counter(row["EventType"] for row in events) == {"PositionPriceInitialized": 3, "PositionOffersActivated": 1})
check("single-activation-transaction-operation", len({row["TransactionId"] for row in events}) == 1 and {row["OperationId"] for row in events} == {operation})
for expected in budget["AllocatedPriceSourcesAndExpectedOffers"]:
    selected = [row for row in events if row["StreamId"] == expected["ExpectedStreamId"]]
    check("expected-slot-stream-version-" + expected["Position"], len(selected) == 1 and selected[0]["StreamVersion"] == expected["ExpectedNextStreamVersion"] and selected[0]["EventType"] == "PositionPriceInitialized")
feature_event = [row for row in events if row["EventType"] == "PositionOffersActivated"]
check("feature-event-stream1", len(feature_event) == 1 and feature_event[0]["StreamId"] == "feature:" + operation and feature_event[0]["StreamVersion"] == 1)
check("123local-119prior-receipts-no-projection", len(after["Local"]["OutboxRow"]) == 123 and len(after["Remote"]["DmpInbox"]) == 119 and not after["Remote"]["DmpSlotOfferRow"])
check("local-remote-marker-one-added", not before["Local"]["CurrentFreshFeatureRow"] and len(after["Local"]["CurrentFreshFeatureRow"]) == 1 and not before["Remote"]["DmpCurrentFreshFeature"] and len(after["Remote"]["DmpCurrentFreshFeature"]) == 1)
check("ledger6-sum10600-purchases2-units4-movements9", len(after["Local"]["LedgerRow"]) == 6 and sum(row["Amount"] for row in after["Local"]["LedgerRow"]) == 10600 and len(after["Local"]["PurchaseRow"]) == 2 and len(after["Local"]["UnitRow"]) == 4 and len(after["Local"]["MovementRow"]) == 9)

baseline = read(ROOT / "qualification/coordination/catalog-allocation-20261128-01/prepared-baseline-before17-qa.json")
normal = pathlib.Path(baseline["Root"])
backup = pathlib.Path(prepared["Preparation"]["BackupDirectory"])
check("protected-feature-backup-created-under-normal", backup.is_dir() and backup.parent == normal / "feature-preparation")
backup_manifest = read(backup / "preflight.json")
check("feature-backup-terminal-database-bound", (backup_manifest["TerminalId"], backup_manifest["DatabaseName"]) == (before["TerminalId"], before["DatabaseName"]))
backup_files = []
for row in baseline["Files"]:
    name = row["Path"]
    check("original-private-backup-" + name, sha(pathlib.Path(baseline["PrivateBackupRoot"]) / name) == row["Sha256"])
    if name != "marketplace.accdb": check("unchanged-normal-file-" + name, sha(normal / name) == row["Sha256"])
    if (backup / name).is_file():
        matched = sha(backup / name) == row["Sha256"]
        check("new-feature-backup-matches-before-" + name, matched)
        backup_files.append({"Name": name, "Sha256": sha(backup / name)})
check("paired-backup-three-files", {row["Name"] for row in backup_files} == {"marketplace.accdb", "fresh-demo.dpapi", "identity.dpapi"})
write("prepare-comparison.json", {"Passed": True, "Checks": checks, "ExpectedBudget": str(WAVE / "normal-preflight17/activation-effect-budget.json"), "PrivateBefore": {"Path": str(PRIVATE / "before-activation01.json"), "Sha256": sha(PRIVATE / "before-activation01.json")}, "PrivateAfter": {"Path": str(PRIVATE / "after-activation01.json"), "Sha256": sha(PRIVATE / "after-activation01.json")}, "NewEvents": events, "NewAudit": additions["AuditRow"], "NewOperation": additions["OperationRow"], "ProtectedFeatureBackup": {"Directory": str(backup), "Files": backup_files, "ManifestSha256": sha(backup / "preflight.json")}, "Scope": "Full keyed selected-row comparison; no additional provider execution. Normal app/recovery/sync not started. Private data remains private."})
print(json.dumps({"Passed": True, "Checks": len(checks), "LocalEvents": 123, "RemoteReceipts": 119, "Offers": 3, "Audit": len(after["Local"]["AuditRow"]), "Operations": len(after["Local"]["OperationRow"]), "NewEventIds": [row["EventId"] for row in events], "PrivateAfterSha256": sha(PRIVATE / "after-activation01.json")}))
