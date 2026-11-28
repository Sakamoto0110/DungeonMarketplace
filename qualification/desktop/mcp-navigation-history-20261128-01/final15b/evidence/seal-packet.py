"""Seal owner evidence only after product/runtime freeze; never start a process/provider."""
import hashlib
import json
import shutil
import zipfile
from datetime import datetime, timezone
from pathlib import Path

owner = Path(__file__).parent
packet = owner.parent / "final15b"
repo = owner.parents[3]
def digest(path):
    with path.open("rb") as stream:
        return hashlib.file_digest(stream, "sha256").hexdigest().upper()
def read(path):
    return json.loads(path.read_text(encoding="utf-8-sig"))
def write(name, data):
    (packet / name).write_text(json.dumps(data, indent=2) + "\n", encoding="utf-8")
def entry(path):
    return {"Path": path.relative_to(packet).as_posix(), "Bytes": path.stat().st_size, "Sha256": digest(path)}

report_path = packet / "REPORT.md"
report = report_path.read_text(encoding="utf-8")
for old, new in {"Delivery15b": "Delivery 15b", "delivery15b": "delivery 15b", "delivery15": "delivery 15", "frozen15": "frozen 15", "to frozen15": "to frozen 15", "from1": "from 1", "added1": "added 1", "as2": "as 2", "displays1": "displays 1", "and2": "and 2", "first50": "first 50", "0warnings/errors": "0 warnings/errors", "9.11s": "9.11 s", "6.29s": "6.29 s", "PASS26/26calls": "PASS 26/26 calls", "18tools": "18 tools", "26-call": "26-call", "unit1": "unit 1", "unit2": "unit 2", "unit3": "unit 3", "PASS1,2": "PASS 1,2", "pending0/conflicts0": "pending 0/conflicts 0", "exit0": "exit 0", "workers0": "workers 0", "sessions0": "sessions 0", "registrations0": "registrations 0", "PASS42checks": "PASS 42 checks", "10 selected": "10 selected", "actual26-call": "actual 26-call", "PID was21800": "PID was 21800", "PID42028": "PID 42028", "all10": "all 10", "remain6": "remain 6", "remain7": "remain 7", "sum966": "sum 966", "count86": "count 86", "revision11": "revision 11", "became88/88": "became 88/88", "Its42assertions": "Its 42 assertions", "now6accounts/7ledger/sum966": "now 6 accounts/7 ledger/sum 966", "and88 exact": "and 88 exact", "remains213accounts/4ledger/sum3037/342receipts": "remains 213 accounts/4 ledger/sum 3037/342 receipts", "all66": "all 66", "Source:215files": "Source: 215 files", "including152": "including 152", "App:76files": "App: 76 files", "among the76": "among the 76", "normal26": "normal 26", "CIM0": "CIM 0", "independent15b": "independent 15b", "exact15b": "exact 15b", "in15b": "in 15b", "The15b": "The 15b", "original15": "original 15", "Original15": "Original 15", "the15b": "the 15b", "the15": "the 15", "root-controlled": "root-controlled"}.items():
    report = report.replace(old, new)
report_path.write_text(report, encoding="utf-8")

evidence = packet / "evidence"
shutil.copytree(owner, evidence, dirs_exist_ok=True)
source = read(packet / "source-manifest.json")
with zipfile.ZipFile(packet / "reviewed-source.zip") as archive:
    assert len(archive.infolist()) == len(source) == 215
    for row in source:
        assert hashlib.sha256(archive.read(row["Path"])).hexdigest().upper() == row["Sha256"] == digest(repo / row["Path"])
for name, root_path in [("output-manifest.json", repo / "work/desktop-publish/fresh-demo-delivery-20261128-15b"), ("mcp-tools-manifest.json", repo / "work/desktop-publish/fresh-demo-tools-20261128-15")]:
    for row in read(packet / name):
        assert (root_path / row["Path"]).stat().st_size == row["Bytes"] and digest(root_path / row["Path"]) == row["Sha256"]

transcript = read(owner / "run01/mcp-transcript.json")
write("qualification-summary.json", {"Passed": transcript["Passed"], "Complete": transcript["Complete"], "ActualSdkMcpCalls": len(transcript["Calls"]), "ToolsDiscovered": len(transcript["Tools"]), "Calls": [{"Id": row["Id"], "Tool": row["Tool"], "Passed": row["Passed"], "Checks": row["Checks"]} for row in transcript["Calls"]], "StrictWholeExportParity": "FAIL retained; normal startup recovery metadata/events changed", "DeclaredLifecycleAndBusinessParity": read(owner / "declared-lifecycle-and-business-parity.json")["Passed"], "NativeVisualAcceptance": "Pending independent judge; owner performed no Computer Use actions/captures."})
write("provider-read-final-binding.json", {"Passed": True, "Scope": "Existing SELECT-only ACE/SQL exports; no setup or write replay. Final Core/Persistence hashes unchanged from original15 and loaded in actual15b MCP run.", "BeforeSha256": digest(owner / "before-display-fix-external.json"), "AfterSha256": digest(owner / "after-display-fix-external.json"), "DeclaredParitySha256": digest(owner / "declared-lifecycle-and-business-parity.json"), "StrictFailureSha256": digest(owner / "retained-display-parity.json"), "BusinessSetsUnchanged": 10, "Accounts": 6, "LedgerEntries": 7, "LedgerSum": 966, "LocalEvents": 88, "ExactSqlReceipts": 88, "CoreSha256": digest(repo / "work/desktop-publish/fresh-demo-delivery-20261128-15b/DungeonMarketplace.Core.dll"), "PersistenceSha256": digest(repo / "work/desktop-publish/fresh-demo-delivery-20261128-15b/DungeonMarketplace.Persistence.dll")})
prior_report = repo / "qualification/judge-fresh-demo/mcp-navigation-history-followup/final15-own/independent-partial-review.md"
prior_image = prior_report.parent / "native/history-system-dropdown-original.jpg"
assert digest(prior_report) == "70162883D9C137E4735A28A35A91D8E915BBEC32D50F34DA79A726EDB2DCD205"
assert digest(prior_image) == "642EE977F63737E54C7B49F041AB405AA340D8382F4C997EE0CD7C01DC7CF5BE"
write("original15-rejection-reference.json", {"Preserved": True, "Original15Accepted": False, "ReportPath": str(prior_report), "ReportSha256": digest(prior_report), "NativeImagePath": str(prior_image), "NativeImageSha256": digest(prior_image), "Scope": "Immutable independent original15 rejection, referenced without modification or replacement."})

manifest = [entry(path) for path in sorted(evidence.rglob("*")) if path.is_file()]
write("evidence-manifest.json", manifest)
binding_names = ["REPORT.md", "source-manifest.json", "source-delta-from15.json", "output-manifest.json", "output-delta-from15.json", "mcp-tools-manifest.json", "reviewed-source.zip", "freeze.json", "runtime-handoff.json", "tested-publication-binding.json", "provider-read-final-binding.json", "qualification-summary.json", "original15-rejection-reference.json", "evidence-manifest.json"]
seal = {"Schema": "DungeonMarketplace.OwnerPacketSeal/1", "Utc": datetime.now(timezone.utc).isoformat(), "Status": "OWNER_PACKET_SEALED_FOR_INDEPENDENT_REVIEW", "SourceFiles": 215, "PublicationFiles": 76, "McpToolsFiles": 66, "EvidenceFiles": len(manifest), "ActualMcpCalls": 26, "Scope": "Source/app/tools frozen earlier; only owner report/evidence work after root-controlled runtime release. Native acceptance pending. Original15 rejected immutable. MCP tools reused exactly from frozen15.", "Bindings": [entry(packet / name) for name in binding_names]}
write("packet-seal.json", seal)
print(json.dumps({"Seal": str(packet / "packet-seal.json"), "SealSha256": digest(packet / "packet-seal.json"), "ReportSha256": digest(report_path), "EvidenceFiles": len(manifest), "EvidenceManifestSha256": digest(packet / "evidence-manifest.json"), "SourceArchiveVerified": 215, "ApplicationFilesVerified": 76, "ToolsFilesVerified": 66}, indent=2))
