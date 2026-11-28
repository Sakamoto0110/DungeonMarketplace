"""Read-only source/trace/file comparison; no consumer/provider execution."""
import datetime
import hashlib
import json
import pathlib

ROOT = pathlib.Path(r"C:\Users\Nekovih\dev\DungeonMarketplace")
WAVE = ROOT / "qualification/desktop/catalog-allocation-20261128-01"
PHASE = WAVE / "normal-smoke17"
def read(path): return json.loads(path.read_text(encoding="utf-8-sig"))
def sha(path): return hashlib.sha256(path.read_bytes()).hexdigest().upper()
def time(value): return datetime.datetime.fromisoformat(value.replace("Z", "+00:00"))
base = read(ROOT / "qualification/coordination/catalog-allocation-20261128-01/prepared-baseline-before17-qa.json")
old = pathlib.Path(base["PrivateBackupRoot"])
normal = pathlib.Path(base["Root"])
ownership = read(PHASE / "launcher-ownership.json")
launch = read(PHASE / "launch-record.json")
traffic = read(PHASE / "serial-lifecycle.json")
binding = read(PHASE / "startup-runtime-binding.json")
source = ROOT / "src/DungeonMarketplace.Integrations/Devices/SerialControllerAdapter.cs"
composition = ROOT / "src/DungeonMarketplace.Desktop/Runtime/Composition/DemoRuntime.cs"
checks = []
def check(id, value, actual=None):
    checks.append({"Id": id, "Passed": bool(value), "Actual": actual})
    if not value: raise AssertionError(id)
check("owned-emulator42044-captured", ownership["EmulatorPid"] == 42044 and ownership["EmulatorStoppedAfterFamilyClosed"])
check("mapped-unchanged-Integrations", any(row["Module"] == "DungeonMarketplace.Integrations.dll" and row["Sha256"] == "6FCE02057C404454409E894E36100B06EE3EB0DDFE1A684B9BD2CD4EA61B9DB4" for row in binding["MappedConsumerModules"]))
source_manifest = {row["Path"]: row for row in read(WAVE / "final17/source-manifest.json")}
check("frozen-consumer-source-matches", sha(source) == source_manifest[source.relative_to(ROOT).as_posix()]["Sha256"] and sha(composition) == source_manifest[composition.relative_to(ROOT).as_posix()]["Sha256"])
check("four-records-only-Probe", len(traffic) == 4 and all(row["Traffic"]["Purpose"] == "Probe" and row["Traffic"]["AttemptId"] is None for row in traffic))
differences = []
for board, name, expected_fields in [("PCB-A", "pcb-a-journal.json", {"Anchor", "DirtyUtc", "Attempt"}), ("PCB-B", "pcb-b-journal.json", {"Anchor", "DirtyUtc"})]:
    a = read(old / name); b = read(normal / name)
    changed = {key for key in set(a) | set(b) if a.get(key) != b.get(key)}
    check(board + "-same-field-set", set(a) == set(b))
    check(board + "-only-exact-probe-fields-change", changed == expected_fields, sorted(changed))
    # Direct consequence of Dirty(link,"Readiness",null) followed by Clean(link).
    expected = a.copy(); expected.update(Anchor=b["Anchor"], DirtyUtc=b["DirtyUtc"], Attempt="", Dirty=False, Kind="CleanOrderedBoundary")
    check(board + "-complete-json-equals-probe-transition", b == expected)
    check(board + "-clean-state-preserved", not a["Dirty"] and not b["Dirty"] and a["Kind"] == b["Kind"] == "CleanOrderedBoundary")
    parts = b["Anchor"].split(":")
    old_parts = a["Anchor"].split(":")
    check(board + "-new-owned-anchor-exact-pid-release", len(parts) == 4 and parts[0] == "owned-emulator" and int(parts[1]) == ownership["EmulatorPid"] and parts[3] == "6b84a438463833ad76438ac0f63c675b8f6f2945ad9da16c8b64e922638c5477")
    start = datetime.datetime(1, 1, 1, tzinfo=datetime.timezone.utc) + datetime.timedelta(microseconds=int(parts[2]) // 10)
    check(board + "-new-anchor-after-old-no-regression", int(parts[2]) > int(old_parts[2]) and time(b["DirtyUtc"]) > time(a["DirtyUtc"]) and start > time(a["DirtyUtc"]))
    rows = [row["Traffic"] for row in traffic if row["Traffic"]["BoardId"] == board]
    check(board + "-one-identity-TX-RX-in-order", len(rows) == 2 and [row["Direction"] for row in rows] == ["TX", "RX"] and time(rows[0]["Utc"]) < time(rows[1]["Utc"]))
    check(board + "-launch-anchor-dirty-TX-RX-order", time(launch["Utc"]) <= start <= time(b["DirtyUtc"]) < time(rows[0]["Utc"]) < time(rows[1]["Utc"]))
    expected_hex = "5359532049443B" if board == "PCB-A" else "A55A020012908F"
    check(board + "-identity-request-only", rows[0]["Hex"] == expected_hex)
    check(board + "-last-address-duration-diagnostic-unchanged", all(a[key] == b[key] for key in ["LastAcceptedAddress", "LastAcceptedDurationMs", "DiagnosticUntilUtc", "DiagnosticOwner", "Version", "BoardId", "Port"]))
    differences.append({"File": name, "BeforeSha256": sha(old / name), "AfterSha256": sha(normal / name), "ChangedFields": {key: {"Before": a.get(key), "After": b.get(key)} for key in sorted(changed)}, "AnchorStartUtcFromTicks": start.isoformat(), "IdentityTraffic": rows, "DirtyToTxMs": (time(rows[0]["Utc"]) - time(b["DirtyUtc"])).total_seconds() * 1000})
for name in ["installation.json", "fresh-demo.dpapi", "identity.dpapi"]:
    expected = next(row["Sha256"] for row in base["Files"] if row["Path"] == name)
    check("configuration-identity-unchanged-" + name, sha(normal / name) == sha(old / name) == expected)
result = {"Passed": True, "Checks": checks, "JournalTransitions": differences,
    "SourceBinding": [{"Path": str(source), "Sha256": sha(source), "Lines": "24-39 ProcessSerialAnchor validates process/start/hash and builds EvidenceId;134-152 Probe gate -> open -> Dirty(Readiness,null) -> identity TX/RX -> typed validation -> Clean;263-271 Persist/Dirty/Clean"}, {"Path": str(composition), "Sha256": sha(composition), "Lines": "87 creates owned ProcessSerialAnchor;95 recovery;99 RefreshHardware;109-113 PCB-A/PCB-B ProbeAsync;115-120 existing120s sync loop"}],
    "GuardFailurePreserved": {"Result": "FAIL", "OriginalCriterion": "All five non-DB files must have unchanged hashes", "Actual": "Both mutable protocol journals changed; configuration/identity/installation metadata did not", "Classification": "Overbroad preservation assertion for a normal startup that must establish a new verified emulator anchor. No restore/repair/retry or second session."},
    "Conclusion": "Mapped frozen consumer source plus exact owned release PID/hash, complete journal field comparison and ordered TX/RX timestamps bind the observed changes to normal readiness Probe persistence. The previous PCB-A Attempt correlation is cleared by the explicit null Readiness argument; persisted financial AttemptRow records remain unchanged by the separate full-row proof. No other journal field changed or timing regressed.",
    "Limits": "Source/trace/persisted-file causality, not a new instrumented private-call stack or intermediate dirty-state capture. Final Clean state and typed identity response order are observed; no native LED/physical actuation claim. No provider/runtime was executed for this diagnosis."}
(PHASE / "journal-lifecycle-analysis.json").write_text(json.dumps(result, indent=2) + "\n")
print(json.dumps({"Passed": True, "Checks": len(checks), "ChangedFields": {row["File"]: list(row["ChangedFields"]) for row in differences}, "ConfigIdentityUnchanged": True, "NoOtherJournalChangesOrRegression": True, "ReportSha256": sha(PHASE / "journal-lifecycle-analysis.json")}))
