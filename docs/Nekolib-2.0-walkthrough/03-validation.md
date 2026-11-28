# Validation and its limits

## Required dependency gate

Executed at `C:\Users\Nekovih\dev\DungeonMarketplace`, before the resumed tests:

```powershell
dotnet restore DungeonMarketplace.sln --force-evaluate --no-cache --source https://api.nuget.org/v3/index.json -v minimal
dotnet list package --include-transitive
```

The [complete console output](evidence/dotnet-list-package-include-transitive.txt) is included again in the final report. [Package gate](evidence/package-gate.json):23 direct references and45 total NekoLib rows, including 22 transitive rows, all resolved exactly 2.0.0. [Provenance](evidence/package-provenance.json) records all 15 unique downloaded packages, their NuGet.org source, content hashes, archive SHA256 and repository metadata. Both the published app and Sidecar dependency graphs contain only 2.0.0 NekoLib packages.

## Compilation

Both original 1.4 and migrated2.0 complete Release solution builds succeeded with zero warnings and errors. The Windows x64/.NET9/SDK 9.0.319 target is unchanged. No removed QueryBuilder overload was used by this consumer; the existing experiment already uses structured predicates. No business API call rewrite was necessary.

## Baseline failures retained

The exact five selected fresh-install cases failed on 1.4 before package edits and failed with identical safe errors/assertions on 2.0. See [comparison](evidence/baseline-comparison.json) and the two complete result files.

| Case |1.4 baseline |2.0 migration | Classification |
| --- | --- | --- | --- |
| B02-WELCOME | FAIL | FAIL | SQL receipt/projection assertion; unchanged, cause not established in this migration. |
| B03-ACCOUNT-CREATE | FAIL | FAIL | SQL convergence assertion; unchanged, cause not established here. |
| X17-PARTIAL | FAIL | FAIL | Stops at Import forbidden; fixture uses Administrator while current Import requires Superuser. |
| I-CATALOG-ROWS | FAIL | FAIL | Same stale import authorization context. |
| I-HTTP-FIXTURES | FAIL | FAIL | Stops before intended HTTP path; cannot be counted as HTTP coverage. |

These are not five passing tests, and identical failures are not proof that every 2.0 behavior is correct. Repairing the old harness and deferred database maintenance were not folded into this package migration.

## Separate package-bound checks

- [HTTP/telemetry probe](evidence/adoption/regressions.json): actual new consumer DLLs are hash-bound to the publication. Six captured deterministic HTTP requests preserve Accept, Accept-Language, language query and spell-level query; Fulfilled/FailedNoEffect/Unknown retain Succeeded/Failed/Unknown telemetry. This uses substituted HTTP/commit observations, not the failing baseline's blocked import path.
- [QueryBuilder probe](evidence/adoption/query.json): structured and raw parameterized SELECTs agree in real ACE and SQL sessions, including reversed parameter enumeration, repeated reads and absent identity. Zero DML/hardware actions. No broad production-query rewrite.
- [Codecs](evidence/codec-results.json): existing consumer codec checks passed; this is not physical hardware acceptance.

## Actual WPF, Pipes and Sidecar2

[Runtime checks](evidence/runtime-checks.json) pass14 explicit checks and preserve 27 complete selected business row sets. The actual SDK executed29 calls:28 met their expected outcomes, and one preserved harness precondition failure requested sync on Supervision. The operation was refused before execution; navigating to Sincronização and issuing the command there succeeded with pending0/conflicts0.

Observed: Idle startup; existing Superuser login; Allocation/API role routes; real 237-item API discovery; actual NekoLib history Back; real account-dialog opening/cancel; existing customer login; disabled customer System/API denial; signout to Idle; normal close. No purchase, import, replenishment, credit, allocation Save or actuation was requested.

The first attachment was rejected before any SDK command because the client-side lease-root allowlist lacked the new migration directory. Both allowlists now name that one directory; existing marked-fixture/path/SHA256/MVID guards remain. The original rejection is retained in the journal. This is consumer qualification plumbing, not an upstream Pipes failure.

[Live module bindings](evidence/live-module-bindings.json) show18 actual loaded NekoLib DLL rows across the app and Sidecar, all assembly version 2.0.0.0. [Ping/Status](evidence/watchdog-status.json) were read through the documented2.0 public Watchdog API. [Closure](evidence/runtime-closure.json) observes actual exit0, closed app/Host family, stopped owned emulator, zero workers/providers/scroll registrations, no lease/ACE sidecar, and shared SQL still running. Stop acceptance is not substituted for process exit.

Three protected fixture files remained byte-identical. Provider exports remain private under `work/nekolib2-migration/private`; no prepared normal store, key rotation, old-installation upgrade or server stop occurred.

## Visual and remaining limits

The original native frame is1080×1872 at origin(2560,-348), on the monitor containing physical(2700,-200). Computer Use only observed/captured it; all functional actions used MCP. The normal launcher keeps development tools/MCP off.

![Migrated WPF supervision](evidence/native/nekolib2-supervision.jpg)

This migration does not newly qualify actual withdrawals/D10/credit mutations under2.0, real PCB/touch/LED behavior, a new 300-second inactivity wait, absolute session lifetime, minidump/crash/restart fault injection or net481. Existing no-native-dump and InputOnly policy remain intact; no absolute session lifetime was enabled. Historical36-case/1.4 verdicts retain their own scope.
