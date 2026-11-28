"""Seal owner evidence/report only after root-controlled source/runtime freeze. No app/provider/runtime work."""
import hashlib
import json
import shutil
import zipfile
from datetime import datetime, timezone
from pathlib import Path
owner = Path(__file__).parent
packet = owner.parent / "final16"
repo = owner.parents[3]
def read(path): return json.loads(path.read_text(encoding="utf-8-sig"))
def digest(path):
    with path.open("rb") as stream: return hashlib.file_digest(stream, "sha256").hexdigest().upper()
def entry(path): return {"Path": path.relative_to(packet).as_posix(), "Bytes": path.stat().st_size, "Sha256": digest(path)}
def write(name, value): (packet / name).write_text(json.dumps(value, indent=2) + "\n", encoding="utf-8")
report = packet / "REPORT.md"
content = report.read_text(encoding="utf-8")
for old, new in {"# Delivery16": "# Delivery 16", "Accepted delivery15b": "Accepted delivery 15b", "same16 physical": "same 16 physical", "equal44px": "equal 44px", "at0.": "at 0.", "allowance is128": "allowance is 128", "total256-character": "total 256-character", "Default/editable1000": "Default/editable 1000", "respectively4/5/8": "respectively 4/5/8", "all708×64": "all 708×64", "PASS,0warnings/errors,6.70s": "PASS, 0 warnings/errors, 6.70 s", "PASS40/40": "PASS 40/40", "PASS12/12": "PASS 12/12", "all16 allocated": "all 16 allocated", "A1one-exemplar": "A1 one-exemplar", "Actual128-character": "Actual 128-character", "and129-character": "and 129-character", "Administrator3/Superuser4": "Administrator 3/Superuser 4", "default1000": "default 1000", "PASS88": "PASS 88", "|10/10": "|10/10", "replies,22": "replies, 22", "there are27": "there are 27", "transcripts,239": "transcripts, 239", "calls,236": "calls, 236", "and3 retained": "and 3 retained", "with3": "with 3", "frozen16": "frozen 16", "only16": "only 16", "with16": "with 16", "source:220": "source: 220", "Source:220files,156": "Source: 220 files, 156", "Publication:76 files": "Publication: 76 files", "Tools:66 files": "Tools: 66 files", "SDK2.4": "SDK 2.4", "NekoLib1.4": "NekoLib 1.4", ".NET9": ".NET 9", "only four": "only four", "5000ms": "5000 ms", "7500ms": "7500 ms", "Idle300s": "Idle 300 s", "sync120s": "sync 120 s", "from92→102": "from 92→102", "was96": "was 96", "and7 movements": "and 7 movements", "changed1→2": "changed 1→2", "of5": "of 5", "changed0→1": "changed 0→1", "was98": "was 98", "movements9": "movements 9", "reaching102": "reaching 102", "Delta1": "Delta 1", "were0": "were 0", "before transfer": "before transfer", "product predicate": "product predicate"}.items():
    content = content.replace(old, new)
report.write_text(content, encoding="utf-8")
assert read(owner / "declared-effects-and-provider-preservation.json")["Passed"]
assert read(owner / "readonly-evaluation-results.json")["Passed"]
shutil.copytree(owner, packet / "evidence", dirs_exist_ok=True)
source = read(packet / "source-manifest.json")
with zipfile.ZipFile(packet / "reviewed-source.zip") as archive:
    assert len(archive.infolist()) == len(source) == 220
    for row in source:
        assert hashlib.sha256(archive.read(row["Path"])).hexdigest().upper() == row["Sha256"] == digest(repo / row["Path"])
for name, directory in [("output-manifest.json", repo / "work/desktop-publish/fresh-demo-delivery-20261128-16"), ("mcp-tools-manifest.json", repo / "work/desktop-publish/fresh-demo-tools-20261128-16-final")]:
    for row in read(packet / name):
        assert (directory / row["Path"]).stat().st_size == row["Bytes"] and digest(directory / row["Path"]) == row["Sha256"]
provider_modules = [{"Path": name, "Bytes": (repo / "work/desktop-publish/fresh-demo-delivery-20261128-16" / name).stat().st_size, "Sha256": digest(repo / "work/desktop-publish/fresh-demo-delivery-20261128-16" / name)} for name in ["DungeonMarketplace.Core.dll", "DungeonMarketplace.Persistence.dll", "DungeonMarketplace.Integrations.dll"]]
summary = read(owner / "qualification-summary.json")
write("qualification-summary.json", summary)
write("provider-final-binding.json", {"Passed": True, "Scope": "File-only reconciliation of already captured SELECT-only provider exports; no provider/runtime reopened after freeze.", "Evidence": "evidence/declared-effects-and-provider-preservation.json", "EvidenceSha256": digest(owner / "declared-effects-and-provider-preservation.json"), "Assertions": 88, "OwnerStockMovements": 2, "FinalClosedOwnerF5": {"Accounts": 6, "Ledger": 7, "LedgerSum": 966, "Movements": 9, "LocalEvents": 102, "ExactSqlReceipts": 102}, "FinalClosedOwnerE313": {"Accounts": 213, "Ledger": 4, "LedgerSum": 3037, "Movements": 16, "LocalEvents": 342, "ExactSqlReceipts": 342}, "CorePersistenceIntegrations": provider_modules})
manifest = [entry(path) for path in sorted((packet / "evidence").rglob("*")) if path.is_file()]
write("evidence-manifest.json", manifest)
names = ["REPORT.md", "source-manifest.json", "source-delta-from15b.json", "output-manifest.json", "output-delta-from15b.json", "mcp-tools-manifest.json", "reviewed-source.zip", "freeze.json", "runtime-handoff.json", "tested-publication-binding.json", "provider-final-binding.json", "qualification-summary.json", "evidence-manifest.json"]
seal = {"Schema": "DungeonMarketplace.OwnerPacketSeal/1", "Utc": datetime.now(timezone.utc).isoformat(), "Status": "OWNER_PACKET_SEALED_FOR_INDEPENDENT_REVIEW", "SourceFiles": 220, "PublicationFiles": 76, "McpToolsFiles": 66, "EvidenceFiles": len(manifest), "McpCalls": summary["Totals"], "FinalF5CallsPassed": 40, "FinalE313CallsPassed": 12, "Scope": "Source/app/tools frozen and root-controlled runtime transferred earlier; owner report/evaluation/evidence work only afterward. Independent acceptance pending. Older accepted/rejected/intermediate references and all failed attempts retained.", "Bindings": [entry(packet / name) for name in names]}
write("packet-seal.json", seal)
print(json.dumps({"Seal": str(packet / "packet-seal.json"), "Schema": seal["Schema"], "SealSha256": digest(packet / "packet-seal.json"), "ReportSha256": digest(report), "EvidenceFiles": len(manifest), "EvidenceManifestSha256": digest(packet / "evidence-manifest.json"), "SourceArchiveVerified": 220, "AppVerified": 76, "ToolsVerified": 66}, indent=2))
