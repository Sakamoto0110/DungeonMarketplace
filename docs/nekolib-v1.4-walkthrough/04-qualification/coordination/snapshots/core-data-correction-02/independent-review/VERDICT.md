# Independent CORE-SYNC-001 correction verdict

Reviewer: `/root/independent_judge`. Contract: `dmp-contracts/1.2.1`. Exact candidate: `work/core-data-publish/core-sync-fix-attempt-02`.

**PASS for the correction and reviewed headless T06 scope. CORE-SYNC-001 is resolved in this candidate; no blocking finding remains. Coordinator acceptance is still required. Real transport, native UI and full application release are not qualified by this verdict.**

## Independent results

The exact published runner exited 0 with RunComplete=true, ExpectedCases=27 and **27/27 PASS** in `qualification/core-data/judge-core-fix-20261124-01/results.json`. The original 26 real-ACE/SQL cases passed again with their documented board/source/clock substitutions. No product restore, build or publish occurred.

| Blocked streams | Explicit ticks to independent ACK | Maximum tick ms | Concurrent read ms | Actual admission ms | Repair wrap ticks |
|---|---|---|---|---|---|
| 4096 | 33 | 4319 | 36 | 390 | 1 |
| 4095 | 32 | 4214 | 42 | 362 | 2 |

The backlog used real ACE and a substitute receipt sink, with real SQL used for legitimate fixture seed/catalog only. Blocked identities/bytes were preserved; continuous tails stayed outside the old watermark; original retry preceded its child. Lease expiry, cancellation and background scheduler-context checks passed. These explicitly invoked ticks are not a two-minute wall-clock result; normal cadence remains 120 seconds.

The separate judge harness passed all **three focused 129-stream cases** (`focused-run-01.json`):

- A group spanning the 128 discovery budget remained wholly pending after its first tick. Cancellation preserved it; resumed inspection committed one complete 129-event lease/send/ACK outside the local transaction. An appended tail waited for the next round, with original IDs/versions/payloads unchanged.
- An active whole-group lease changed between ticks was preserved without sending or partial reclaim.
- A previously checked predecessor changed through a direct fixture-only fault blocked the entire final claim, with zero sends or partial leases. Normal product commands never unsend terminal ACK history.

Focused dependencies were real ACE, exact corrected Core/Persistence DLLs and a substitute receipt sink; no SQL, financial effect, hardware or GUI was exercised there. Only this separate judge harness was compiled. Source/project are archived under `reproduction/`.

## Assessment and integrity

Finite keyset rounds, stable watermarks, bounded metadata/frontier reads and whole-group atomic revalidation address the old fixed-prefix starvation and long gate hold. GetStatus uses aggregates; the scheduler starts outside the constructor caller's context. Discovery budget and additional atomic-claim work are correctly distinguished. The finite three-tick repair assertion matches exact budget exhaustion; the retained failed attempt-01 was not relabeled.

All 45 compilation inputs, 47 published files and 32 packet artifacts matched before/after verification. Five Core DTO/schema inputs remain unchanged from the prior candidate. All four frozen binaries and reviewed source stayed unchanged; digests are in `freeze-before.json` and `final-integrity-and-closure.json`. The focused harness reported Core SHA-256 `8143BF25F545E0A859D1AE9D41AD38BF43A58591BF229ED2D05E5068E4A63830` and Persistence `8D09D94B14B9B30B3D947703C6FFB226A9B8C58022F814BB753BD6B77574ED5E`.

A subsequent read-only reopen of the canonical executable observed .NET 9.0.22/x64, PID 19820 and exit 0 without migration/window. It is a separate runtime observation, not the campaign PID. Closure reports zero runtime SQL sessions, owned processes and ACE locks, with shared SQL running. No background reviewer writer remains.

The prior failing verdict, slow reproduction, unattributed first-fixture observation and correction attempt-01 remain preserved. Largest legitimate group/native provider latency is not hard real-time; repeated reconstruction can postpone volatile scan progress. Native WPF, live API/media, COM/emulator, supervision/fault and full F/B/X acceptance remain separate gates. Preventive isolation is NOT ESTABLISHED; complete independent read-audit coverage remains UNKNOWN. Only the coordinator accepts T06 and opens the next integration wave.
