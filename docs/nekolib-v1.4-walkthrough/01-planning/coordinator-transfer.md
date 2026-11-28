# DungeonMarketplace coordinator transfer checkpoint

Status: **TRANSFER COMPLETE — ORIGINAL TEAM WRITERS CLOSED**.

Prepared on 24 November 2026 after both original workers completed. Coordinator validation timestamp: `2026-11-24T21:36:44Z`. The owner requested continuation in a separate visible coordination chat. No implementation wave was dispatched after that transfer instruction. This checkpoint is the only coordinator-authored write; it is an administrative handoff, not application implementation.

## Resume here

Solution destination: `C:\Users\Nekovih\dev\DungeonMarketplace`.

The directory now contains contracts, qualification records and permitted dependency documentation/packages. It contains **no consumer C#, XAML, project or solution files**. No Marketplace database, migration, consumer build, GUI, Host session, serial exchange, commit, push or publication was created by this team. A read-only file inventory at the validation timestamp found zero `*.cs`, `*.xaml`, `*.csproj`, `*.sln` or `*.slnx` files beneath the new consumer directory.

Read these closed packets before assigning code:

1. Architecture/handoff A–H: `C:\Users\Nekovih\.codex\visualizations\2026\11\24\01a20f2b-4f8e-73c0-99e8-c6c6c42916ba\DungeonMarketplace-architecture-and-handoff.md`.
2. Contracts index: `C:\Users\Nekovih\dev\DungeonMarketplace\contracts\README.md`.
3. T00 final report: `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\contracts\final-report.md`.
4. Platform final report: `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\README.md`.
5. The review gates below. T00 is accepted as a behavioral/fixture checkpoint, **not a complete public API or executable acceptance**.

The original supplemental brief is `C:\Users\Nekovih\.codex\attachments\066ec618-5559-4a3f-934c-b74e632a1b79\Pasted text.txt`. Later owner answers and the revised handoff take precedence. The coordinator read all handoff sections, the brief and the five PNG visual references.

## Authorization and decisions to preserve

- The owner explicitly clarified that source reading/review/correction is allowed **only for the new DungeonMarketplace consumer**, within the assigned scope. Reading implementation or internal tests of NekoLib, the emulator or any other project remains forbidden. No upstream checkout, GitHub code search, source archive, PDB/Source Link, disassembly or decompilation may be used. Public README/docs/protocols, release binaries and NuGet metadata/XML are permitted. Do not search the initial NekoLib shell working directory. Use explicit workdirs.
- Engineering code and documentation are English. Terminal UI is Portuguese. Brand: **NEKO MARKETPLACE**.
- One WPF C# consumer, one main window, `net9.0-windows`, x64, `win-x64`. NekoLib comes exclusively through exact coordinated NuGet references. The selected **technical baseline** is 1.4.0 for fourteen applicable modules plus direct Watchdog.Host and explicit automatic Sidecar. Do not attribute a separate owner confirmation of version 1.4.0. Navigation.WinForms is excluded.
- Four signup fields: repeatable personal name, DB-unique username, DB-unique email, password. Login is username + password for every role. Demo email syntax checks only `@` and `.com`. Public signup grants exactly 1,000 credits once, in the account transaction. Idempotent privileged demo provisioning must not overwrite existing credentials or roles.
- Access is the single-terminal operational writer and permits shopping while SQL is unavailable. A durable transactional outbox replicates to a SQL inbox/receipt/projection at a normal two-minute interval. Stable event/effect identities and lost-ACK replay must prevent duplicate effects. No hardware command is issued by sync or recovery.
- Spring supports multiple units of one channel, bounded by stock and available credit. Exactly one accepted 2,500 ms pulse per unit, paced without overlapping/collapsing pulses. Locker topology is 5×5; one accepted 7,500 ms cycle establishes opening/fulfillment even if the customer leaves the item inside. Proven no effect gives no charge or deduction. Unknown retains original credit/stock holds and never automatically resends, including after crash.
- **D10 was approved directly by the owner:** operator, administrator and superuser may resolve an Unknown attempt with sufficient evidence and a reason, consuming/releasing only that attempt's original reservation at the frozen price. No repeat actuation. Same-resolution replay is idempotent; conflicting second resolution rejects. Missing/insufficient evidence retains Unknown. A Locker item still present does not prove that opening failed. Refunds of settled purchases, discretionary credit adjustments and prices remain administrator/superuser-only. Test each role, evidence absence, original-price limits, replay and conflict.
- Every visible Marketplace launch, including Watchdog replacement, must appear from its first native appearance at physical virtual-desktop top-left **(2700, -200)**. One visible Marketplace test window at a time. Record actual PID/HWND rectangle and clean only owned processes. Headless logic/data/codec tests do not create windows. Do not repeat the 168 upstream qualification cases.
- Use the anonymous D&D 5e SRD 2014 API at `https://www.dnd5eapi.co/api/2014`, JSON Accept and pt-BR preference, typed returned resource URLs and actual Content-Language/fallback provenance. A raw GET or downloaded emulator is not consumer integration evidence.
- Adopted technical defaults remain labeled as defaults: integral Int64 credits displayed as `créditos` without PO/cash equivalence; trimmed case-insensitive canonical username/email keys; outbox/inbox; empty/resolved-only maintenance/reassignment; local credentials with protected email/search keys. Staff maintenance/reset, key/disaster recovery sign-off, final capacities/demo data, physical spell representation/artwork, optional stocked maintenance and external Idle video remain open. Implement the accessible Idle fallback while media is missing.

## Closed worker ownership and artifacts

### T00 — contracts owner

Original direct child: `/root/coordenadora/contracts_owner`.

Exclusive writes were `C:\Users\Nekovih\dev\DungeonMarketplace\contracts\` and `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\contracts\`. No source, project, database or runtime was created.

| Artifact | Absolute path |
|---|---|
| Snapshot index | `C:\Users\Nekovih\dev\DungeonMarketplace\contracts\README.md` |
| Decisions and role table | `C:\Users\Nekovih\dev\DungeonMarketplace\contracts\decisions-and-roles.md` |
| States, records, transaction cuts and events | `C:\Users\Nekovih\dev\DungeonMarketplace\contracts\domain-and-events.md` |
| Candidate public Core API in Markdown | `C:\Users\Nekovih\dev\DungeonMarketplace\contracts\public-api.md` |
| Three synthetic traces | `C:\Users\Nekovih\dev\DungeonMarketplace\contracts\fixtures\three-traces.json` |
| F01–F15 / B01–B07 / X01–X17 inventory | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\contracts\matrix.md` |
| Run evidence template | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\contracts\evidence-template.json` |
| Access-control limitations | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\contracts\read-controls.md` |
| Allowed-doc canary | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\contracts\canaries\docs-read.json` |
| Hashed snapshot manifest | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\contracts\snapshot-v1.json` |
| Closure report | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\contracts\final-report.md` |

Contract ID: `dmp-contracts/1.0.0`. The manifest records source-handoff SHA-256 at T00 closure as `2c49c4e4211333b0a71840499e7424e52bccc2411fd2e6a5a5db6fd9cdfcaf37`. A later handoff edit is not automatically a contradiction; compare current owner decisions.

The coordinator read the closed contract documents and fixtures, parsed their JSON and independently recomputed all **11/11 listed file hashes**, which matched. The three traces are specification arithmetic/state review only: welcome replay remains one +1,000; three Spring units at 10 credits, first settled/second Unknown/third released gives posted 990, held 10, available 980, on-hand 2 and one stock hold; SQL lost-ACK replay retains one receipt/effect. No executable consumer or provider participated. D10 is represented across decisions, roles, transitions, API semantics and fixture branches.

### T01 preparation — platform preflight owner

Original direct child: `/root/coordenadora/platform_preflight`.

Exclusive writes were `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\` and `C:\Users\Nekovih\dev\DungeonMarketplace\dependencies\`. This lane deliberately did not create a solution or consumer source.

| Artifact | Absolute path |
|---|---|
| Closure report | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\README.md` |
| Public API/build properties | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\API-and-build-contract.md` |
| Allowed/excluded dependency material | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\dependency-read-policy.md` |
| Environment | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\environment-manifest.json` |
| Monitor/DPI inventory | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\display-manifest.json` |
| Package identities/hashes | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\packages-manifest.json` |
| Signature result/log | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\nuget-signature-result.json` and `nuget-signature-verification.txt` in that same directory |
| XML/nuspec extraction inventory | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\package-metadata-extraction.json` |
| Dependency metadata | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\package-dependency-metadata.json` |
| Provider pins | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\provider-candidates.json` |
| Tagged documentation hashes | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\docs-manifest.json` |
| Preventive canary result | `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\canaries\results.json` |

Dependency roots:

- `C:\Users\Nekovih\dev\DungeonMarketplace\dependencies\NekoLib\1.4.0\docs\`: 17 tagged public README/docs. The mirror intentionally preserves the upstream `docs` subdirectory, so references are under `docs\docs\modules\` from this root's parent.
- `C:\Users\Nekovih\dev\DungeonMarketplace\dependencies\NuGet\packages\`: 15 exact signed main NekoLib 1.4.0 packages. `dotnet nuget verify --all` succeeded with exit 0 in the worker run.
- `C:\Users\Nekovih\dev\DungeonMarketplace\dependencies\NuGet\metadata\`: nuspec/README/license and 28 managed XML files (fourteen modules × two TFMs), no source/PDB extraction. Host has no public library/XML API.

The coordinator read the final platform reports, parsed the eight top-level JSON manifests and independently recomputed **15/15 package hashes and 17/17 documentation hashes**; all matched. Signature verification is retained worker evidence; the coordinator did not rerun that external operation. The package manifests describe downloads/declared groups, not a restored consumer graph or lock file.

## Environment results and remaining proofs

| Boundary | Actually observed | Still required |
|---|---|---|
| .NET | SDK 9.0.319 and x64 Desktop runtime 9.0.22 installed; default SDK is 10.0.403 | Pin SDK 9.0.319 in new global.json; actual net9/x64 build, launch and runtime manifest |
| Providers | ACE 12/16 x64 ProgIDs registered; accepted future pins System.Data.OleDb 9.0.23 and Microsoft.Data.SqlClient 7.1.2 with net9 metadata | Exact restore closure, native x64 assets, real ACE create/open/write/rollback/reopen/constraints and consumer SQL transactions |
| SQL | Current Docker metadata: `nekolib-sqlserver` running, `mcr.microsoft.com/mssql/server:2022-CU26-ubuntu-22.04`, `127.0.0.1:1433`; earlier authenticated SELECT 1 exists in the handoff | This wave ran no authenticated SQL query, created no DB/login/schema, and did not qualify sync |
| COM | Registry/device metadata suggests COM4↔COM3 and COM5↔COM6 | Availability/loopback/settings and real corrected-emulator byte exchanges on both pairs |
| Display | DISPLAY1 0,0–2560,1080; portrait DISPLAY2 2560,-348–3640,1572; both 96 DPI/100%; required point lies on DISPLAY2 | Actual native rectangle from first appearance and every replacement PID; one-window cleanup |
| Host/Pipes | Signed package and documented deployment/bootstrap contract available | Real payload deployment, distinct Host PID, handshake, structured Pipes status, restart/hang/negative controls and clean stop |
| Catalog/media | API routes and prior raw GET observations in handoff; public docs available | Actual consumer import/store/cache/offline/locale/error behavior; Idle video remains missing |

Nonsecret SQL credential route supplied by the parent during transfer: Windows environment variable **`NEKOLIB_SQLSERVER_PASSWORD`**; `sqlcmd` against `127.0.0.1:1433` was previously used. No value was read, printed or copied into this checkpoint. Use only a dedicated Marketplace development database and appropriately scoped application credentials. Do not search other projects for secrets or stop the shared SQL server for outage tests.

Prepared emulator inputs are reused, not redownloaded:

`C:\Users\Nekovih\.codex\visualizations\2026\11\24\01a20f2b-4f8e-73c0-99e8-c6c6c42916ba\dependencies\NekoPcbEmulator\v1.2.1\`

It contains README, `docs\protocol-a.md`, `docs\protocol-b.md`, `verification.json` and `NekoPcbEmulator-1.2.1-win-x64-self-contained.zip`. Inherited verified ZIP SHA-256: `0A50E2F11C5014AA49D5859F8E6FF0023796BD9191BA8DFCF4CC7E6BA39CDB39`. This team did not rehash/extract/execute it. The five visual PNGs are under the handoff folder's `visual-references\Screenshot_37.png` through `Screenshot_41.png`.

## Read controls, delegation and honest coverage

Nested delegation genuinely succeeded: this coordinator created two direct workers, both reported directly here, and no simulated workers or user chats were created. The original four-role occupancy was parent + coordinator + two workers. Future capacity must be checked in the visible chat rather than promised from this snapshot.

The effective profile is `danger-full-access`, unrestricted same-user filesystem/network, approval policy never. Harmless synthetic forbidden/sibling-worktree reads succeeded through shell, .NET and subprocess. The allowed documentation read succeeded. No preventive deny or independent complete audit collector was available. No real source was used as a canary. No ACL/SACL/global policy changes were made.

Verdict: **preventive isolation NOT ESTABLISHED; complete read-audit/compliance coverage UNKNOWN**. No forbidden source access was reported or observed within reviewed artifacts, but that is not universal proof. The operational choice is one code executor at a time plus checkpoints and an independent review of the new consumer. It does not fix the containment gap. Stronger claims would require a separately restricted identity/VM and tested narrow routes. An ordinary worktree/shared host is insufficient.

All F01–F15, B01–B07, X01–X17 and ten sync execution cases remain **Unimplemented**. T00 fixtures and T01 package/environment preparation do not close them. A future independent judge must classify actual real/substitute/build-only/environment-blocked/failed/unimplemented outcomes and run critical money/physical/recovery cases on the exact release output. No independent application judge was started in this original team because implementation never began.

## Coordinator review gates for the next chat

The behavioral state/effect/role contracts are coherent enough to preserve as the starting baseline. The public API is a candidate snapshot with explicit gaps; do not force UI/adapters to bypass services to finish screens.

1. **Ownership wording:** public-api.md says Desktop/platform adapters implement persistence, while the required architecture has one Core/Data owner for both Access and SQL schemas/repositories/sync. Before first code, assign that responsibility explicitly and correct the contract wording through its designated owner. Platform/Desktop must not create a competing schema.
2. **Missing read surfaces:** the candidate API exposes SlotSnapshot IDs but no persisted exemplar-detail query for the Locker attributes/HP/trait panel, and no explicit administrator credit-flow/target-account query. Purchase history also lacks timestamp/effective-total fields. Have the Core/Data owner make a small versioned API delta for required views before Desktop implementation. Do not add a raw database side channel in the UI.
3. **Persistence seam:** exact atomic transaction/repository API and provider physical schema remain deliberately deferred to the single Core/Data owner. Freeze that packet before any other owner implements a persistence adapter. Keep account+grant+outbox and per-unit settlement effects atomic, and validate real DB uniqueness/affected-row counts.
4. **Evidence counters:** distinguish actuation-command TX from read-only probe/resynchronization traffic in real serial reports. The fixture's no-repeat assertions concern physical actuation; generic traffic totals must not hide probes or resends.
5. **Read controls:** preserve UNKNOWN coverage and sequential code execution until independently demonstrated controls support another topology. Do not turn the lack of observed violations into an isolation pass.

These findings were recorded during transfer rather than reopening completed writers. They do not authorize implementation in the original owner/root or coordinator chat.

## Next owner and task

The new **visible coordinator** owns resumption and must explicitly appoint the next sole code executor. No future assignment is active in this original team.

Recommended next task: **T00 delta + T01 foundation**, resolve the review gates, choose one owner for solution/shared project files and build a minimal new net9/x64 consumer with exact NuGet/Sidecar references. Verify real provider readiness and the intended WPF launch/placement/Host boundary before enabling actuation. Then assign the single Core/Data owner T03/T04/T06 and its tests, followed by hardware/catalog adapters, Desktop/operations integration, and an independent release judge in controlled waves. The proposed split is `src\DungeonMarketplace.Core\` and `src\DungeonMarketplace.Desktop\`; no directories/projects have been implemented yet, so the next coordinator can finalize adapter placement before code.

Use exclusive paths, one owner per shared file/schema, frozen versioned contracts and separate fixture/DB/evidence namespaces. Do not push, publish, alter third-party repos or modify NekoLib/emulator sources. Keep unrelated apps and shared infrastructure running.

## Original-team writer closure

- `/root/coordenadora/contracts_owner`: **completed** in team inventory; final report explicitly states **no ongoing writer/process**, no background process/session/watcher/job/child agent, and no implementation pending. This covers only its owned work.
- `/root/coordenadora/platform_preflight`: **completed** in team inventory; final README states **no process remains owned by this packet**; no GUI/serial endpoint/Host/consumer was opened. Slot released.
- The coordinator observed both children completed before writing this file. It has no implementation worker, GUI, Host, emulator, database job or serial session to clean up. After saving/verifying this checkpoint and sending its final transfer report it will finish, with **no continuing writer from the original team and no pending wave**.

The visible chat may resume only from this closed checkpoint and issue fresh, nonoverlapping assignments. Original workers must not resume writes unless the new coordinator deliberately reassigns ownership.
