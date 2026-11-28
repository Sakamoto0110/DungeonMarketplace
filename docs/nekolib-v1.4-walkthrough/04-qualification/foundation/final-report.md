# T00 delta and T01 foundation — implementation packet

Owner: `/root/consumer_owner`, sole implementation executor and permanent Core/Data owner. Date: 24 November 2026. Scope: the new DungeonMarketplace only. No other project source or internal tests were used. No push, publication, upstream scenario run or serial actuation occurred.

## Result

The foundation **builds, publishes and runs with real dependencies** on SDK 9.0.319, WPF `net9.0-windows`, x64/`win-x64`, .NET 9.0.22. The executable directly references all fourteen applicable NekoLib modules plus Watchdog.Host at exact 1.4.0 and the accepted provider pins. Automatic Sidecar attachment, genuine read-only Pipes, first native window placement and complete clean stop passed. Real ACE and scoped SQL provider primitives passed headlessly through NekoLib.Data.

This is not vending, identity, business persistence, synchronization or release acceptance. The shell is intentionally a minimal anonymous foundation; the public service interfaces compile but their business implementations remain subsequent waves. No hardware command path is enabled.

## Contract review gates

- `contracts/CURRENT.md` selects `dmp-contracts/1.1.0`; the original v1.0.0 files and qualification snapshot remain unchanged. Independent hash comparison still matches 11/11 original files.
- `contracts/v1.1.0/delta.md` corrects ownership: this single Core/Data owner owns both Access and SQL schemas/repositories/migrations/sync. Desktop consumes services without a database side channel.
- Compiled `IInventoryService.GetExemplarAsync`, administrator-only `IWalletService.FindAccountsAsync` and `GetCreditFlowAsync`, safe account/credit query DTOs and purchase UTC/frozen authorized/posted/held totals complete the missing screen read surfaces. Their service authorization/behavior is a contract, not implemented runtime proof.
- `contracts/v1.1.0/persistence-seam.md` freezes atomic command categories/signatures and transaction invariants. The immutable commit-record fields and physical business DDL remain an explicit T03/T06 gate before cross-owner business adapters; T01's FoundationProbe table is not a competing business schema.
- D10 roles, evidence sufficiency, original holds/price, no repeat actuation and refund privilege boundaries are unchanged. Serial evidence must distinguish actuation-command count from read-only probes and resynchronization bytes.

## Exact runnable outputs and commands

Solution: `C:\Users\Nekovih\dev\DungeonMarketplace\DungeonMarketplace.sln`.

Build entry: `C:\Users\Nekovih\dev\DungeonMarketplace\src\DungeonMarketplace.Desktop\bin\Release\net9.0-windows\win-x64\DungeonMarketplace.Desktop.exe`.

Qualified published entry: `C:\Users\Nekovih\dev\DungeonMarketplace\work\foundation\publish\t01-final-20261124-02\DungeonMarketplace.Desktop.exe`.

Headless qualification executable: `C:\Users\Nekovih\dev\DungeonMarketplace\tools\DungeonMarketplace.FoundationProbe\bin\Release\net9.0-windows\win-x64\DungeonMarketplace.FoundationProbe.exe`.

Run all commands from the solution root. Fresh run IDs preserve earlier evidence.

```powershell
dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode --verbosity minimal
dotnet build DungeonMarketplace.sln -c Release --no-restore --verbosity minimal
dotnet publish src\DungeonMarketplace.Desktop\DungeonMarketplace.Desktop.csproj -c Release --no-restore --self-contained false -o work\foundation\publish\<new-run-id>
.\tools\qualify-foundation.ps1 -RunId <new-run-id>
```

The script runs real headless provider checks before its single published WPF smoke. It refuses a reused run directory. The WPF runner also refuses existing consumer/Host processes from the selected output. The launched GUI and Host inherit no infrastructure password environment route. Sair awaits consumer cleanup before `WatchdogController.Shutdown(0)` confirms detach and exits.

## Actual evidence

Canonical packet: `qualification/foundation/t01-final-20261124-02/`. Its build log has **0 warnings, 0 errors**. `final-run-inputs.json` hashes the apphost, Desktop managed DLL, Core DLL, Host executable/library and probe executable/managed DLL immediately before the final exact-harness checks. `artifact-manifest.json` additionally hashes the source/build snapshot and complete qualified output, excluding symbol files without opening them.

| Boundary | Observed result | Evidence |
|---|---|---|
| NuGet/SDK | SDK 9.0.319; official NuGet-only locked restore; exact 1.4.0 family, OleDb 9.0.23 and SqlClient 7.1.2; no external ProjectReference or manually copied dependency DLL | `resolved-package-graph.json`, all three packages.lock.json, final restore/build/publish logs |
| ACE | Real x64 ACE 16 created a disposable accdb via ADOX; NekoLib.Data commit, affected count, reversed dictionary order, repeated @pN occurrences, asymmetric values 19/71, insert/update rollback, duplicate PK rejection and independent reopen passed | `t01-final-20261124-02/providers-final-probe/providers.json` |
| SQL | Real server 16.0.4265.3 at 127.0.0.1:1433; marked dedicated `DungeonMarketplace_Foundation_20261124`; DML-only `dmp_foundation_20261124`; sysadmin=0, db_owner=0, CREATE TABLE=0; commit/rollback/reopen/parameters/uniqueness passed via NekoLib.Data | same providers report |
| Host/runtime | Published automatic Sidecar, confirmed IsActive, consumer PID 5580 and distinct Host PID 34200; native x64 and .NET 9.0.22 coreclr module observed; genuine ping returned pong, structured status matched consumer PID; no bootstrap warning | `t01-final-20261124-02/wpf-final-probe/application-smoke.json` |
| Native window | External EVENT_OBJECT_SHOW hook registered before launch; first show at physical 2700,-200, 96 DPI; maximum one visible primary consumer window. In-process SourceInitialized/WM_SHOWWINDOW and rendered rect also agree | `t01-final-20261124-02/wpf-final-probe/external-window-and-cleanup.json` plus application smoke |
| Bounded unavailable endpoint | Actual nonexistent Pipes endpoint returned bounded cancellation in 273 ms without blocking the dispatcher | application smoke |
| Clean stop | Consumer exit 0; cleanup report precedes confirmed detach; no owned consumer or Host remains before the next launch | external observer and application-cleanup.json |
| Evidence/secret hygiene | Reused evidence directory rejected without changing prior file hashes. Exact infrastructure and generated scoped secrets absent from 53 inspected text artifacts; no values were emitted | `reused-directory-rejection.json`, `secret-scan.json` |

The same published product output passed earlier in `wpf-published` (consumer 27276/Host 32668). A final harness-only guard adjustment moved reused-directory rejection before failure-report writing; the exact final probe DLL was then rebuilt and both providers and the same published output were checked again in `providers-final-probe`/`wpf-final-probe`. No product code changed after the published -02 build.

Scoped credentials are stored only as CurrentUser DPAPI under ignored `work/foundation/private`. The infrastructure credential route is read only by the headless provisioner, never embedded in the product or evidence. The script does not reset unknown existing login credentials, mutate unrelated databases or stop the shared server. Dedicated fixture database/login and synthetic rows are retained for reproducibility; no connection/session/job remains running.

## Failed attempts retained

- `build-attempt-01.log`: successful compile with eight probe dictionary nullability warnings. Corrected; subsequent build -02 was clean.
- `providers-attempt-01` and `providers-attempt-02`: SQL passed; ACE probe failed with ArgumentException. The consumer probe used arbitrary named placeholders; public Data docs specify canonical @pN markers for positional binding. Correcting the probe to that documented contract produced `providers-attempt-03` and final passes. This was not an ACE environment blocker. Raw exceptions/credentials were not logged.
- `wpf-build-attempt-01`: application attachment and own cleanup passed; external runner failed with Win32Exception while inspecting a process disappearing at shutdown. It produced no final observer pass. The failure marker is retained, no consumer/Host remained, and the runner now handles exited-process module-query races. `wpf-build-attempt-02` passed independently.
- `t01-final-20261124-01`: real provider/published WPF checks passed, but the new Host runtime metadata collector introduced one compiler nullability warning. The null guard was corrected; -02 is the clean canonical product build.

No failed attempt was relabeled as a pass. All original reports and this wave's logs remain present.

## Open work and classification limits

T01 provider, deployment and startup primitives are **Implemented and validated with real dependencies**. T00 read additions are **Built only** as service contracts. No substitute provider or device was used to close a real-dependency row. Full F01–F15/B01–B07/X01–X17 and ten synchronization cases remain open; partial F10/F13/F14/F15 foundation observations do not close their full business/recovery requirements. No crash/hang/replacement/negative-modal campaign, no real COM exchange, no API import/cache or complete product UI qualification ran in this wave. Upstream 168-scenario qualification was not executed.

Next: T03/T04/T06 by this same Core/Data owner, completing commit DTO/DDL packet and real atomic local invariants, identity, protected-key lifecycle and SQL receipt projection. Only then enable and qualify transport actuation. UI/operations and independent release judgment follow controlled waves. External Idle video, final visual matching, final capacities/data, spell physical mapping/artwork and recovery policies retain their existing gates.

Read controls remain instructional: preventive isolation **NOT ESTABLISHED** and complete independent read-audit/compliance coverage **UNKNOWN**. No forbidden source access was attempted or observed in this worker's own operations; this is not universal audit proof. No ACL/SACL/global security policy was changed.

**Writer closure:** after finalizing this packet, this worker has no active tool session, background writer, child agent, watcher, scheduled job, GUI, Host, emulator or serial session. The qualification processes and provider sessions exited. No new wave is started without the coordinator's follow-up.
