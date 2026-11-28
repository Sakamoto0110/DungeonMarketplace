# Independent Core/Data verdict

Date: 24 November 2026. Reviewer: `/root/independent_judge`. Reviewed contract: `dmp-contracts/1.2.0` and its final amendment history. Canonical product: `work/core-data-publish/core-data-final-20261124-02`.

**Verdict: T06 NOT ACCEPTED. Do not release the Core/Data gate to real transport work yet. The independent replay of the existing 26 cases passed, but an additional real-ACE backlog reproduction confirmed one P2 defect in sender fairness and transaction duration.**

## Confirmed finding

### CORE-SYNC-001 — P2 — Fixed pending scan starves later independent groups and holds the local transaction

Location: `src/DungeonMarketplace.Persistence/SyncService.cs:35-44`, with the terminating branch at line 55.

Each claim restarts at `SELECT TOP 4096 ... State=0 OR State=1 ORDER BY EventSeq`. It examines candidates and their dependencies inside `AccessStore.WriteAsync("ClaimOutbox", ...)`. If every candidate in this fixed window is blocked by an earlier quarantined event, the claim returns an empty group and the tick stops. Neither this tick nor a later tick advances a scan cursor. An eligible independent group beyond that window is never examined. Increasing TOP merely moves the failure threshold.

The confirming fixture uses the exact frozen Core/Persistence DLLs, real ACE 16 x64 and the actual SyncService. It contains 4096 distinct blocked streams. Each has a quarantined State3/version1 parent and a pending State0/version2 child, distinct transaction IDs and no lease/backoff. An independent one-event group follows them. The sender's first pending window contains only the 4096 blocked children. This is an explicitly synthetic outbox qualification fixture, with no financial effects or hardware. The remote sink is a substitute that records calls and returns matching receipts.

| Fixture | Observed result |
|---|---|
| 4096 blocked children, independent EventSeq8193 | Two ticks left the independent event State0 and pending count4097 unchanged; zero remote calls. Every child has its earlier conflicting parent and the independent group is outside the current window. |
| Control with 4095 blocked children | Independent group reached State2; exactly one remote call. All earlier quarantines and descendants remained retained. |
| Tick duration | Blocked ticks 19632/19190 ms; control 39381 ms, because it scans again after sending the independent group. |
| Explicit concurrent read | After a further tick had run for 1 s, ActiveTransactions was 1. GetStatusAsync waited 16976 ms; the tick took 18099 ms. This is local service/gate backpressure, not a native-UI responsiveness test. |

Evidence: `backlog-repro-02.json`, `backlog-preconditions-02.json`, `backlog-gate-01.json`, and `reproduction/Program.cs`. Source/managed binary hashes were checked before and after. The full original 26-case PASS remains valid for its tested fixtures; it did not exercise this backlog threshold.

Required correction: bound the amount of candidate/dependency work per local transaction, and preserve fair progress past blocked groups across scans/ticks. Keep full groups, original event bytes/identities, conflict evidence, stream ordering and local authority intact. Add a regression with an independent group behind at least 4096 blocked descendants, plus a concurrent-read/admission responsiveness assertion. Do not split an atomic group or resolve a physical Unknown to clear the queue. Return the correction to the sole Core/Data owner and independently replay the corrected output before opening the transport gate.

## Independent replay and preserved results

The unchanged canonical executable was invoked directly from the project root with the fresh RunId `judge-core-replay-20261124-01`; no product restore/build/publish occurred. It completed 26/26 PASS, creating only dedicated marked SQL resources, DPAPI fixture credentials and assigned judge-prefix evidence. Result: `qualification/core-data/judge-core-replay-20261124-01/results.json`. SQL database: `DungeonMarketplace_CoreData_39e4da3596b3`; runtime login: `dmp_core_39e4da3596b3`.

The source/test review checked assertions behind the PASS output. Convergence tests compare every local event's exact bytes/hash/group/version and normalized ledger, holds, purchases, units, attempts, resolutions, audits, movements and affected slots against actual SQL rows. They also compare stream versions, rather than accepting queue length alone.

- Identity: duplicate/replayed public signup retains one 1000-credit effect per account; two Ana accounts retain separate usernames/emails and salted verifiers; username-only login and role denials pass. New PBKDF2-SHA256 uses 600000 iterations. This replay measured 73/66/63 ms, median 66 ms, without password-clock acceleration; an existing 120000-iteration changed verifier and downgraded staff role were verified and preserved.
- Keys: actual CurrentUser DPAPI paired backup/restore, canonical protected-email collision, versioned encryption/index rotation, failed-candidate recovery and missing-version fail-closed checks pass. Production retirement/reset/disaster policies remain open.
- Claims/startup: real ACE unique username, email index, effect, physical board/address, stream version, attempt and hold constraints pass; SQL rejects physical aliases. A same-terminal copied path is denied. Actual owned passive-child termination exercises abandoned global mutex acquisition, and a fresh Marketplace performs startup recovery. Full cross-user/multi-host exclusion and dispatch-time process-fault integration remain unqualified.
- Fulfillment: original partial Spring trace yields posted 990/held 10/available 980, then original-price D10 settlement yields 980/0/980 and onHand 1, with two substitute actuation commands total. Current price 99 does not replace the original 10-credit hold. All resolver roles/outcomes, wrong enum, missing reason/evidence, hash/content/attempt mismatch, contradictory witnesses, replay/conflict and Locker-contents negatives pass. Arbitrary finance/refunds remain admin/superuser-only.
- Concurrency/lifetime: real wallet/slot races, exact Int64 storage, overflow rejection without degradation, local precommit/post-send failures, own-history isolation, bounded linked refunds, UI detachment, recovery exclusion and managed shutdown/late-ACK isolation pass. Faults and board timing are injected/accelerated seams; native provider hangs and WPF lifecycle are not established.
- Sync: existing SY01-SY10, malformed/unsupported payload and caller-mutation cases, real lost-ACK receipt replay, group rollback, quarantine/original audited retry, bounded configured group/event counts, high watermark, nonoverlap and separate catalog cache pass in the existing fixtures. CORE-SYNC-001 limits the broader independent-stream/bounded-work acceptance. SQL runtime credentials have no sysadmin/db_owner/CREATE TABLE or historical-ledger UPDATE/DELETE permission. No shared SQL shutdown occurred.

ACE and SQL are real dependencies. Board/acknowledgement, external catalog source and cycle/lease time are substitutes where exercised. The normal scheduler property is 120 seconds; timer execution uses an explicit 10 ms qualification override. No COM, emulator, live D&D HTTP/image, native GUI or Watchdog campaign ran in this review. No real actuation occurred. Full F/B/X application/release acceptance remains open.

## Integrity, contract chronology and runtime

All 44 final compilation/package inputs, 47 published files, 54 packet artifacts and 11 final schema/contract entries matched the closed manifests. The three coordinator-supplied packet digests matched. All four frozen binaries and the reviewed source/DDL remained unchanged after the suite and extra harness. An exact 44-file source copy is retained under `reviewed-source/` so the reviewed candidate can be reconstructed after correction. Commit-record text matches its compiled source; normalized DDL, decimal binding, physical claims, typed event projections, authorization and asynchronous transaction mappings were reviewed. The initial candidate freeze and superseded attempts remain retained; the final amendment document distinguishes their changes instead of claiming old hashes still matched.

| Frozen file | SHA-256 |
|---|---|
| DungeonMarketplace.Core.dll | 8143BF25F545E0A859D1AE9D41AD38BF43A58591BF229ED2D05E5068E4A63830 |
| DungeonMarketplace.Persistence.dll | A526C0BD1312F0A7E6EBAA2D12E30B4DF6381913FB670CE5411F950B5D072703 |
| DungeonMarketplace.Core.Data.Tests.dll | 432279689B336B45F080B1240CFDB94FF7A615E1FBA6BA7D6933F5EDBE22C3F6 |
| DungeonMarketplace.Core.Data.Tests.exe | 247422B6A9F349364F45C02CB6D9A0CB8B2BD6999863F8514FEF3DA29A995E00 |

A separate read-only reopen of the same canonical executable observed PID 20180, actual loaded coreclr 9.0.22, native x64 and exit 0, with no migration/window. It is explicitly a subsequent observation, not the original campaign PID. The additional judge harness also ran on .NET 9.0.22/x64 and reported the exact Core/Persistence hashes above. Only this separate judge harness was compiled; product outputs were never rebuilt.

## Retained additional attempt and limits

The first extra harness used one long stream. It recorded `Reproduced=false`: a descendant at version 2502 unexpectedly became eligible in that synthetic fixture, allowing the independent group into the next window. Direct ACE, literal and gateway predecessor queries showed the same observation, while isolated first-row predicates were true. No cause or vendor defect is attributed. `backlog-repro-01.json` and `backlog-inspect-*.json` remain retained. The confirming attempt uses distinct streams with versions 1/2 and verified parents, isolating the fixed-window issue from that numeric/query observation. The initial concurrent-read probe ran before the long claim and is not used as a gate-blocking proof; `backlog-gate-01.json` is the deliberate delayed-read measurement.

Prior implementation failures, decimal-binding corrections, the staff-fixture ordering failure and the superseded 120000-profile run remain unchanged. No failed attempt was recast as a pass. Complete independent read-audit/compliance coverage remains UNKNOWN and preventive isolation NOT ESTABLISHED. Only new consumer source and permitted docs/metadata were read; no external implementation, SourceLink/PDB or decompilation was used.

## Closure and disposition

The replay, passive runtime observer and judge harness exited. SQL closure reports zero runtime sessions, no owned Marketplace/Host processes and shared SQL still running. The additional judge directories have no ACE lock files or owned harness processes. Product/source hashes remain unchanged. No ongoing reviewer writer or child agent remains after packet closure.

The coordinator should return CORE-SYNC-001 to the same owner, preserve this candidate and its 26 PASS results, and hold T06/real-transport release until correction and independent regression validation. The remaining API/COM/WPF/operations/fault/media and policy gates retain their existing classifications.
