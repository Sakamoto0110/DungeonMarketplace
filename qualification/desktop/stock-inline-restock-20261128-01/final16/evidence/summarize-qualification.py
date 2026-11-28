"""Summarize preserved actual MCP transcripts/native metadata only, without touching a live app/provider."""
import hashlib
import json
from pathlib import Path
root = Path(__file__).parent
rows = []
for path in sorted(root.rglob("*-transcript.json")):
    data = json.loads(path.read_text(encoding="utf-8-sig"))
    calls = data.get("Calls", [])
    rows.append({"Path": path.relative_to(root).as_posix(), "Passed": data.get("Passed"), "Complete": data.get("Complete"), "Calls": len(calls), "PassedCalls": sum(row.get("Passed") is True for row in calls), "FailedCalls": [{"Id": row["Id"], "Checks": row.get("Checks"), "SafeError": row.get("SafeError")} for row in calls if row.get("Passed") is not True], "Tools": len(data.get("Tools", [])), "Sha256": hashlib.sha256(path.read_bytes()).hexdigest().upper()})
dimensions = []
data = json.loads((root / "functional03/01-final-context-persistence-profiles-transcript.json").read_text(encoding="utf-8-sig"))
data2 = json.loads((root / "functional03/02-final-modal-superuser-protocol-transcript.json").read_text(encoding="utf-8-sig"))
for call in data["Calls"] + data2["Calls"]:
    if call["Id"] in ["final-operator-dimensions", "final-admin-dimensions", "final-superuser-dimensions"]:
        state = call["Result"]["structuredContent"]["data"]; buttons = state["SupervisionButtons"]
        passed = len({row["Width"] for row in buttons}) == len({row["Height"] for row in buttons}) == 1 and all(row["Horizontal"] == row["Vertical"] == "Center" and row["TextCentered"] and row["TextHeight"] + 24 <= row["Height"] for row in buttons)
        dimensions.append({"Role": state["Role"], "Passed": passed, "Count": len(buttons), "Buttons": buttons})
assert len(dimensions) == 3 and all(row["Passed"] for row in dimensions)
native = []
for path in sorted(root.rglob("*.jpg.json")):
    meta = json.loads(path.read_text(encoding="utf-8-sig")); image = Path(meta["Path"])
    assert hashlib.sha256(image.read_bytes()).hexdigest().upper() == meta["Sha256"]
    native.append({"Metadata": path.relative_to(root).as_posix(), **meta})
summary = {"Schema": "DungeonMarketplace.OwnerQualificationSummary/1", "Transcripts": rows, "Totals": {"Transcripts": len(rows), "CompletePassedTranscripts": sum(row["Passed"] and row["Complete"] for row in rows), "Calls": sum(row["Calls"] for row in rows), "PassedCalls": sum(row["PassedCalls"] for row in rows), "FailedCalls": sum(len(row["FailedCalls"]) for row in rows)}, "FinalF5Calls": sum(row["Calls"] for row in rows if row["Path"].startswith("functional03/")), "FinalE313Calls": sum(row["Calls"] for row in rows if row["Path"].startswith("e313-readonly01/")), "SupervisionDimensions": dimensions, "FailedAttemptDisposition": [{"Path": "functional01/08-profiles-modal-invalid-allocation-transcript.json", "Disposition": "Unexpected harness precondition: five-minute Idle had actually cleared the session. Preserved RouteDenied on IdlePage; normal reauthentication used in08b, no token/role spoof."}, {"Path": "functional01/08b-profiles-after-idle-transcript.json", "Disposition": "Genuine empty-position product/capacity draft loss on RefreshStockAsync; corrected and final08/09 regression passed, with no service submission."}, {"Path": "functional02/01b-foreground-position-popup-transcript.json", "Disposition": "Allocation path observed closed/address0 after initial occluded visual/foreground sequence, with same PID/session generation/navigation. Cause unestablished; no native-open pass assigned. Explicit MCP path restore/reopen produced actual related popup screenshots and later product-popup proof."}], "NativeAttempts": {"Originals": native, "UnqualifiedInitialPopupCapture": "functional02/native/administrator-position-popup-open-0.jpg does not visibly show the list. Only foreground-related popup originals and actual product-popup originals qualify opened appearance.", "Boundary": "All functional actions through actual SDK MCP. Computer Use only screenshots and one foreground visual placement; no CU click/type/scroll functional workflow. Images are unmodified original bytes."}, "IndependentAcceptance": "Pending root-controlled judge on frozen16; owner summary is not the independent verdict."}
(root / "qualification-summary.json").write_text(json.dumps(summary, indent=2, ensure_ascii=False) + "\n", encoding="utf-8")
print(json.dumps({"Totals": summary["Totals"], "FinalF5Calls": summary["FinalF5Calls"], "FinalE313Calls": summary["FinalE313Calls"], "NativeOriginals": len(native), "Supervision": [{"Role": row["Role"], "Count": row["Count"], "Width": row["Buttons"][0]["Width"], "Height": row["Buttons"][0]["Height"], "Passed": row["Passed"]} for row in dimensions]}))
