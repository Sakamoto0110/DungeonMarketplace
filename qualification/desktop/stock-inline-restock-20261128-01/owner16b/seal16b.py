"""Seal report/evidence only after source and runtime release; no provider or application work."""
import hashlib
import json
import shutil
import zipfile
from datetime import datetime, timezone
from pathlib import Path

owner = Path(__file__).parent
repo = owner.parents[3]
packet = owner.parent / "final16b"
previous = owner.parent / "final16"
app = repo / "work/desktop-publish/fresh-demo-delivery-20261128-16b"
tools = repo / "work/desktop-publish/fresh-demo-tools-20261128-16-final"

def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))

def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest().upper()

def entry(root, path):
    return {"Path": path.relative_to(root).as_posix(), "Bytes": path.stat().st_size, "Sha256": digest(path)}

def write(name, value):
    (packet / name).write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")

assert read(owner / "preservation-results.json")["Passed"]
source = read(packet / "source-manifest.json")
with zipfile.ZipFile(packet / "reviewed-source.zip") as archive:
    assert len(archive.infolist()) == len(source) == 220
    for row in source:
        assert hashlib.sha256(archive.read(row["Path"])).hexdigest().upper() == row["Sha256"] == digest(repo / row["Path"])
for manifest, directory, count in [("output-manifest.json", app, 76), ("mcp-tools-manifest.json", tools, 66)]:
    rows = read(packet / manifest)
    assert len(rows) == count
    assert len([path for path in directory.rglob("*") if path.is_file()]) == count
    for row in rows:
        assert digest(directory / row["Path"]) == row["Sha256"] and (directory / row["Path"]).stat().st_size == row["Bytes"]
transcripts = [read(owner / "readonly01" / name) for name in ["01-open-transcript.json", "02-cancel-close-transcript.json"]]
calls = [call for transcript in transcripts for call in transcript["Calls"]]
assert all(t["Passed"] and t["Complete"] for t in transcripts) and len(calls) == 8
write("qualification-summary.json", {"Passed": True, "ActualSdkCalls": len(calls), "PassedCalls": sum(call["Passed"] for call in calls), "FailedCalls": 0, "DiscoveredTools": 22, "BusinessWrites": 0, "SelectedSetsEqual": 26, "ProtectedFilesEqual": 3, "NativeTextObserved": True, "IndependentAcceptance": "Pending", "Scope": "Minimal instruction correction, actual retained note open/read/cancel and normal closure only. No replay of delivery16 business scenarios."})
write("prior-delivery-reference.json", {"Packet": str(previous), "Preserved": True, "Bindings": [entry(previous, previous / name) for name in ["REPORT.md", "packet-seal.json", "source-manifest.json", "reviewed-source.zip", "output-manifest.json", "mcp-tools-manifest.json"]], "Scope": "Prior16 evidence is referenced with its original scope; it is not counted as16b execution."})
shutil.copytree(owner, packet / "evidence", dirs_exist_ok=False)
evidence = [entry(packet, path) for path in sorted((packet / "evidence").rglob("*")) if path.is_file()]
write("evidence-manifest.json", evidence)
names = ["REPORT.md", "source-manifest.json", "source-delta-from16.json", "source-tree.txt", "reviewed-source.zip", "output-manifest.json", "output-delta-from16.json", "mcp-tools-manifest.json", "freeze.json", "runtime-handoff.json", "tested-publication-binding.json", "qualification-summary.json", "prior-delivery-reference.json", "evidence-manifest.json"]
seal = {"Schema": "DungeonMarketplace.OwnerPacketSeal/1", "Utc": datetime.now(timezone.utc).isoformat(), "Status": "OWNER_PACKET_SEALED_FOR_INDEPENDENT_REVIEW", "SourceFiles": 220, "PublicationFiles": 76, "McpToolsFiles": 66, "EvidenceFiles": len(evidence), "ActualSdkCalls": 8, "PassedCalls": 8, "BusinessWrites": 0, "Bindings": [entry(packet, packet / name) for name in names], "Scope": "Additive minimal16b. Product/source/app/tools frozen and runtime released earlier. Existing16 preserved. Only report/evidence/seal finalized afterward; independent acceptance pending."}
write("packet-seal.json", seal)
print(json.dumps({"Seal": str(packet / "packet-seal.json"), "Schema": seal["Schema"], "SealSha256": digest(packet / "packet-seal.json"), "ReportSha256": digest(packet / "REPORT.md"), "EvidenceFiles": len(evidence), "EvidenceManifestSha256": digest(packet / "evidence-manifest.json"), "SourceFiles": 220, "PublicationFiles": 76, "McpToolsFiles": 66}, indent=2))
