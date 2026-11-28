"""Read-only verification and additive artifact packaging. Never opens a provider."""
import datetime
import hashlib
import json
import pathlib
import xml.etree.ElementTree as ET
import zipfile

ROOT = pathlib.Path(r"C:\Users\Nekovih\dev\DungeonMarketplace")
WAVE = ROOT / "qualification/desktop/catalog-allocation-20261128-01"
OWNER = WAVE / "owner17"
FINAL = WAVE / "final17"
APP = ROOT / "work/desktop-publish/fresh-demo-delivery-20261128-17"
TOOLS = ROOT / "work/desktop-publish/fresh-demo-tools-20261128-17-final"
FEATURE = ROOT / "work/desktop-publish/fresh-demo-feature-tools-20261128-17-final"

def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def sha(path):
    return hashlib.sha256(path.read_bytes()).hexdigest().upper()

def write(name, data):
    (FINAL / name).write_text(json.dumps(data, ensure_ascii=False, indent=2) + "\n", encoding="utf-8")

def manifest(base, files=None):
    return [{"Path": p.relative_to(base).as_posix(), "Bytes": p.stat().st_size, "Sha256": sha(p)}
            for p in sorted(files or [p for p in base.rglob("*") if p.is_file()])]

def canon(rows):
    assert isinstance(rows, list), "Provider export must contain successful row arrays."
    return sorted(json.dumps(row, sort_keys=True, separators=(",", ":")) for row in rows)

before = read(OWNER / "closed-after-same-purchase-replay01.json")
after = read(OWNER / "closed-final-readonly01.json")
checks = []
def check(id, passed, actual=None):
    checks.append({"Id": id, "Passed": bool(passed), "Actual": actual})
    if not passed:
        raise AssertionError(id)

check("same-terminal-and-database", (before["TerminalId"], before["DatabaseName"]) == (after["TerminalId"], after["DatabaseName"]))
local_business = ["AccountRow", "LedgerRow", "HoldRow", "PurchaseRow", "UnitRow", "AttemptRow", "MovementRow", "ResolutionRow", "ProductRow", "ExemplarRow", "PriceRow", "EvidenceRow", "SlotOfferRow", "CurrentFreshFeatureRow", "SchemaRow"]
remote_business = ["DmpLedgerRow", "DmpMovementRow", "DmpPurchaseRow", "DmpUnitRow", "DmpHoldRow", "DmpAccountProjectionRow", "DmpProductRow", "DmpCatalogMaster", "DmpExemplarRow", "DmpSchema", "DmpSlotOfferRow", "DmpCurrentFreshFeature"]
for side, tables in [("Local", local_business), ("Remote", remote_business)]:
    for table in tables:
        check("readonly-preserves-" + table, canon(before[side][table]) == canon(after[side][table]), len(after[side][table]))
new_events = [r for r in after["Local"]["OutboxRow"] if r["EventId"] not in {r["EventId"] for r in before["Local"]["OutboxRow"]}]
check("only-one-normal-recovery-event", len(new_events) == 1 and all(r["EventType"] == "ConservativeReuseDeadline" for r in new_events), [{k: r[k] for k in ["EventId", "EventType", "StreamId", "StreamVersion"]} for r in new_events])
receipt_fields = ["EventId", "TransactionId", "StreamId", "StreamVersion", "PayloadHash", "EventType"]
receipts = {r["EventId"]: r for r in after["Remote"]["DmpInbox"]}
check("all72-exact-receipts", len(after["Local"]["OutboxRow"]) == len(receipts) == 72 and all(all(str(r[k]).lower() == str(receipts[r["EventId"]][k]).lower() for k in receipt_fields) and receipts[r["EventId"]]["TerminalId"] == after["TerminalId"] for r in after["Local"]["OutboxRow"]))
check("ledger5-sum800-purchases2-movements7", len(after["Local"]["LedgerRow"]) == 5 and sum(r["Amount"] for r in after["Local"]["LedgerRow"]) == 800 and len(after["Local"]["PurchaseRow"]) == 2 and len(after["Local"]["MovementRow"]) == 7)
keys = read(OWNER / "protected-before-activation01.json")
for row in keys:
    check("protected-" + pathlib.Path(row["Path"]).name, sha(pathlib.Path(row["Path"])) == row["Hash"])
transcript = read(OWNER / "final-readonly01/03-guard-name-resume-transcript.json")
check("actual-final-readonly-sdk32-complete", transcript["Passed"] and transcript["Complete"] and len(transcript["Calls"]) == 32 and len(transcript["Tools"]) == 25)
data = {row["Id"]: row["Result"]["structuredContent"]["data"] for row in transcript["Calls"] if "Result" in row}
snapshot = data["final-descriptors-snapshot"]
for row in snapshot["ManagedAssemblies"]:
    check("loaded-" + pathlib.Path(row["Path"]).name, sha(pathlib.Path(row["Path"])) == row["Sha256"])
cleanup = read(OWNER / "final-readonly01/application-cleanup.json")
check("cleanup-zero-workers-providers-scroll-registrations", cleanup["CleanupCompletedBeforeWatchdogShutdown"] and all(cleanup[k] == 0 for k in ["PendingWorkers", "OpenProviderSessions", "ScrollChromeRegistrations"]))
close = read(OWNER / "final-readonly01/launcher-ownership.json")
check("normal-close0-no-family", close["InitialExitCode"] == 0 and close["FamilyClosed"] and not close["RemainingExactFamily"])
check("lease-removed", not (OWNER / "final-readonly01/bridge.dpapi").exists())

traffic = read(OWNER / "offline01/serial-lifecycle.json")
tx = [r for r in traffic if r["Traffic"]["Purpose"] == "Actuation" and r["Traffic"]["Direction"] == "TX"]
rx = [r for r in traffic if r["Traffic"]["Purpose"] == "Actuation" and r["Traffic"]["Direction"] == "RX"]
attempts = {r["AttemptId"]: r for r in after["Local"]["AttemptRow"]}
gaps = [(datetime.datetime.fromisoformat(b["Traffic"]["Utc"]) - datetime.datetime.fromisoformat(a["Traffic"]["Utc"])).total_seconds() for a, b in zip(tx, tx[1:])]
check("offline3-unique-release-tx-ack5000", len(tx) == len(rx) == 3 and len({r["Traffic"]["AttemptId"] for r in tx}) == 3 and all(bytes.fromhex(r["Traffic"]["Hex"]).decode() == "LIGHT[1] 0x00FF00FF true 5000;" and not r["OnDispatcher"] for r in tx) and all(bytes.fromhex(r["Traffic"]["Hex"]).decode() == "OK;\r\n" and r["Traffic"]["AttemptId"] in attempts for r in rx) and min(gaps) >= 5, {"GapsSeconds": gaps, "AttemptIds": [r["Traffic"]["AttemptId"] for r in tx], "NativeLedObservation": False})
emulator = ROOT / "work/integrations/emulator-v1.2.1/NekoPcbEmulator.App.exe"
check("verified-release-emulator", sha(emulator) == "6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477")
write("preservation-and-runtime-verification.json", {"Passed": True, "Checks": checks, "Scope": "Read-only export/artifact analysis. Final session permitted no business writes; one declared normal recovery event."})

# Ten independently answerable read-only snapshot questions; no external LLM score claim.
history = data["persisted-history-for-evaluation"]["Page"]["Entries"]
accounts = data["persisted-all-account-roles"]["Page"]["Accounts"]
inventory = data["persisted-inventory-for-evaluation"]["Slots"]
by_position = {r["Slot"]["Label"]: r for r in inventory}
withdrawals = [r["Withdrawal"] for r in history if r["Kind"] == "Withdrawal"]
three = next(r for r in withdrawals if r["Quantity"] == 3)
evaluations = [
    ("What is position-customer's posted and held balance?", "800 posted; 0 held", next((r["Wallet"]["PostedCredits"], r["Wallet"]["HeldCredits"]) for r in accounts if r["Username"] == "position-customer") == (800, 0), "persisted-all-account-roles"),
    ("How many real Charge ledger rows exist, and what is their combined debit?", "4 rows; 200 credits", len([r for r in history if r["Kind"] == "Charge"]) == 4 and sum(r["Amount"] for r in history if r["Kind"] == "Charge") == -200, "persisted-history-for-evaluation"),
    ("Which position and quantity belong to the 150-credit purchase?", "S2; 3 units", (three["Position"], three["AuthorizedCredits"], three["Quantity"]) == ("S2", 150, 3), "persisted-history-for-evaluation"),
    ("What are the original unit indices and prices of that three-unit purchase?", "1,2,3; each 50 credits", [r["Index"] for r in three["Units"]] == [1, 2, 3] and all(r["OriginalUnitPrice"] == 50 for r in three["Units"]), "persisted-history-for-evaluation"),
    ("Does the withdrawal summary add a second ledger debit?", "No; both Withdrawal summary Amount values are 0", len(withdrawals) == 2 and all(r["Amount"] == 0 for r in history if r["Kind"] == "Withdrawal"), "persisted-history-for-evaluation"),
    ("What are S2's physical offer price, legacy product price, and current stock?", "50; 0; 0", (by_position["S2"]["Slot"]["UnitPriceCredits"], by_position["S2"]["ProductPriceCredits"], by_position["S2"]["Slot"]["OnHand"]) == (50, 0, 0), "persisted-inventory-for-evaluation"),
    ("Which product, price and stock are configured on A1?", "Ball bearings (bag of 1,000); 80 credits; 1", (by_position["A1"]["Product"], by_position["A1"]["Slot"]["UnitPriceCredits"], by_position["A1"]["Slot"]["OnHand"]) == ("Ball bearings (bag of 1,000)", 80, 1), "persisted-inventory-for-evaluation"),
    ("Which product and price remain on S3 after replacement?", "Ball bearings (bag of 1,000); 65 credits", (by_position["S3"]["Product"], by_position["S3"]["Slot"]["UnitPriceCredits"]) == ("Ball bearings (bag of 1,000)", 65), "persisted-inventory-for-evaluation"),
    ("Which registered page names implement Allocation and API, and which guards protect them?", "StaffAllocationPage/Allocation and StaffCatalogApiPage/CatalogApi; RequireRoleGuard", all(any(r["Page"] == page and r["Name"] == name and r["Guard"] == "RequireRoleGuard" for r in snapshot["Routes"]) for page, name in [("StaffAllocationPage", "Allocation"), ("StaffCatalogApiPage", "CatalogApi")]), "final-descriptors-snapshot"),
    ("Did activated local readiness perform a remote readiness query, and is Idle still 300 seconds?", "0 remote readiness queries; Idle 300 seconds", snapshot["PositionPriceFeature"]["RemoteReadinessChecks"] == 0 and any(r["Page"] == "IdlePage" and r["IdleTimeoutSeconds"] == 300 for r in snapshot["Routes"]), "final-descriptors-snapshot"),
]
root = ET.Element("evaluations")
answers = []
for i, (question, answer, passed, source) in enumerate(evaluations, 1):
    e = ET.SubElement(root, "evaluation")
    ET.SubElement(e, "question").text = question
    ET.SubElement(e, "answer").text = answer
    answers.append({"Id": f"E{i:02}", "Passed": bool(passed), "GoldAnswer": answer, "ActualSdkCall": source})
assert all(r["Passed"] for r in answers)
ET.indent(root)
ET.ElementTree(root).write(FINAL / "evaluations.xml", encoding="utf-8", xml_declaration=True)
write("evaluation-snapshot.json", {"ToolSchema": transcript["Tools"], "Data": {id: data[id] for id in ["persisted-history-for-evaluation", "persisted-all-account-roles", "persisted-inventory-for-evaluation", "final-descriptors-snapshot"]}})
write("evaluation-verification.json", {"Passed": True, "Answers": answers, "Scope": "Ten read-only self-check questions against actual final SDK responses, independently answerable from saved data. Not a blind external LLM benchmark."})

base = read(ROOT / "qualification/desktop/stock-inline-restock-20261128-01/final16b/source-manifest.json")
paths = {ROOT / row["Path"] for row in base if (ROOT / row["Path"]).is_file()}
for folder in ["src", "tools", "tests", "contracts"]:
    paths.update(p for p in (ROOT / folder).rglob("*") if p.is_file() and "bin" not in p.parts and "obj" not in p.parts)
source = manifest(ROOT, paths)
write("source-manifest.json", source)
with zipfile.ZipFile(FINAL / "reviewed-source.zip", "w", zipfile.ZIP_DEFLATED) as z:
    for row in source:
        z.write(ROOT / row["Path"], row["Path"])
old = {r["Path"]: r for r in base}
current = {r["Path"]: r for r in source}
delta = {"Added": [p for p in current if p not in old], "Removed": [p for p in old if p not in current], "Changed": [p for p in current if p in old and current[p]["Sha256"] != old[p]["Sha256"]]}
write("source-delta-from16b.json", delta)
immutable = [r for r in base if r["Path"].endswith(("AccessV2.sql", "SqlV2.sql")) or "/Upgrades/" in r["Path"]]
assert all(current[r["Path"]]["Sha256"] == r["Sha256"] for r in immutable)
write("immutable-base-validation.json", {"Passed": True, "Files": immutable, "Scope": "Exact accepted16b resource hashes; no legacy upgrade execution or investigation."})
write("output-manifest.json", manifest(APP))
write("mcp-tools-manifest.json", manifest(TOOLS))
write("feature-tools-manifest.json", manifest(FEATURE))
write("tested-publication-binding.json", {"Application": str(APP), "McpTools": str(TOOLS), "FeatureTools": str(FEATURE), "ConsumerModules": snapshot["ManagedAssemblies"], "ActualFinalPid": snapshot["Pid"], "Transcript": str(OWNER / "final-readonly01/03-guard-name-resume-transcript.json"), "AppByteCopyOfTestedCandidate02": manifest(APP) == manifest(ROOT / "work/desktop-publish/fresh-demo-delivery-20261128-17-candidate02"), "McpByteCopyOfTestedCandidate01": manifest(TOOLS) == manifest(ROOT / "work/desktop-publish/fresh-demo-tools-20261128-17-candidate01")})
write("freeze.json", {"Utc": datetime.datetime.now(datetime.timezone.utc).isoformat(), "Schema": "DungeonMarketplace.ArtifactFreeze/1", "State": "Source/app/tools frozen; provider/runtime closed; independent acceptance pending", "SourceCount": len(source), "SourceZipSha256": sha(FINAL / "reviewed-source.zip"), "Application": str(APP), "ApplicationCount": len(manifest(APP)), "McpTools": str(TOOLS), "McpToolsCount": len(manifest(TOOLS)), "FeatureTools": str(FEATURE), "FeatureToolsCount": len(manifest(FEATURE)), "Fixture": str(ROOT / "work/fresh-demo/functional-position-offer17-20261128-01"), "SelectedFinalEventsAndReceipts": 72, "KeysUnchanged": True, "PreparedNormalActivation": "Not performed; separate post-judge coordinator handoff"})
print(json.dumps({"Passed": True, "Sources": len(source), "App": len(manifest(APP)), "McpTools": len(manifest(TOOLS)), "FeatureTools": len(manifest(FEATURE)), "Checks": len(checks), "Evaluations": len(answers), "Final": str(FINAL)}))
