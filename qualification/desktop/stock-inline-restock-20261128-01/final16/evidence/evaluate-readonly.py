"""Answer-key reconciliation using ONLY sealed actual MCP query results; no source/server/provider/runtime access."""
import hashlib
import json
import xml.etree.ElementTree as ET
from pathlib import Path
root = Path(__file__).parent
path = root / "functional03/03-readonly-evaluation-snapshot-transcript.json"
trace = json.loads(path.read_text(encoding="utf-8-sig"))
assert trace["Passed"] and trace["Complete"] and len(trace["Calls"]) == 3
data = {row["Id"]: row["Result"]["structuredContent"]["data"] for row in trace["Calls"]}
slots = data["readonly-inventory"]["Slots"]
account_page = data["readonly-accounts"]["Page"]
accounts = account_page["Accounts"]
history_page = data["readonly-history"]["Page"]
entries = history_page["Entries"]
assert not history_page["HasMore"] and len(entries) == history_page["TotalCount"] == 11
assert len(accounts) == account_page.get("TotalCount", account_page.get("Total", len(accounts))) == 6
by_account = {row["UserId"]: row for row in accounts}
by_entry = {row["Id"]: row for row in entries}
welcome = next(row for row in entries if row["Kind"] == "Welcome" and row["Amount"] == 1000)
buyer = by_account[welcome["UserId"]]
ledger = [row for row in entries if row["Kind"] != "Withdrawal"]
buyer_ledger = [row for row in ledger if row["UserId"] == buyer["UserId"]]
withdrawals = [row for row in entries if row["Withdrawal"]]
spring_slot = next(row for row in slots if row["Slot"]["Label"] == "S1")
spring = next(row for row in withdrawals if row["Withdrawal"]["Position"] == "S1")
refund = next(row for row in entries if row["Kind"] == "Refund")
charge = by_entry[refund["OriginalChargeId"]]
initial = next(row for row in entries if row["Kind"] == "InitialCredit" and row["Amount"] == 37)
unknown_slot = next(row for row in slots if row["Slot"]["HasUnknown"])
unknown = next(row for row in withdrawals if row["Withdrawal"]["Position"] == unknown_slot["Slot"]["Label"])
released = next(unit for unit in unknown["Withdrawal"]["Units"] if unit["HeldCredits"] == 0 and unit["ChargedCredits"] == 0)
adjustment = next(row for row in entries if row["Kind"] == "Adjustment")
locker_slots = {row["Slot"]["Label"] for row in slots if row["Slot"]["Kind"] == 1}
locker = next(row for row in withdrawals if row["Withdrawal"]["Position"] in locker_slots)
zero_super = next(row for row in accounts if row["Role"] == 3 and row["Username"] != "neko-su" and not any(entry["UserId"] == row["UserId"] for entry in ledger))
assert buyer["Role"] == 0 and by_account[initial["UserId"]]["Role"] == 0 and by_account[adjustment["ActorId"]]["Role"] == 2
prefix = "Using only the sealed final09 MCP inventory/accounts/history snapshot for DMP-FRESH-f5b8eebb3d8a4fe7 (captured before the owner handoff; complete six-account and eleven-history-row results), "
cases = [
    ("identify the common-profile beneficiary of the explicit37-credit registration entry, distinct from the fixed public welcome. Return only the username.", "history-initial", by_account[initial["UserId"]]["Username"], ["market_accounts", "market_history"]),
    ("follow the partial refund to its original unit charge, then confirm the beneficiary's common account. Return only that beneficiary username.", "history-customer", by_account[charge["UserId"]]["Username"], ["market_history", "market_accounts"]),
    ("compare the two delivered Spring units' original prices with the corresponding catalog price in inventory. How many credits would be overcharged by repricing both units at that later price? Return one integer.", "38", str(spring_slot["ProductPriceCredits"] * len(spring["Withdrawal"]["Units"]) - sum(unit["OriginalUnitPrice"] for unit in spring["Withdrawal"]["Units"])), ["market_inventory", "market_history"]),
    ("identify the public-welcome buyer, aggregate their actual posted purchase charges and subtract the linked refund, excluding withdrawal summaries and credit grants. What net purchase cost remains? Return one integer.", "96", str(-sum(row["Amount"] for row in buyer_ledger if row["Kind"] in ["Charge", "Refund"])), ["market_accounts", "market_history"]),
    ("derive the public-welcome buyer's posted balance from ledger movements and then subtract the unresolved original reservation, cross-checking the held physical position. What available credit remains? Return one integer.", "919", str(sum(row["Amount"] for row in buyer_ledger) - sum(row["Withdrawal"]["HeldCredits"] for row in withdrawals if row["UserId"] == buyer["UserId"])), ["market_accounts", "market_history", "market_inventory"]),
    ("cross-check the buyer account and the Spring withdrawal with known no physical effect. How many posted debit credits belong to its S2 position, excluding zero-amount withdrawal summaries? Return one integer.", "0", str(-sum(row["Amount"] for row in buyer_ledger if row["Kind"] == "Charge" and row["RelatedItem"] and row["RelatedItem"]["Position"] == "S2")), ["market_accounts", "market_history", "market_inventory"]),
    ("locate the physical Spring with an unresolved reservation and inspect its original multiunit withdrawal. Which one-based unit index was released with neither debit nor held credits? Return one integer.", "2", str(released["Index"]), ["market_inventory", "market_history"]),
    ("find the actor responsible for the manual positive credit adjustment and verify the persisted account has the Administrator role rather than inferring it from a display name. Return only the username.", "neko-adm", by_account[adjustment["ActorId"]]["Username"], ["market_history", "market_accounts"]),
    ("identify the delivered door transaction through the physical Locker inventory and original withdrawal detail, then cross-check its buyer account. What frozen per-unit price was charged? Return one integer.", "80", str(locker["Withdrawal"]["Units"][0]["OriginalUnitPrice"]), ["market_inventory", "market_history", "market_accounts"]),
    ("compare all Superuser accounts with complete credit history. Which non-seeded Superuser has no ledger event because its manual registration used zero initial credit? Return only the username.", "history-zero-super", zero_super["Username"], ["market_accounts", "market_history"]),
]
document = ET.Element("evaluation")
results = []
for index, (question, expected, actual, required) in enumerate(cases, 1):
    pair = ET.SubElement(document, "qa_pair"); ET.SubElement(pair, "question").text = prefix + question; ET.SubElement(pair, "answer").text = expected
    results.append({"Id": "E" + str(index).zfill(2), "Question": prefix + question, "Expected": expected, "Actual": actual, "Passed": expected == actual, "RequiredReadOnlyTools": required})
ET.indent(document)
ET.ElementTree(document).write(root / "readonly-evaluation.xml", encoding="utf-8", xml_declaration=True)
result = {"Schema": "DungeonMarketplace.OwnerReadOnlyAnswerKey/1", "Passed": all(row["Passed"] for row in results), "Questions": 10, "ActualSdkReadOnlyCalls": 3, "ToolsDiscovered": len(trace["Tools"]), "SnapshotSha256": hashlib.sha256(path.read_bytes()).hexdigest().upper(), "Scope": "Ten independent stationary questions over the sealed complete snapshot, requiring cross-query joins/calculations. Answers reconciled from actual MCP returns only. This is the owner's answer-key verification, not a blind independent LLM benchmark or a paid external API evaluation. No write, navigation, source read, provider or runtime was used by this script.", "Results": results}
(root / "readonly-evaluation-results.json").write_text(json.dumps(result, indent=2) + "\n", encoding="utf-8")
print(json.dumps({"Passed": result["Passed"], "Questions": 10, "Failed": [row["Id"] for row in results if not row["Passed"]]}))
raise SystemExit(0 if result["Passed"] else 1)
