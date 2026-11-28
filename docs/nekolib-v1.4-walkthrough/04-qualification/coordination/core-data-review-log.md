# Core/Data incremental coordinator review

Active owner: consumer_owner. Scope: qualification/coordination/next-core-wave.md. Implementation is in progress; this is not an acceptance verdict.

## Observations and requested corrections

| Item | Observation | Status |
|---|---|---|
| Physical slot uniqueness | Initial SlotRow lacked board/address unique claim. Require ACE (BoardId,Address) and SQL (TerminalId,BoardId,Address), with direct alias rejection. | Indices now present in both DDL files; runtime constraint test pending. |
| Failed rollback | IsDegraded was set only after Rollback. A rollback failure could skip inhibition. | Source now marks degraded before generic rollback, contains secondary failures and sanitizes rollback errors for validation/cancellation paths. Campaign proof pending. |
| Synchronous session read | GetSession called asynchronous store.ReadAsync(...).GetAwaiter().GetResult(), which can deadlock WPF when a background transaction owns the gate. | Requested nonblocking runtime snapshot; persisted authorization remains async inside protected transactions. Pending source confirmation. |
| Remote audit/reconciliation history | Initial SQL/ProjectionPacket omitted safe Attempt/Resolution/Audit projections required for reporting. | Requested safe actor/outcome/time/reason/evidence-digest projections and immutable financial/history comparisons. Pending. |
| Password work factor | Initial PBKDF2-SHA256 fixed 120000 iterations. Handoff requires profiled work factor and persisted parameters/version. | Requested timing/default rationale and distinction from test-only acceleration; lifecycle still unqualified. |

## First real slice

Worker materialized contracts/v1.2.0 and normalized physical schemas. Core/Persistence/headless runner build-01 passed with zero warnings/errors. work/core-data-slice-01/slice.json records one account, one ledger entry, two grouped outbox events and posted/available=1000, held=0 on .NET 9.0.22 against real ACE. This is a first slice, not the full Core/Data acceptance.

## Required continuation

Complete the entire active ticket and get an independent replay before enabling real actuation. Then continue actual NekoLib.Http/D&D catalog/cache and NekoLib.Devices/codec/paired COM/repaired emulator integration, full WPF/Mvvm/Navigation/operations and supervision/fault campaign. The final independent judge must classify F01-F15, B01-B07, X01-X17 and the ten sync rows. Keep actual vs substitute vs built-only vs blocked outcomes separate. Only external video playback may remain media-blocked without preventing accessible fallback. Preserve open policy/data/artwork gates explicitly.

The original owner directly authorized final consolidated reporting to source chat 01a20f2b-4f8e-73c0-99e8-c6c6c42916ba on host local; that authorization was verified through read_thread. A transfer-acceptance progress report has already been sent; final implementation/judge report is still due. Do not finish with only the foundation or active workers.

Preventive isolation NOT ESTABLISHED; complete independent read-audit UNKNOWN. Sole code executor plus independent review remains required. Other-project sources remain forbidden. All code/docs English; product UI Portuguese. Every visible Marketplace launch/replacement must start physically at 2700,-200 and only one Marketplace window at a time. No upstream 168 cases, shared SQL stop, external project changes, push or publication.

## Additional service review requests

- Inventory operation fingerprint initially serialized the complete InventoryCommit including transient SessionId. Requested persisted actor ID plus business payload, excluding session capability, so a same-user retry after re-login/restart preserves operation identity. Apply the same rule to purchase/resolution.
- Checked input arithmetic inside AccessStore callbacks was being caught/wrapped as a local-store failure before the outer ResultAsync OverflowException handler could see it. Concrete cases: stock 1 plus Int32.MaxValue; posted 1000 plus Int64.MaxValue. Requested validation rejection with no effects and no healthy-store degradation, with direct negative tests.
- Current GetSession source still showed sync-over-async at the last inspection; correction remains pending. All these are in-progress review requests, not a final judge finding.

## Fulfillment and receiver follow-up

- Confirmed synchronous GetSession was replaced with in-memory snapshot and an async RefreshSessionAsync path in later source; runtime UI proof remains for Desktop wave.
- Requested bounded application shutdown lifetime (not UI cancellation), release of only never-started units, marker/Unknown preservation on possible-send, and a guard against RecoverAsync racing active dispatch workers. Current earlier DisposeAsync awaited all workers indefinitely; a 1000-unit Spring request could take ~2500 seconds. Pending.
- Requested invalid ResolutionOutcome enum rejection; later source now calls Enum.IsDefined before resolving. Runtime negative pending.
- Requested explicit event schemaVersion=1 and permanent conflict for unsupported versions/malformed null collections. Original envelope requires schema versioning.
- Requested defensive snapshot of batch/list/payload bytes at remote port entry before asynchronous waits and a caller-mutation negative, preventing hash/apply byte aliasing.
- SqlEventSink now has full-group duplicate receipt identity checks and immutable ledger/movement/resolution/audit comparisons; actual real SQL replay/failure evidence is still pending.

## Real-store milestone and sync bounding

wave-core-attempt-03/results.json passed B02-WELCOME and X17-PARTIAL against real ACE/SQL with substitute board/source and accelerated clock. Partial trace retained exactly 2 actuation commands: posted990/held10/available980 before D10; posted980/held0/onHand1 after Operator resolution at original price10 despite price99. SQL ledger had three rows and pending/conflicts cleared. Earlier attempts 01/02 are retained; the worker corrected explicit ACE DECIMAL(19,0) parameter binding.

Worker reports source fixes for session-safe operation hashes, input overflow without degradation, enum checks and bounded shutdown/recovery guards. Full campaign and independent verification remain pending.

Requested sync follow-up: configured max groups/events per tick consistent with atomic groups; producer/receiver group maximum agreement for bulk catalog/recovery; audited authorized retry of original quarantined event bytes after approved repair, preserving original event/receipt/local finance history. Product cannot rely solely on direct SQL edits in a test harness to unblock quarantine. This follows sync cases 8/10.

## Canonical run in closeout

core-data-final-20261124-01/results.json reports 26/26 PASS on the published headless runner. wave-core-campaign-01 retained its single I02-STAFF fixture-order failure (stock setup used the deliberately downgraded operator); campaign-02 fixed setup before downgrade and passed 25/25 without weakening authorization. Final run adds T03-SCHEMA incompatibility/conservation and persisted evidence-hash negatives.

Worker is closing final-report/contract amendment/source+managed DLL manifests. Do not release next integration assignment until the packet is closed and the independent judge replays it. A fresh judge run can be assigned its own `qualification/core-data/judge-*` and `work/core-data/judge-*` namespace if the immutable runner's output roots are fixed; otherwise use its supported explicit output arguments. Never modify prior run files to accommodate reviewer output paths.

Prepared subsequent assignment: qualification/coordination/next-integration-wave.md. It is not active yet. This covers real Http/catalog/provenance/cache and Devices/codecs/paired COM/repaired emulator; full product Desktop/operations/fault wave follows. Preserve all accepted source snapshots before evolving source again.

## Final password-parameter correction

Coordinator reviewed actual password-profile.json: PBKDF2-SHA256 at 120000 iterations measured 12-13 ms. Requested 600000 for newly generated credentials, retaining old stored-parameter verification and preserving changed seed passwords/roles, followed by a fresh profile and canonical run. This is within I02, not a new algorithm or account-reset policy. The earlier 120k run remains preserved as superseded evidence.

Primary guidance checked on 2026-11-24: [OWASP Password Storage Cheat Sheet, PBKDF2](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html#pbkdf2) recommends 600000 PBKDF2-HMAC-SHA256 iterations. The earlier 120k demo choice passed structural tests but is not the final parameter baseline requested by the coordinator.

## Terminal-wide authority lease correction

During closeout the owner identified that the initial exclusive file lease only prevented two writers to the same path, not two copied files for the same persisted TerminalId. Requested/authorized a terminal-identity lease in addition to the file lease, with a headless copied-store denial and hard-owner-exit recovery test. Final canonical run must include this correction and the 600k credential generation/profile.

Coordinator noted .NET Mutex thread affinity: acquisition and ReleaseMutex must occur on the same owning thread despite async Open/Dispose. A dedicated synchronous owner or equivalent process-death-safe OS primitive is required. Abandoned acquisition retains the need for durable startup recovery. Record Windows session/user scope; do not change ACL/global security policy. Full anti-rollback/disaster recovery remains the existing explicit policy gate, not a new silently claimed capability.

## Independent review in progress: backlog progress finding

The independent judge replayed all 26 canonical cases successfully, then identified an uncovered condition in SyncService's bounded scan. Current candidate query repeatedly selects TOP4096 pending/leased rows from the beginning without a scan cursor. If those rows are blocked descendants of a conflicted stream, later independent groups may never be examined. Source location is SyncService.cs claim query (near line35 in this frozen revision).

Status: independent minimal reproduction requested; do not modify frozen code/DDL/bin until the judge returns evidence. T06/real-actuation release stays closed. Preserve all 26 PASS results as their actual bounded fixture coverage; do not relabel them or call the potential scale failure resolved without a fresh candidate and replay.

Independent reproduction update: first judge harness backlog-repro-01.json recorded Reproduced=false for the proposed 4096/4095 boundary because an eligible descendant was ACKed in both fixtures. This is preserved, not relabeled. The judge is inspecting/correcting setup; the hypothesis remains unconfirmed. An observed ~115-second total for the two fixtures/three ticks is a separate scoped latency observation. No product correction is released yet; source/binaries stay frozen until an evidenced finding/disposition.

Independent finding CONFIRMED: backlog-repro-02.json used4096 distinct blocked streams (parent State3/version1, child State0/version2). Two ticks made0 remote calls; independent State0/Pending4097 unchanged. Control4095 made1 call and independent State2. Tick times19632/19190ms; control39381ms. backlog-gate-01.json queued GetStatus1s into an active claim and measured16976ms gate wait /18099ms tick. This is P2 and T06 NOT ACCEPTED pending correction; 26 baseline PASS remain valid within original coverage.

Historical backup before correction now contains44 compilation inputs AND54 original packet artifacts at qualification/coordination/snapshots/core-data-candidate-02; original publish02 stays immutable. Prepared correction task: core-data-backlog-correction.md. Wait for judge closure before reassigning consumer_owner. The first failed reproduction and unassigned-cause ACE predicate observation remain preserved; do not attribute them to NekoLib or inspect forbidden source.

## Correction attempt01 retained

The first corrected publication completed27 entries:26 baseline PASS, SYNC-BACKLOG FAIL on the wrap assertion. This is not release evidence. On the4095 fixture,4095 blocked children plus the independent row exactly fill32 ticks of128 candidates. The next tick discovers end-of-round and resets; a later tick revisits the repaired earlier stream. The owner will require a finite bounded wrap rather than immediate one-tick repair. The4096 fixture had a partial final page and did not hit this boundary. Product sender code is unchanged by this test correction unless the next packet explicitly records otherwise. Retain qualification/core-data/core-sync-fix-attempt-01/results.json and a fresh complete published run.

## Corrected packet freeze and independent release

Canonical core-sync-fix-attempt-02 closed exit0, RunComplete=true, ExpectedCases 27 and 27/27 PASS. Root verified four supplied managed/apphost hashes, 45 source inputs, 47 published files, 32 packet artifacts and three supplied packet digests. Snapshot qualification/coordination/snapshots/core-data-correction-02 retains 78 source/artifact/manifest files; original publications and failed attempt01 remain intact. Product/DDL/binaries and the correction packet have no writer. The independent judge is replaying this exact publication under judge-core-fix-20261124-01 and will add a focused 129-stream inspection/claim/cancellation/revalidation probe without changing product/tests.

Implementer timings: 4096 blocked streams, 33 explicit ticks, max 4367 ms, concurrent status 48 ms, actual local admission 388 ms; 4095 control, 32 ticks, max 4661 ms, status 33 ms, admission 429 ms. Both use real ACE and a substitute receipt sink for synthetic backlog. SQL is real in the other original 26 cases. Normal cadence stays 120 seconds, so bounded finite progress can require multiple scheduled cadences for a deep blocked backlog. The run does not prove immediate full-backlog drainage or native UI frame latency. T06 remains pending the closed independent verdict.

