from pathlib import Path
import hashlib
import json
import xml.etree.ElementTree as ET

root = Path(__file__).resolve().parent
source = root / "evaluation01/mcp-transcript.json"
transcript = json.loads(source.read_text(encoding="utf-8-sig"))
assert transcript["Passed"] and transcript["Complete"]
calls = {row["Id"]: row["Result"]["structuredContent"]["data"] for row in transcript["Calls"]}
accounts = [r for i in [0, 2, 4] for r in calls[f"accounts-{i}"]["Page"]["Accounts"]]
history = [r for i in [0, 3, 6, 9] for r in calls[f"history-{i}"]["Page"]["Entries"]]
inventory = calls["inventory"]["Slots"]
assert len(accounts) == len({r["UserId"] for r in accounts}) == 6
assert len(history) == len({(r["Kind"], r["Id"]) for r in history}) == 11
customer = next(r for r in accounts if r["Username"] == "history-customer")
ledger = [r for r in history if r["Kind"] != "Withdrawal"]
withdrawals = [r for r in history if r["Kind"] == "Withdrawal"]
spring = next(r for r in withdrawals if r["Withdrawal"]["Position"] == "S1")["Withdrawal"]
unknown = next(r for r in withdrawals if r["Withdrawal"]["Position"] == "S3")["Withdrawal"]
failed = next(r for r in withdrawals if r["Withdrawal"]["Position"] == "S2")["Withdrawal"]
locker = next(r for r in withdrawals if r["Withdrawal"]["Position"] == "A1")["Withdrawal"]
refund = next(r for r in ledger if r["Kind"] == "Refund")
snapshot = {"SnapshotId": "delivery15-f5b8-history-closed-setup", "Scope": "Frozen actual MCP response business data, not a live-changing answer set. One-time fixture setup is closed. No blind independent LLM evaluation was run.",
    "TerminalId": "DMP-FRESH-f5b8eebb3d8a4fe7", "Accounts": accounts, "History": history, "Inventory": inventory,
    "SourceTranscriptSha256": hashlib.sha256(source.read_bytes()).hexdigest().upper()}
snapshot_path = root / "evaluation-snapshot.json"
snapshot_path.write_text(json.dumps(snapshot, indent=2, ensure_ascii=False), encoding="utf-8")
prefix = "Use only frozen snapshot delivery15-f5b8-history-closed-setup, verified through actual market_accounts/market_history/market_inventory MCP reads. "
questions = [
    ("Reconcile the public signup customer's ledger movements, excluding the second person with the same personal name and all Withdrawal summaries. Which posted credit balance matches that account's wallet? Reply with the integer only.", sum(r["Amount"] for r in ledger if r["UserId"] == customer["UserId"]), "929", ["accounts-0", "history-0", "history-3", "history-6", "history-9"]),
    ("For the public signup customer, combine the net posted ledger balance with unresolved original-unit holds. How many credits remain available? Verify against the account wallet, and reply with the integer only.", sum(r["Amount"] for r in ledger if r["UserId"] == customer["UserId"]) - sum(r["Withdrawal"]["HeldCredits"] for r in withdrawals if r["UserId"] == customer["UserId"]), "919", ["accounts-0", "history-0", "history-3", "history-6", "history-9"]),
    ("The currently stocked product has a price of29, but one Spring withdrawal still needs physical reconciliation. Join that physical slot to the original withdrawal units. What original credit amount remains reserved? Reply with the integer only.", unknown["HeldCredits"], "10", ["inventory", "history-0", "history-3", "history-6", "history-9"]),
    ("Follow the partial refund to its original unit of the two-unit Spring withdrawal, then resolve the persisted actor against registered accounts. Which username authorized it? Reply with the username only.", next(r["Username"] for r in accounts if r["UserId"] == refund["ActorId"]), "neko-adm", ["accounts-2", "accounts-4", "history-0", "history-3"]),
    ("One Locker door is currently empty after an80-credit fulfilled unit. Join current physical position and the historical purchase/exemplar IDs. What exemplar was withdrawn? Reply with its exact stored name only.", locker["ExemplarName"], "Grik • histórico", ["inventory", "history-0", "history-3"]),
    ("Find the failed Spring position that still retains its one stocked item. Reconcile that attempt with its holds and all actual charge rows. What credit debit did that failed withdrawal cause? Reply with the integer only.", failed["ChargedCredits"], "0", ["inventory", "history-3", "history-6", "history-9"]),
    ("Combine the two fulfilled Spring units at S1 with their linked partial refund. Exclude the separate manual adjustment and the withdrawal summary amount. What net ledger cost remains for those two units? Reply with the integer only.", spring["ChargedCredits"] - refund["Amount"], "16", ["history-0", "history-3", "history-6", "history-9"]),
    ("Reconcile every registered account's posted wallet with the full credit ledger. Include the separate initial-credit recipient, and count no Withdrawal summary as another debit. What is the total posted credit balance? Reply with the integer only.", sum(r["Amount"] for r in ledger), "966", ["accounts-0", "accounts-2", "accounts-4", "history-0", "history-3", "history-6", "history-9"]),
    ("Two accounts share the same personal name. The one without withdrawals received a separate37-credit InitialCredit rather than the public Welcome. Resolve the ledger target to its unique login name. Which username is it? Reply with the username only.", next(r["Username"] for r in accounts if r["UserId"] == next(e["UserId"] for e in ledger if e["Kind"] == "InitialCredit")), "history-initial", ["accounts-0", "history-6", "history-9"]),
    ("Inspect registered accounts at the highest role, then cross-check their wallets and the complete ledger, including zero-credit staff registration semantics. How many have posted balance0 and no credit entry at all? Reply with the integer only.", sum(r["Role"] == 3 and r["Wallet"]["PostedCredits"] == 0 and not any(e["UserId"] == r["UserId"] for e in ledger) for r in accounts), "2", ["accounts-2", "accounts-4", "history-0", "history-3", "history-6", "history-9"]),
]
xml = ET.Element("evaluation"); checks = []
for index, (question, value, expected, evidence) in enumerate(questions, 1):
    answer = str(value); assert answer == expected
    pair = ET.SubElement(xml, "qa_pair"); ET.SubElement(pair, "question").text = prefix + question; ET.SubElement(pair, "answer").text = answer
    checks.append({"Id": f"E{index:02}", "Passed": True, "Expected": expected, "VerifiedAnswer": answer, "ActualMcpCallIds": evidence})
ET.indent(xml); ET.ElementTree(xml).write(root / "evaluations.xml", encoding="utf-8", xml_declaration=True)
result = {"Passed": True, "Questions": 10, "Scope": "Ten independent, read-only snapshot questions authored after inspecting actual18-tool schemas and exploring actual service results. Golden answers verified from actual MCP responses; this is not a blind external LLM benchmark.",
    "SnapshotSha256": hashlib.sha256(snapshot_path.read_bytes()).hexdigest().upper(), "Checks": checks}
(root / "evaluation-verification.json").write_text(json.dumps(result, indent=2, ensure_ascii=False), encoding="utf-8")
print(json.dumps({"Passed": True, "Questions": 10, "SnapshotSha256": result["SnapshotSha256"]}))
