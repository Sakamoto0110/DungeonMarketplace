"""Freeze exact consumer inputs/application/tools after closed functional runs; no provider/runtime operations."""
import hashlib
import json
import zipfile
from datetime import datetime, timezone
from pathlib import Path
repo = Path(__file__).resolve().parents[4]
owner = Path(__file__).parent
packet = owner.parent / "final16"
packet.mkdir(exist_ok=True)
previous = repo / "qualification/desktop/mcp-navigation-history-20261128-01/final15b"
app = repo / "work/desktop-publish/fresh-demo-delivery-20261128-16"
tools = repo / "work/desktop-publish/fresh-demo-tools-20261128-16-final"
def read(path): return json.loads(path.read_text(encoding="utf-8-sig"))
def digest(path):
    with path.open("rb") as stream: return hashlib.file_digest(stream, "sha256").hexdigest().upper()
def entry(root, path): return {"Path": path.relative_to(root).as_posix(), "Bytes": path.stat().st_size, "Sha256": digest(path)}
def write(name, value): (packet / name).write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")
old = read(previous / "source-manifest.json")
added = ["src/DungeonMarketplace.Desktop/Views/Staff/Inventory/StaffStockPanel.SpringRows.cs", "src/DungeonMarketplace.Desktop/Views/Staff/Inventory/StaffStockPanel.Commit.cs", "src/DungeonMarketplace.Desktop/Views/Staff/Inventory/StaffStockPanel.Allocation.cs", "src/DungeonMarketplace.Desktop/Views/Staff/Inventory/StockNotePrompt.cs", "src/DungeonMarketplace.Desktop/Presentation/Styles/ComboBoxTheme.xaml"]
paths = sorted({row["Path"] for row in old} | set(added))
source = [entry(repo, repo / path) for path in paths]
old_by_path = {row["Path"]: row for row in old}
changed = [row["Path"] for row in source if row["Path"] in old_by_path and row["Sha256"] != old_by_path[row["Path"]]["Sha256"]]
assert len(source) == 220
write("source-manifest.json", source)
write("source-delta-from15b.json", {"Added": sorted(added), "Changed": changed, "Removed": [], "SourceFiles": len(source), "Scope": "Latest delivery16 allocated-only Spring list, per-position save/cancel, optional note prompt, actual existing account modal hooks, uniform Supervision actions and shared dark combo theme. Catalog change is guarded existing combo callback only; no business redesign."})
(packet / "source-tree.txt").write_text("\n".join(paths) + "\n", encoding="utf-8")
archive_path = packet / "reviewed-source.zip"
if archive_path.exists(): raise RuntimeError("Preserve existing frozen archive")
with zipfile.ZipFile(archive_path, "w", compression=zipfile.ZIP_STORED) as archive:
    for row in source: archive.write(repo / row["Path"], row["Path"])
output = [entry(app, path) for path in sorted(app.rglob("*")) if path.is_file()]
tool_output = [entry(tools, path) for path in sorted(tools.rglob("*")) if path.is_file()]
assert len(output) == 76 and len(tool_output) == 66
write("output-manifest.json", output); write("mcp-tools-manifest.json", tool_output)
old_output = {row["Path"]: row for row in read(previous / "output-manifest.json")}
app_changed = [row["Path"] for row in output if row != old_output.get(row["Path"])]
assert app_changed == ["DungeonMarketplace.Desktop.dll"], app_changed
write("output-delta-from15b.json", {"Changed": app_changed, "CorePersistenceIntegrationsUnchanged": True})
f5 = read(owner / "functional03/01-final-context-persistence-profiles-transcript.json")
e313 = read(owner / "e313-readonly01/01-last-spring-transcript.json")
assert f5["Passed"] and f5["Complete"] and e313["Passed"] and e313["Complete"]
assemblies = e313["Calls"][0]["Result"]["structuredContent"]["data"]["ManagedAssemblies"]
f5_assemblies = {Path(row["Path"]).name: row for row in f5["Calls"][0]["Result"]["structuredContent"]["data"]["ManagedAssemblies"]}
for row in assemblies:
    assert Path(row["Path"]).parent == app and digest(Path(row["Path"])) == row["Sha256"]
    before = f5_assemblies[Path(row["Path"]).name]
    assert before["Sha256"] == row["Sha256"] and before["LoadedModuleVersionId"] == row["LoadedModuleVersionId"]
write("tested-publication-binding.json", {"Passed": True, "FinalApplication": str(app), "FinalTools": str(tools), "ManagedAssemblies": assemblies, "F5Candidate09TranscriptSha256": digest(owner / "functional03/01-final-context-persistence-profiles-transcript.json"), "Final16E313TranscriptSha256": digest(owner / "e313-readonly01/01-last-spring-transcript.json"), "ByteCopyManifestSha256": digest(owner / "tested-to-final-byte-copy.json"), "Scope": "Final16 is exact byte copy of actual final09 consumer and tools; final16+final tools were then executed readonly on retained e313. F5 final09 persistence/context/profile/modal checks use identical loaded hashes/MVIDs. The two declared writes ran earlier on candidate06, never replayed; subsequent UI-only changes and preserved provider binaries are explicitly distinguished."})
freeze = {"Utc": datetime.now(timezone.utc).isoformat(), "Status": "FROZEN_FOR_INDEPENDENT_REVIEW", "SourceFiles": len(source), "AuthoredCsFiles": sum(row["Path"].endswith(".cs") for row in source), "PublicationFiles": len(output), "McpToolsFiles": len(tool_output), "SourceAdded": added, "SourceChanged": changed, "DesktopDllSha256": digest(app / "DungeonMarketplace.Desktop.dll"), "SourceManifestSha256": digest(packet / "source-manifest.json"), "OutputManifestSha256": digest(packet / "output-manifest.json"), "McpToolsManifestSha256": digest(packet / "mcp-tools-manifest.json"), "SourceArchiveSha256": digest(archive_path), "SourceWriter": "Stopped; only owner evidence/report/seal after freeze. Root controls runtime transfer.", "NativeAcceptance": "Owner native originals exist; independent final-artifact judge verdict pending.", "PriorPublications": "Accepted15b and all older/rejected/intermediate publications/source/evidence preserved. Old-installation migration maintenance excluded."}
write("freeze.json", freeze)
print(json.dumps(freeze, indent=2))
