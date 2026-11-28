"""Freeze the minimal copy correction; file-only reconciliation after normal closure."""
import hashlib
import json
import zipfile
from datetime import datetime, timezone
from pathlib import Path

owner = Path(__file__).parent
repo = owner.parents[3]
packet = owner.parent / "final16b"
previous = owner.parent / "final16"
app = repo / "work/desktop-publish/fresh-demo-delivery-20261128-16b"
tools = repo / "work/desktop-publish/fresh-demo-tools-20261128-16-final"
packet.mkdir(exist_ok=True)

def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest().upper()

def entry(root, path):
    return {"Path": path.relative_to(root).as_posix(), "Bytes": path.stat().st_size, "Sha256": digest(path)}

def write(path, value):
    path.write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")

before = read(owner / "e313-before.json")
after = read(owner / "e313-after.json")
assert before["TerminalId"] == after["TerminalId"] and before["DatabaseName"] == after["DatabaseName"]
sets = [{"Provider": side, "Set": name, "BeforeRows": len(rows), "AfterRows": len(after[side][name]), "Equal": rows == after[side][name]} for side in ["Local", "Remote"] for name, rows in before[side].items()]
assert len(sets) == 26 and all(row["Equal"] for row in sets)
assert read(owner / "protected-before.json") == read(owner / "protected-after.json")
assert len(after["Local"]["AccountRow"]) == 213 and len(after["Local"]["LedgerRow"]) == 4
ledger_sum = sum(row["Amount"] for row in after["Local"]["LedgerRow"])
assert ledger_sum == 3037
local = after["Local"]["OutboxRow"]
remote = after["Remote"]["DmpInbox"]
assert len(local) == len(remote) == 342
receipt_fields = ["TerminalId", "EventId", "TransactionId", "StreamId", "StreamVersion", "PayloadHash", "EventType"]
local_receipts = {tuple(after["TerminalId"] if field == "TerminalId" else row[field] for field in receipt_fields) for row in local}
remote_receipts = {tuple(row[field] for field in receipt_fields) for row in remote}
assert local_receipts == remote_receipts
write(owner / "preservation-results.json", {"Passed": True, "Scope": "Two pure SELECT exports around one normal retained e313 session. No setup, save, allocation, financial or hardware command was invoked.", "Sets": sets, "ProtectedFilesEqual": 3, "Accounts": 213, "LedgerRows": 4, "LedgerSum": ledger_sum, "LocalEvents": len(local), "ExactSqlReceipts": len(remote), "StockMovements": len(after["Local"]["MovementRow"]), "DeadlineRecoveryEventDelta": 0, "BusinessMutationDelta": 0})

transcripts = [read(owner / "readonly01" / name) for name in ["01-open-transcript.json", "02-cancel-close-transcript.json"]]
assert all(t["Passed"] and t["Complete"] for t in transcripts)
calls = [call for transcript in transcripts for call in transcript["Calls"]]
assert len(calls) == 8
assemblies = calls[0]["Result"]["structuredContent"]["data"]["ManagedAssemblies"]
for assembly in assemblies:
    assert Path(assembly["Path"]).parent == app
    assert digest(Path(assembly["Path"])) == assembly["Sha256"]
write(packet / "tested-publication-binding.json", {"Passed": True, "Application": str(app), "ReusedTools": str(tools), "ManagedAssemblies": assemblies, "ActualSdkCalls": len(calls), "Transcripts": [entry(owner, owner / "readonly01" / name) for name in ["01-open-transcript.json", "02-cancel-close-transcript.json"]], "Scope": "Existing tools/list and tools/call through the unchanged frozen SDK client/server. Existing note prompt opened, read and canceled on the actual WPF Dispatcher; then normal close. No business action submitted."})

baseline_source = read(previous / "source-manifest.json")
source = [entry(repo, repo / row["Path"]) for row in baseline_source]
changed = [row["Path"] for row, old in zip(source, baseline_source) if row != old]
expected = ["src/DungeonMarketplace.Desktop/Qualification/Mcp/QualificationBridge.cs", "src/DungeonMarketplace.Desktop/Views/Staff/Inventory/StockNotePrompt.cs", "tools/start-fresh-demo.ps1"]
assert sorted(changed) == sorted(expected) and len(source) == 220
write(packet / "source-manifest.json", source)
write(packet / "source-delta-from16.json", {"Changed": changed, "Added": [], "Removed": [], "Scope": "Portuguese instruction only; launcher default16b; qualification publication allowlist admits16b while preserving15/15b/16 and all other security checks."})
(packet / "source-tree.txt").write_text("\n".join(row["Path"] for row in source) + "\n", encoding="utf-8")
archive_path = packet / "reviewed-source.zip"
if archive_path.exists():
    raise RuntimeError("Preserve existing frozen archive")
with zipfile.ZipFile(archive_path, "w", compression=zipfile.ZIP_STORED) as archive:
    for row in source:
        archive.write(repo / row["Path"], row["Path"])
outputs = [entry(app, path) for path in sorted(app.rglob("*")) if path.is_file()]
tool_files = [entry(tools, path) for path in sorted(tools.rglob("*")) if path.is_file()]
assert len(outputs) == 76 and len(tool_files) == 66
old_outputs = {row["Path"]: row for row in read(previous / "output-manifest.json")}
changed_outputs = [row["Path"] for row in outputs if row != old_outputs.get(row["Path"])]
assert changed_outputs == ["DungeonMarketplace.Desktop.dll"]
assert tool_files == read(previous / "mcp-tools-manifest.json")
write(packet / "output-manifest.json", outputs)
write(packet / "output-delta-from16.json", {"Changed": changed_outputs, "CorePersistenceIntegrationsUnchanged": True, "ReusedToolsUnchanged": True})
write(packet / "mcp-tools-manifest.json", tool_files)
cleanup = read(owner / "readonly01/application-cleanup.json")
launcher = read(owner / "readonly01/launcher-ownership.json")
closed = read(owner / "closed-processes.json")
assert cleanup["PendingWorkers"] == cleanup["OpenProviderSessions"] == cleanup["ScrollChromeRegistrations"] == 0
assert launcher["FamilyClosed"] and launcher["InitialExitCode"] == 0 and not launcher["RemainingExactFamily"]
assert closed["ProductProcessCount"] == 0 and not closed["LeaseExists"]
write(packet / "runtime-handoff.json", {"Utc": datetime.now(timezone.utc).isoformat(), "Released": True, "RemainingProductProcesses": 0, "PendingWorkers": 0, "ProviderSessions": 0, "ScrollChromeRegistrations": 0, "CapabilityLeaseRemoved": True, "ExclusiveAccessAndNoSidecar": read(owner / "access-closure.json"), "Scope": "Owner stopped all app/provider/client/server/visual operations; root controls the next independent runtime transfer. Only report/evidence/seal work remains."})
freeze = {"Utc": datetime.now(timezone.utc).isoformat(), "Status": "FROZEN_FOR_INDEPENDENT_REVIEW", "SourceFiles": 220, "PublicationFiles": 76, "McpToolsFiles": 66, "SourceChanged": changed, "DesktopDllSha256": digest(app / "DungeonMarketplace.Desktop.dll"), "SourceManifestSha256": digest(packet / "source-manifest.json"), "OutputManifestSha256": digest(packet / "output-manifest.json"), "McpToolsManifestSha256": digest(packet / "mcp-tools-manifest.json"), "SourceArchiveSha256": digest(archive_path), "NativeAcceptance": "Owner original confirms corrected text and existing actions. Startup max1080x1849 at monitor containing2700,-200 is recorded; later native capture is933x893 and is not claimed as final maximized geometry. Independent focused acceptance pending.", "PriorDelivery16": "Preserved immutable; existing16 business/functional results retain their own scope."}
write(packet / "freeze.json", freeze)
print(json.dumps(freeze, indent=2))
