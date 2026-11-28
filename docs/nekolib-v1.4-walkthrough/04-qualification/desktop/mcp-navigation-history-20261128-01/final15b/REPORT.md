# Delivery 15b — History unit display correction

Status: **frozen for independent affected-flow and final-artifact review**. Owner qualification passed; independent native visual acceptance is pending. Original delivery 15 was rejected and remains immutable. This report does not promote it or replace its rejection.

## Delivered behavior and exact scope

The stored History snapshots already number units from 1. The two presentation properties in `StaffHistoryPanel.HistoryDisplayRow` incorrectly added 1 again. A single Locker A1 unit was therefore presented as 2, and the first refunded Spring unit was presented as 2. Both presentation properties now render the existing snapshot index directly. A two-unit Spring withdrawal displays 1 and 2, with no phantom third unit. An English comment records the one-based contract next to these formatters.

Three consumer files changed relative to frozen 15:

- `src/DungeonMarketplace.Desktop/Views/Staff/History/StaffHistoryPanel.cs`: the two formatter corrections and a bounded qualification-only read of the actual bound display-row properties.
- `src/DungeonMarketplace.Desktop/Qualification/Mcp/QualificationBridge.cs`: existing `market_snapshot` response optionally includes those current History binding strings. No tool was added and no arbitrary reflection, evaluation, SQL or UIA capability was introduced.
- `tools/start-fresh-demo.ps1`: normal launcher default points to the additive15b publication. MCP remains off by default.

The display read is limited to the first 50 currently loaded rows of the actual list. It requires an active owned/loaded History panel and actual session, makes a fresh authorized `BrowseHistoryAsync` read, and checks the query revision, cancellation lifetime, generation, session and list binding again after awaiting. It refuses stale or unauthorized publication. It reads exactly the `Title`, `Context`, `Amounts`, `Detail` and `Reference` properties used by the real ListBox template; it does not reconstruct a parallel formatter in the test.

No logical unit index, DTO, provider, transaction, credit rule, reservation, product, navigation policy or hardware behavior changed. Core, Persistence and Integrations DLLs are byte-identical to frozen 15. Only `DungeonMarketplace.Desktop.dll` changed among the 76 application files. There was no Catalog work, old-installation migration work, emulator/physical actuation, reset, initialization, grant or financial replay in 15b.

## Qualification outcome

| Check | Result | Evidence |
|---|---|---|
| Complete Release/win-x64 solution build | PASS,0 warnings/errors;9.11 s | `evidence/build15b.log` |
| Final application build after explanatory comment | PASS,0 warnings/errors;6.29 s | `evidence/build15b-comment.log` |
| Actual frozen SDK MCP client/server execution against delivered15b | PASS 26/26 calls,18 tools discovered | `evidence/run01/mcp-transcript.json` |
| A1 withdrawal actual bound Detail | PASS: `Unidade 1: Entregue • preço original 80 • débito 80 • reserva 0 créditos` | call `actual-locker-withdrawal-unit 1` |
| A1 debit actual bound Amounts | PASS: `Grik • histórico · A1 · unidade 1 · preço original 80 créditos` with stored actor below | call `actual-locker-credit-unit 1` |
| First S1 refund actual bound Amounts | PASS: `Poção • qualificação de histórico · S1 · unidade 1 · preço original 10 créditos` with stored actor below | call `actual-refund-first-unit 1` |
| Two-unit S1 actual bound Detail | PASS exact two-line equality: unit 1 and unit 2; no unit 3 | call `actual-two-units1-2-no3` |
| Existing persisted History DTO indices | PASS 1,2 unchanged | call `persisted-indices-stay1-2` |
| Fresh service authorization after expiring only the current real session token | PASS: display read refuses and returns null | call `display-read-requires-fresh-service-authority` |
| Ordinary sync | PASS pending 0/conflicts 0 | call `normal-sync` |
| Ordinary close/drain | PASS app/Host exit 0, workers 0, provider sessions 0, ScrollChrome registrations 0 | cleanup and launcher ownership JSON |
| Strict whole-export equality with old86-event baseline | **FAIL, retained**: existing normal startup recovery metadata/events changed | `evidence/retained-display-parity.json` |
| Declared lifecycle delta and business preservation | PASS 42 checks,10 selected business sets unchanged,88/88 exact SQL receipts | `evidence/declared-lifecycle-and-business-parity.json` |
| Native rendering and remaining visual states | **PENDING independent judge** | No owner Computer Use interaction or screenshot claim |

These are actual MCP protocol calls through the frozen SDK server/client and the real WPF dispatcher, actual navigation/controller, real authenticated service and ACE provider. They are not a renamed shell script, an isolated formatter unit test, a mocked session, or a native visual claim. The existing fixture was reopened without replaying setup. The app PID was 21800; it and its Host PID 42028 closed normally. The transcript binds the loaded Desktop/Core/Persistence/Integrations SHA256 and ModuleVersionId to this exact publication.

The existing History fixture originally used substituted catalog/board responses and an accelerated clock during its separately recorded one-time setup. That original setup is preserved. The 15b reopen used the actual stored ACE records and SQL synchronization, and did not invoke a board. This bounded correction does not repeat the broader delivery 15 functional campaign or claim new hardware coverage.

## Retained data and declared normal lifecycle effect

Fixture: `work/fresh-demo/functional-history-20261128-01`; terminal `DMP-FRESH-f5b8eebb3d8a4fe7`; SQL database `DungeonMarketplace_FreshDemo_f5b8eebb3d8a4fe7` on the existing shared development SQL Server.

The SELECT-only before/after exports preserve all 10 selected business sets exactly: AccountRow, LedgerRow, HoldRow, PurchaseRow, UnitRow, AttemptRow, MovementRow, ResolutionRow, ProductRow and ExemplarRow. OperationRow and every unaffected remote set also match. Accounts remain 6; ledger entries remain 7 and sum 966. No stock quantity, enabled state, held amount, withdrawal disposition, original price or financial record changed.

The strict comparison expected the entire exported state and count 86 to remain identical. It failed because normal startup recovery advanced only the existing S2/S3 busy deadlines and revision 11→12, produced two `ConservativeReuseDeadline` events in one transaction and one system `Recover` audit. Those effects were synchronized by the normal Sync action; local events and exact SQL receipts therefore became 88/88. Existing rows and receipts remain intact. The supplemental comparator checks the exact allowed fields, records and two expected slot identities, rather than hiding or relabeling the strict failure. Its 42 assertions all pass. No attempt was made to repair, reset or investigate unrelated maintenance.

The f5b8 closed baseline for independent reopen is now6accounts/7ledger/sum 966 and 88 exact receipts. The e313 Accounts fixture was not opened during15b; its root-supplied baseline remains 213 accounts/4 ledger/sum 3037/342 receipts. All six protected DPAPI files across the two fixtures match the immutable15 hashes. Both Access files and writer locks were exclusively readable after close; no `.laccdb` sidecars or temporary qualification capability leases remain. The shared SQL Server was not stopped.

## Frozen artifact and source binding

- Application: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-15b\DungeonMarketplace.Desktop.exe`.
- Reused immutable tools: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-tools-20261128-15`; all 66 files match frozen 15. No MCP SDK dependency entered the normal application.
- Source: 215 files, including 152 authored `.cs` files; source ZIP and manifest in this packet. Three changed source files, no added/removed consumer file.
- App: 76 files; only Desktop DLL changed. Normal XAML/resource paths and every other delivered file remain byte-identical. Compilation plus the actual loaded/list-bound WPF run checks the affected presentation path; no XAML/resource definition was modified.

| Binding | SHA256 |
|---|---|
| Desktop DLL | `C2AB022C72671F72A67596C99F091B843C792A82B8AB9AC4B1A58F4B76BBA2EC` |
| Core DLL unchanged | `D14F1F5149C48EAF60B39F44BB9C9E2B3A6FE6E4BA5927CFD5A0D194E7616F8E` |
| Persistence DLL unchanged | `CD9013655304D9A9DC2E0FAE0ECA337EB759B4CCF62D2CF0A93535693E27F22D` |
| Integrations DLL unchanged | `6FCE02057C404454409E894E36100B06EE3EB0DDFE1A684B9BD2CD4EA61B9DB4` |
| Source manifest | `22EA858C33BA7630389957D98BE7C3A6E220660A71A0C77AD3E04C4F5006FD53` |
| App manifest | `6F3C168268D07A91B0B9931E8339C0D51B7DE7853323AD37A7E6A7DCA8D1C5E7` |
| Reused tools manifest | `60B21F1D579A1C434C627C1627F1797523AAA6B5A1FC33E56412FDA55CB5FE34` |
| Source ZIP | `323C558F0A757E2B882FFECC5585D7E5265E97F28E1888418C648BA80136BCC6` |

`tested-publication-binding.json` binds the actual 26-call transcript to the delivered managed modules; `runtime-handoff.json` records product-scoped CIM 0, exclusive file reads and protected-file identity. `output-delta-from 15.json` and `source-delta-from 15.json` identify the exact correction scope. `evidence-manifest.json` binds copied owner evidence, and `packet-seal.json` binds the final report, archive and manifests without a self-hash cycle.

The original independent rejection remains at `qualification/judge-fresh-demo/mcp-navigation-history-followup/final15-own/independent-partial-review.md` as referenced by root (SHA256 `70162883D9C137E4735A28A35A91D8E915BBEC32D50F34DA79A726EDB2DCD205`). Original delivery 15 application/source/tools/evidence and the original native JPEG are preserved; no15b screenshot has been substituted for them.

## Handoff and limits

Source/application/tools were frozen before the root-controlled runtime transfer. The owner releases every app, Host, provider, MCP client/server and emulator runtime, and performs only report/evidence/seal work afterward. The independent judge should arrange states through the exact frozen MCP tools and use Computer Use only for visual capture at physical monitor anchor(2700,-200), with the app normally maximized. Focus on corrected A1/refund/multiunit labels and final-artifact visual revalidation; do not initialize either retained fixture or replay any grants/withdrawals.

This owner packet is ready for independent acceptance; it is not itself a native acceptance verdict. Physical touch, new hardware actuation, broad historical campaigns, Catalog redesign and old-installation database migration maintenance were not run or added in 15b. Existing pending/deferred scope from prior deliveries remains so.
