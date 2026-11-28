"""Bind the already-tested additive publication, retained tools and consumer source."""
import hashlib
import json
import zipfile
from datetime import datetime, timezone
from pathlib import Path

repo = Path(__file__).resolve().parents[4]
scope = repo / "qualification/desktop/mcp-navigation-history-20261128-01"
previous = scope / "final15"
packet = scope / "final15b"
packet.mkdir(exist_ok=True)
app = repo / "work/desktop-publish/fresh-demo-delivery-20261128-15b"
tools = repo / "work/desktop-publish/fresh-demo-tools-20261128-15"
def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest().upper()
def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))
def write(name, value):
    (packet / name).write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")
def entry(root, path):
    return {"Path": path.relative_to(root).as_posix(), "Bytes": path.stat().st_size, "Sha256": digest(path)}

old_source = read(previous / "source-manifest.json")
source = [entry(repo, repo / row["Path"]) for row in old_source]
changed = [row["Path"] for row, old in zip(source, old_source) if row["Sha256"] != old["Sha256"]]
expected = {"src/DungeonMarketplace.Desktop/Views/Staff/History/StaffHistoryPanel.cs", "src/DungeonMarketplace.Desktop/Qualification/Mcp/QualificationBridge.cs", "tools/start-fresh-demo.ps1"}
assert set(changed) == expected, changed
write("source-manifest.json", source)
write("source-delta-from15.json", {"Added": [], "Removed": [], "Changed": changed, "SourceFiles": len(source), "Scope": "Original delivery15 remains immutable and rejected; only formatting, bounded qualification snapshot and default additive launcher change."})
(packet / "source-tree.txt").write_text("\n".join(row["Path"] for row in source) + "\n", encoding="utf-8")
with zipfile.ZipFile(packet / "reviewed-source.zip", "w", compression=zipfile.ZIP_STORED) as archive:
    for row in source:
        archive.write(repo / row["Path"], row["Path"])

output = [entry(app, p) for p in sorted(app.rglob("*")) if p.is_file()]
assert len(output) == 76
write("output-manifest.json", output)
old_output = {row["Path"]: row for row in read(previous / "output-manifest.json")}
app_changed = [row["Path"] for row in output if row != old_output.get(row["Path"])]
assert app_changed == ["DungeonMarketplace.Desktop.dll"], app_changed
write("output-delta-from15.json", {"Files": len(output), "Changed": app_changed, "CorePersistenceIntegrationsUnchanged": True})
tools_manifest = [entry(tools, p) for p in sorted(tools.rglob("*")) if p.is_file()]
old_tools = read(previous / "mcp-tools-manifest.json")
assert len(tools_manifest) == 66 and tools_manifest == old_tools
write("mcp-tools-manifest.json", tools_manifest)

transcript_path = scope / "owner15b/run01/mcp-transcript.json"
transcript = read(transcript_path)
assert transcript["Passed"] and transcript["Complete"] and len(transcript["Calls"]) == 26
assemblies = transcript["Calls"][0]["Result"]["structuredContent"]["data"]["ManagedAssemblies"]
for row in assemblies:
    assert Path(row["Path"]).parent == app and digest(Path(row["Path"])) == row["Sha256"]
write("tested-publication-binding.json", {"Passed": True, "Publication": str(app), "McpTools": str(tools), "Transcript": str(transcript_path), "TranscriptSha256": digest(transcript_path), "McpCalls": 26, "AllCallsPassed": True, "ManagedAssemblies": assemblies, "Scope": "Final15b was published before these actual SDK MCP calls. All delivered application bytes are frozen now; only launcher source default changed afterwards. No recompilation/copy substitution."})

freeze = {"Utc": datetime.now(timezone.utc).isoformat(), "Status": "FROZEN_FOR_INDEPENDENT_REVIEW", "SourceFiles": len(source), "AuthoredCsFiles": sum(row["Path"].endswith(".cs") for row in source), "PublicationFiles": len(output), "McpToolsFiles": len(tools_manifest), "SourceChanged": changed, "AppChanged": app_changed, "DesktopDllSha256": digest(app / "DungeonMarketplace.Desktop.dll"), "SourceManifestSha256": digest(packet / "source-manifest.json"), "OutputManifestSha256": digest(packet / "output-manifest.json"), "McpToolsManifestSha256": digest(packet / "mcp-tools-manifest.json"), "SourceArchiveSha256": digest(packet / "reviewed-source.zip"), "Original15": "Rejected reference remains immutable; no original packet, tools or application files overwritten.", "NativeFinalAcceptance": "Pending independent focused judge on exact15b. Owner evidence is actual MCP functional execution, not native visual acceptance.", "SourceWriter": "Stopped; report/evidence/seal work only after this freeze."}
write("freeze.json", freeze)
print(json.dumps(freeze, indent=2))
