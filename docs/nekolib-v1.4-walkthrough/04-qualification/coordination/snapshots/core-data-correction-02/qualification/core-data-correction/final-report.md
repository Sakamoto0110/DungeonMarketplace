# CORE-SYNC-001 correction packet

Canonical candidate: **core-sync-fix-attempt-02**, completed 2026-11-25T00:20:49.2939709+00:00. **27/27 complete headless cases passed**, including all original 26 real-ACE/SQL cases and the new SYNC-BACKLOG regression. `RunComplete=true`, `ExpectedCases=27` and process exit 0 establish campaign closure. Locked restore/full Release build/publish passed. The implementer considers CORE-SYNC-001 corrected; **independent correction replay and T06 acceptance remain pending**. No real transport gate is opened by this packet.

## Problem and corrected behavior

The independent judge's old candidate-02 replay passed 26/26 but found that 4096 distinct quarantined-parent/pending-child streams filled TOP 4096 forever. Later independent work stayed pending across ticks; ClaimOutbox held the local gate for about 18 seconds and a concurrent status read waited 16976 ms. That historical verdict, reproduction, initial unrelated query observation, manifests and exact output remain unchanged.

SyncService now walks pending metadata by EventSeq keyset pages of 16 with a finite watermark retained across ticks. Default work budgets are 128 candidates and 128 discovery frontier checks per tick, alongside the existing 64 whole groups/1024 events. Atomic claim revalidation is separately bounded by the complete 1024-event group and batches of 16 streams; it is not counted as discovery. It wraps only after reaching the captured tail, so continuous appends cannot prevent revisiting earlier work. The volatile cursor/page/partial inspection are hints: reconstruction starts a fresh round and durable leases/outbox/receipts remain authority. One long-lived sender provides finite progress through a captured finite backlog. Repeated reconstruction before progress can postpone work; no durable scan-cursor migration is introduced.

Discovery and frontier checks release the local session/gate between bounded chunks (at most 8 frontier calls per read session). They do not load queue payloads. Eligibility uses the first non-sent EventSeq of each stream rather than the earlier combined numeric-version predicate; this is a consumer ordering choice and does not attribute a vendor defect. The atomic claim reloads the whole bounded group, compares identities/versions/hashes, rechecks state/lease/backoff/watermark and revalidates preceding non-sent frontiers in batches of 16 stream predicates before mutation. Complete group leases and ACK/conflict/retry remain atomic. Native provider calls and the existing maximum legitimate 1024-row group mutation are not hard real-time.

GetStatus uses grouped counts/minimum timestamps instead of loading every historical event/payload. SyncScheduler starts its loop through Task.Run, preventing construction on a caller SynchronizationContext from binding timer/ADO execution to a WPF dispatcher. A nonpumping headless context regression passed; actual WPF integration remains later work. Normal scheduler cadence stays 120 seconds.

## Real-ACE backlog regression

Both marked fixtures contain distinct streams with version 1 State=3 parents and version 2 State=0 children, each in separate transactions, plus a later independent group. All preconditions, original immutable bytes/hash/identity and unchanged blocked parent/child states are asserted. Real SQL is used for legitimate fixture seed/catalog; the synthetic backlog is sent only to a **substitute matching-receipt sink**, never represented as real SQL projection acceptance. Concurrent admission performs a real local purchase/hold/dispatch/effect with one explicitly substituted board command, not merely a display query. Probe counts remain separate and zero.

| Blocked streams | Explicit ticks to independent ACK | Maximum tick ms | Concurrent read ms | Concurrent admission ms | Repair wrap ticks |
|---|---|---|---|---|---|
| 4096 | 33 | 4367 | 48 | 388 | 1 |
| 4095 | 32 | 4661 | 33 | 429 | 2 |

Bounds are 5000 ms per measured scan tick, 2500 ms for concurrent read, 3000 ms for actual admission and at most 3 ticks for wrap after authorized original retry. These host-tolerant headless bounds distinguish the old 18–39 second gate hold; they are not a native UI frame-latency guarantee. Both fixtures continued appending a fresh tail event on each later tick, yet none crossed the stable old-round watermark before the independent ACK. Parent original retry then reached ACK before its original child was dispatched, preserving identities/bytes. Lease expiry/wrap and bounded cancellation leaving a healthy store also passed. With bounded work and a 120 second normal cadence, deep backlogs can require multiple scheduled cadences; tests invoke ticks explicitly and make no 120 second wall-clock claim.

The original traces and all ten SY cases were rerun using actual ACE and dedicated SQL `DungeonMarketplace_CoreData_a40f78355c7c` / `dmp_core_a40f78355c7c`. Exact event bytes/hashes/groups/receipts/stream versions and normalized ledger/holds/purchases/units/attempts/resolutions/audits/movements/stock comparisons remain asserted. Board/source/cycle-clock substitutes remain labeled. No financial, identity, D10 original-evidence/hold/price, no-resend, role or terminal-wide lease policy was weakened. New PBKDF2 with 600000 iterations generation and preserved legacy 120000-iteration verification passed again; the canonical password profile median is 59 ms.

## Contract, history and retained failure

`contracts/v1.2.1/delta.md` is the versioned scheduling amendment. Core Contracts/CommitContracts, RowModels and Access/SQL DDL are byte-identical to candidate-02; schema version/fingerprints/event schema remain unchanged. `schema-contract-freeze.json` proves those identities and retains the old freeze. Original `qualification/core-data/` root reports/manifests and `work/core-data-publish/core-data-final-20261124-02` remain historical/read-only. The coordinator also retained candidate-02 source/artifact snapshots. No judge-owned files were edited.

core-sync-fix-attempt-01 closed 26/27: original 26 passed; the new test incorrectly required wrap/retry in the immediately next tick when 4095+1 candidates exactly consumed the scan budget. That next tick may only observe the end/reset; the following one revisits the start. Only test harness changes followed: a finite maximum of 3 tick bound, explicit parent-before-child assertion and partial-run RunComplete/ExpectedCases markers. Published Core/Persistence DLL hashes are identical between attempts 01/02. No sender/product correction was hidden behind the rerun. The failed JSON/build/output/fixtures remain retained, alongside the judge's old failing reproduction and unattributed first fixture observation.

## Exact repeat commands and output identity

Use the authorized NEKOLIB_SQLSERVER_PASSWORD environment route without printing it. Choose a fresh RunId; runner/fixtures/SQL resources refuse reuse.

```powershell
Set-Location C:\Users\Nekovih\dev\DungeonMarketplace
.\tools\qualify-core-data.ps1 -RunId core-sync-fix-independent-01
.\tools\observe-core-data-runtime.ps1 -RunId core-sync-fix-independent-01 -Attempt 1
.\tools\inspect-core-data-closure.ps1 -RunId core-sync-fix-independent-01 -Attempt 1
```

Exact runner build/test operations:

```powershell
dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode --verbosity minimal
dotnet build DungeonMarketplace.sln -c Release --no-restore --verbosity minimal
dotnet publish tests\DungeonMarketplace.Core.Data.Tests\DungeonMarketplace.Core.Data.Tests.csproj -c Release --no-restore --self-contained false -o work\core-data-publish\core-sync-fix-independent-01 --verbosity minimal
.\work\core-data-publish\core-sync-fix-independent-01\DungeonMarketplace.Core.Data.Tests.exe core-sync-fix-independent-01
```

Stable executable: `C:\Users\Nekovih\dev\DungeonMarketplace\work\core-data-publish\core-sync-fix-attempt-02\DungeonMarketplace.Core.Data.Tests.exe`. Canonical results/build/pre-run hashes are under `qualification/core-data/core-sync-fix-attempt-02/`; full source/output/contract/matrix/delta/history manifests for this correction are under `qualification/core-data-correction/`. Managed hashes were captured before execution and still match:

| File | SHA-256 |
|---|---|
| DungeonMarketplace.Core.dll | `8143BF25F545E0A859D1AE9D41AD38BF43A58591BF229ED2D05E5068E4A63830` |
| DungeonMarketplace.Persistence.dll | `8D09D94B14B9B30B3D947703C6FFB226A9B8C58022F814BB753BD6B77574ED5E` |
| DungeonMarketplace.Core.Data.Tests.dll | `2C2262434F340B3C794A7CC6502E8F8674141EDB5D64DE9490AAA7548777FDF3` |
| DungeonMarketplace.Core.Data.Tests.exe | `247422B6A9F349364F45C02CB6D9A0CB8B2BD6999863F8514FEF3DA29A995E00` |

SDK 9.0.319, net9.0-windows x64/win-x64 and exact locked NekoLib/provider pins remain unchanged. The separate read-only runtime observation reopened the same published executable with actual loaded coreclr 9.0.22/native x64 and exit 0, not a metadata-only inference. All source inputs predate the canonical pre-run capture; no compiled source/DDL/output changes follow the freeze. Post-run prose/manifests/verification tools are tracked separately.

## Closure and remaining gates

The canonical closure observation at 2026-11-25T00:21:08.4253438Z reports no owned processes/Host, no ACE lock files and zero wave runtime SQL sessions; the canonical dedicated DB remains ONLINE and the shared SQL container running. Protected generated app credentials/identity keys remain outside source; the scoped exact-value scan found no secrets in 120 checked text files. No raw credentials/connection strings were printed. All writer/provider work is closed before independent replay.

Independent T06 correction acceptance is pending. No COM/emulator/real hardware, live HTTP/images, native WPF responsiveness/service composition, full Watchdog/fault campaign, production upgrades/key retirement/reset/disaster policy or upstream 168 suite is qualified. No shared server stop, permission change, external project source read, private binary inspection, push or publication occurred. Preventive isolation remains NOT ESTABLISHED and independent read-audit coverage UNKNOWN.
