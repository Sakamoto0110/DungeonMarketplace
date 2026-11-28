# Core/Data durable-service qualification

Canonical run: **core-data-final-20261124-02**, completed 2026-11-24T23:25:53.9349321+00:00. **26/26 headless cases passed** using real ACE 16 x64 and the dedicated real SQL Server database `DungeonMarketplace_CoreData_afc7c082645d` / application login `dmp_core_afc7c082645d`. Locked restore and full Release solution build passed with zero warnings/errors. This is the implementer's stable candidate packet; independent review is pending. No environment blocker remains for this wave.

## Delivered behavior and ownership

The sole Core/Data owner implemented normalized Access authority and SQL repositories/projections/sync, identity protection and current-role authorization, atomic wallet/inventory/admission/dispatch/disposition/reconciliation services, catalog cache/master separation and bounded managed lifetime. Desktop continues to consume service contracts and remains the minimal T01 shell; it is not wired to these backend flows. Both schemas remain under the same owner.

`contracts/v1.2.0/` contains exact immutable command fields, compiled public services, executable physical DDL and transaction/adapter mapping. `schema-freeze.json` is the earlier candidate freeze; it remains unchanged. `schema-freeze-final.json` identifies the final amended DTO/DDL/doc hashes and `amendments.md` explains chronology. The initial business migration is version 1 plus an exact DDL fingerprint. Incompatible versions/drafts reject without resetting data; no production upgrade baseline is claimed.

Access uses real normalized unique claims for username/protected-email, operation/effect, per-unit attempt/hold, physical board/address, slot/exemplar placement and stream/event identity. One short NekoLib.Data session/transaction includes the complete business row set, audit and immutable outbox group, with affected-row checks and explicit integral Decimal parameters. Remote/device/source work stays outside that transaction. Local failure marks degradation before rollback and inhibits admission; invalid arithmetic rejects without poisoning a healthy store.

A same-host `Global\DungeonMarketplace.TerminalWriter.<SHA256(TerminalId)>` mutex plus database-path file lease prevents a second terminal writer, including a copied path. A dedicated synchronous owner thread acquires/releases the mutex on that same thread and is signaled/joined on disposal. Default Windows object security is used; access denial fails closed; no ACL/policy changes occurred. Actual headless copy refusal, owned passive child death, abandoned reacquisition and required startup recovery passed. Different users/hosts are not qualified; this lease is not preventive source isolation.

## Identity, finance and physical boundary

Public four-field signup creates one +1000 welcome effect atomically and never elevates roles. Two independent Ana accounts, canonical duplicates, same-operation concurrency, restart login/own balances and username-only login passed. DPAPI CurrentUser protects key material and generated SQL app credentials outside source. Synthetic missing-key, paired restore, collision, successful rotation and failed candidate-commit recovery passed. Email/index/cipher/salt/verifier are excluded from remote account events.

New credentials use PBKDF2-SHA256 version 1, **600000 iterations**, random 24-byte salt and 32-byte verifier, following [OWASP PBKDF2 guidance](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html#pbkdf2). Actual unaccelerated timings were **61/60/61 ms, median 61 ms**. Existing supported version-1 parameters (120000 through 2000000) verify without resetting passwords/roles. The canonical staff test preserved a deliberately changed legacy 120000 verifier and downgraded role; provisioning never overwrote them. The earlier approximately 13 ms/120000 profile is preserved separately. Deployment load/policy review remains future work.

GetSession is a nonblocking runtime display snapshot; protected commands recheck persisted role. Admin/Superuser account/credit queries, adjustments and linked bounded refunds are protected. Operator replenishment and D10 reconciliation cannot mint credits. Stable request hashes bind persisted actor/business payload, excluding transient sessions. Role downgrade, own-history isolation, stale quote, Int64 maximum storage/overflow, stock capacity and concurrent wallet/slot requests were exercised directly.

The original partial Spring trace reserved three units at 10 credits. First fulfillment charged once; second became Unknown; third was released unsent. Before D10 the wallet was posted 990/held 10/available 980; a fulfilled resolution consumed only the original hold and produced posted 980/held 0/available 980, on-hand 1, with **two total substitute actuation commands and zero recovery/resolution commands**. D10 separately covered all Operator/Administrator/Superuser roles and both outcomes, reason/evidence/enum/hash/attempt/contradiction checks, replay/conflict, and Locker contents-alone rejection. Original price/attempt evidence remains immutable; confirmed-purchase refunds use separate counter-entries.

Dispatch markers commit before the board port. Possible-send failure retains Unknown/holds and never automatically resends. Recovery is startup-only and validates durable ledger/hold/unit/claim/stock/movement relations. UI cancellation detaches after durable admission; application shutdown stops admission, bounds adapter/drain waits and releases only proven unstarted units. The managed shutdown/late-result case completed teardown in 58 ms and preserved the late attempt's hold. Full native/provider hangs and WPF/Watchdog fault integration remain future work.

## Remote synchronization

All ten SY cases passed against real stores. SQL serializable transactions atomically commit complete receipts, normalized projections and stream versions. Duplicate identity/bytes are compared; immutable ledger/movement/resolution/audit/exemplar rows cannot be silently rewritten and runtime SQL denies UPDATE/DELETE on immutable projections. Envelope/payload schema version 1, shape/null checks and defensive copies prevent malformed/unsupported/mutated caller data from changing persisted bytes. Conflicts remain visible and block dependent streams; independent streams progress. Admin-authorized audited retry resends quarantined ORIGINAL bytes after explicit fixture/external repair, without replacing local finance/history.

The sender retains durable 30-second leases, backoff, a high watermark and success cursor, nonoverlap and configured tick/group/event bounds. Producer/receiver agree on complete groups: at most 1024 events, 4 MiB per payload and 32 MiB per group; normal ticks at most 64 groups/1024 events. Normal scheduler interval is 120 seconds; executable timer qualification uses an explicit 10 ms override. SQL outage is injected at the client boundary; the shared server remains running. Catalog master/cache revisions do not overwrite local approval/retail price/wallet/stock.

The original lost-ACK trace committed a real SQL charge, left four events locally pending, then replayed exact bytes to the original receipts and converged with **one charge effect**. `business-deltas.json` and the canonical results retain ledger/holds/stock/outbox/receipt/version counts; each convergence check compared normalized rows plus every event's exact bytes/hash/group and stream versions. Intentionally unresolved physical fixtures retain legitimate holds, rather than being called clean financial state.

## Executed cases

| Case | Executable assertion scope | Result |
|---|---|---|
| B02-WELCOME | Durable signup and one welcome effect | PASS |
| X17-PARTIAL | Real-store partial Spring and original-hold D10 | PASS |
| I02-STAFF | Staff provisioning preservation and persisted role authorization | PASS |
| I04-KEYS | Protected key restore/rotation/collision/missing-key failure | PASS |
| T03-CLAIMS | Real provider uniqueness and second-process writer lease | PASS |
| T03-SCHEMA | Incompatible schema and corrupt durable state stop admission | PASS |
| B04-INVENTORY | Import/approval zero stock, roles, capacity, placement and frozen service reads | PASS |
| B05-CONCURRENT | Wallet/slot races, quote revalidation, replay and overflow rejection | PASS |
| W01-NUMERIC | Exact Int64 price, quote overflow and pre-dispatch rejection | PASS |
| W05-REFUND | Own history and bounded admin-only linked refunds | PASS |
| D10-ROLES | All resolver roles/outcomes, evidence/reason/enum and Locker negatives | PASS |
| X08-LOCAL-FAILURES | Real local rollback at admission/dispatch/settlement and recovery | PASS |
| O03-LIFETIME | UI detachment, startup recovery guard, bounded shutdown and late result | PASS |
| SY01 | Both real stores available and exact row/hash/version convergence | PASS |
| SY02 | SQL client unavailable at boot; local cached sale and convergence | PASS |
| SY03 | Remote failure midway through a complete multi-event transaction | PASS |
| SY04 | Real financial SQL commit then lost acknowledgement | PASS |
| SY05 | Durable lease survives sender loss and expires on reconstruction | PASS |
| SY06 | Restart with pending physical work; sync never reissues commands | PASS |
| SY07 | Matching duplicate and altered payload identity | PASS |
| SY08 | Version conflict, dependent stream quarantine and audited original retry | PASS |
| SY09 | Local acknowledgement failure after real SQL commit, no local bypass | PASS |
| SY10 | New events past watermark, bounded ticks and nonoverlapping sender | PASS |
| SYNC-SCHEMA | Unsupported/malformed envelopes and defensive caller mutation | PASS |
| CAT-CACHE | Separately versioned SQL catalog cache preserves local authority | PASS |
| SQL-PERMISSIONS | Dedicated runtime permissions and immutable projection defenses | PASS |

The three original fixtures map to B02-WELCOME, X17-PARTIAL and SY04. `qualification-matrix.json` classifies every case. ACE/SQL are real; board/acknowledgement, catalog-source and cycle/lease clock are explicit substitutes where used. Actuation-command counts are separate from read-only probes and adapter handoffs; known-no-send counts zero commands. No serial device or GUI window was opened.

## Exact reproduction and runnable output

Run from `C:\Users\Nekovih\dev\DungeonMarketplace` with the authorized infrastructure credential already available in `NEKOLIB_SQLSERVER_PASSWORD`; do not echo it. Choose a fresh RunId; existing evidence/fixtures/database names are rejected, never deleted/reused.

```powershell
Set-Location C:\Users\Nekovih\dev\DungeonMarketplace
.\tools\qualify-core-data.ps1 -RunId core-data-independent-review-01
.\tools\observe-core-data-runtime.ps1 -RunId core-data-independent-review-01 -Attempt 1
.\tools\inspect-core-data-closure.ps1 -RunId core-data-independent-review-01 -Attempt 1
```

The runner executes these exact build steps, then the published executable with the fresh RunId as its sole argument:

```powershell
dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode --verbosity minimal
dotnet build DungeonMarketplace.sln -c Release --no-restore --verbosity minimal
dotnet publish tests\DungeonMarketplace.Core.Data.Tests\DungeonMarketplace.Core.Data.Tests.csproj -c Release --no-restore --self-contained false -o work\core-data-publish\core-data-independent-review-01 --verbosity minimal
.\work\core-data-publish\core-data-independent-review-01\DungeonMarketplace.Core.Data.Tests.exe core-data-independent-review-01
```

The exact canonical executable is `C:\Users\Nekovih\dev\DungeonMarketplace\work\core-data-publish\core-data-final-20261124-02\DungeonMarketplace.Core.Data.Tests.exe`. Its fixtures are retained under `work/core-data/core-data-final-20261124-02`. Generated app credentials are only in that run's `private/sql-credential.dpapi`; protected identity keyrings are paired with synthetic databases. Infrastructure credentials are never product configuration. Provisioning touches only namespaced dedicated Marketplace resources; runtime permission probes confirm no sysadmin/db_owner/CREATE TABLE and no ledger mutation permission.

The canonical managed DLLs and apphost were hashed **before** execution; post-run hashes still match:

| File | SHA-256 |
|---|---|
| DungeonMarketplace.Core.dll | `8143BF25F545E0A859D1AE9D41AD38BF43A58591BF229ED2D05E5068E4A63830` |
| DungeonMarketplace.Persistence.dll | `A526C0BD1312F0A7E6EBAA2D12E30B4DF6381913FB670CE5411F950B5D072703` |
| DungeonMarketplace.Core.Data.Tests.dll | `432279689B336B45F080B1240CFDB94FF7A615E1FBA6BA7D6933F5EDBE22C3F6` |
| DungeonMarketplace.Core.Data.Tests.exe | `247422B6A9F349364F45C02CB6D9A0CB8B2BD6999863F8514FEF3DA29A995E00` |

`source-manifest.json` contains all final solution/package compilation inputs (all predating canonical pre-run capture). `published-output-manifest.json` hashes the full published binary/native closure, excluding PDBs. `changed-paths.json` compares against the preserved T01 snapshot because this directory has no Git repository. Post-run docs and verification scripts are separately hashed in `artifact-manifest.json`; no compiled source changed after the run. No copied upstream DLL/project reference/private source inspection was introduced. Exact SDK 9.0.319, net9.0-windows x64/win-x64 and exact NekoLib/provider references remain locked.

A separate **read-only** reopen of this exact canonical publish observed actual loaded `C:\Program Files\dotnet\shared\Microsoft.NETCore.App\9.0.22\coreclr.dll`, native machine 0x8664/process machine 0x0000, exit 0 and no migration/window. This is runtime proof from another PID after the suite, not a claim that package metadata proves the campaign runtime.

## Retained attempts and corrections

| Run | Passed cases | Disposition |
|---|---|---|
| core-data-final-20261124-01 | 26/26 | Retained |
| core-data-final-20261124-02 | 26/26 | Canonical |
| wave-core-attempt-01 | 1/2 | Retained |
| wave-core-attempt-02 | 1/2 | Retained |
| wave-core-attempt-03 | 2/2 | Retained |
| wave-core-campaign-01 | 23/24 | Retained |
| wave-core-campaign-02 | 25/25 | Retained |

The early real ACE failures exposed unsupported implicit Int64 binding; explicit integral Decimal parameters fixed it. Campaign-01's staff failure was fixture ordering after deliberately demoting its operator; setup was reordered, preserving service denial. First published final-01 passed 26/26 but remains superseded by the 600000 work factor/global terminal mutex corrections in final-02. The first final-01 runtime observer missed CLR module enumeration; its rerun and canonical final-02 passed after refreshing process metadata. No failed evidence was overwritten or recast as a pass. `attempt-history.json`, build-01 through build-09, restore-01, original schema freeze and earlier output directories remain.

## Closure and remaining limits

`core-data-final-20261124-02/closure-observation-01.json` confirms zero owned consumer/Host/dotnet processes, zero ACE lock files and zero SQL sessions for all `dmp_core_` wave runtime logins. The dedicated canonical DB is ONLINE and the shared nekolib-sqlserver container remained running. The exact infrastructure/generated-app secret scan checked 92 text files and seven generated scoped credentials with no matches; values were never printed. This is a scoped exact-value check, not complete independent read-audit proof. All provider sessions and background writers are closed; fixtures/output remain for review.

No real serial/COM emulator, live D&D HTTP/image, final visual matching/media, WPF service integration, full module/fault campaign, production schema upgrades/key retirement/reset/disaster policy, cross-user/multi-host lease or real physical timing is accepted by this packet. The upstream 168 suite was not run. Independent judge replay is still required before acceptance and real-actuation/Desktop gates. Original T00/T01/platform/judge evidence and qualified T01 publish are preserved. Preventive isolation remains **NOT ESTABLISHED** and independent read-audit coverage **UNKNOWN**.
