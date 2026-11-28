# System navigation follow-up — frozen delivery13

Status: implemented and frozen for independent review. Native acceptance and the coordinator's final verdict remain pending at this handoff. No product writer or application/emulator runtime remains active.

## Result and scope

The footer **Sistema** opens `StaffPage`, a dedicated menu that reads cached session permissions and constructs destination/help buttons only. It does not read stock, products, synchronization or uncertain purchases and does not instantiate hidden area forms. The footer remains visible and disabled for anonymous visitors and Common customers. Operator sees Estoque, Sincronização, Retiradas incertas and Supervisão. Administrator and Superuser see those four plus Catálogo and Contas e créditos.

Six distinct guarded transient `PageView` routes implement the requested destinations: `StaffStockPage`, `StaffCatalogPage`, `StaffSyncPage`, `StaffUncertainPage`, `StaffSupervisionPage` and `StaffAccountsPage`. Each loads and builds only its own area. Normal footer Back goes from any staff area to the menu and from the menu to Home, avoiding a history loop that could reopen a disposed area. Footer Sistema always opens the menu. The duplicate top signout was removed; shell footer signout remains.

Operational help is retained. Superuser-only emulator diagnostics are reachable through Supervisão as a separate `StaffEmulatorPage`; their existing commands and verified-emulator requirement remain. Synthetic qualification is a separate `StaffQualificationPage`, reachable only through the existing Superuser plus enabled-development checks. The six business routes retain role attributes, action entry guards and the unchanged persisted-role service checks. No authorization was moved solely into visibility.

## Page attributes

Per-page policies now use public NekoLib1.4 attributes rather than a shell `ConfigurePages` block. Idle declares `PageMetadata(Role = PageRole.Idle)`, `PageReuse(StrongSingleton)` and `PageTimeout(MainWindow.TerminalIdleTimeoutMs / 1000)`, yielding one Idle page and300 seconds. Home declares StrongSingleton. Spring declares WeakSingleton and LoadBeforeShow; Locker declares WeakSingleton and LoadInBackground. Account and staff destinations declare Transient. Existing RequireAuthenticated/RequireRole attributes remain, with Administrator guards on Catalog/Accounts and Superuser guards on the supplemental routes.

The shell retains assembly registration, the full-shell InputOnly observer, platform hosting, observability and Start. It has no overriding per-page DSL rules or redundant global timeout. The actual running registry was inspected in `system-effective-attribute-policies.json`; this checks effective metadata, not just attribute syntax. Public references used were the staged Navigation `REFERENCE.md` registration/metadata, lifecycle and Idle sections and the shipped NuGet Navigation XML. No SDK or emulator source was read.

## Context, lifecycle and source organization

`StaffWorkspace` holds scalar selection/draft DTOs only, without page/control instances. It is replaced on successful authentication and session clearing. Each transient area captures its workspace and session generation and rejects stale results after navigation/disposal/session replacement. Area buttons check that ownership before admitting actions. Catalog read/import versions retain their existing fences. Retired Catalog panels cannot navigate or publish a notice into the next page's shared state; retired Stock panels cannot change product/quantity/observation drafts.

Catalog → Stock captures the explicitly selected eligible ProductId before leaving the source route. Stock applies it without replacing occupied content. Physical kind/address and per-product price drafts survive both directions; Stock → Catalog selects the actual chosen stock product. Stock drafts are retained by physical position/product and all workspace state is discarded at signout. No import, allocation, replenishment or purchase is automatically repeated by navigation.

Stock entry and refresh read authoritative snapshots. The finite-phase refresh timer remains page-owned and is disposed on leave; a currently busy non-Unknown phase can trigger bounded one-second refreshes when a retired diagnostic page cannot publish its deadline. Unknown remains reserved for reconciliation. The real in-flight diagnostic timing/cancellation campaign was not repeated for this navigation-only delivery; backend device code and binaries remain bound to12.

Area renderers live beside their feature routes in `Views/Staff/{Inventory,Catalog,Sync,Fulfillment,Supervision,Accounts}`. The base contains shared ownership/refresh operations. Existing embedded qualification callers now navigate real routes and await completion; their read-only active-panel handles do not cause the menu to retain forms. Broader historical scenarios were adapted where their old tab assumptions no longer applied, but are not claimed as newly executed.

The frozen manifest contains189 inputs and131 authored C# files:18 added files,22 changed inputs and no removed original input. The solution remains eight projects. All76 publication outputs are accounted for; only `DungeonMarketplace.Desktop.dll` changed from accepted12. The other75 outputs, including Core, Persistence, Integrations, NekoLib/Host and Idle media, are identical. XAML/resource files were not redesigned. Publication12 and its reports remain preserved.

## Executed checks and real dependencies

Full solution Release x64 build: zero warnings and errors (`final-solution-build-attempt02.log`). Windows x64 WPF ran on .NET9 with the matching sidecar Host and normal development-tools-OFF composition. The existing physical2700,-200 maximized startup route was retained. These were programmatic WPF/service checks; they are not native Computer Use clicks, physical touch or physical-PCB qualification.

An explicitly NEW retained installation was created at `work/fresh-demo/functional-system-navigation-20261127-01`: terminal `DMP-FRESH-16207c73ded64cfb`, SQL database `DungeonMarketplace_FreshDemo_16207c73ded64cfb`, actual ACE file and dedicated database on the shared SQL instance. One-time `owner-setup-run01` registered `navigation-customer` with its normal1,000-credit welcome and imported one live SRD Rope identity, approved it and set23 credits. No position was allocated or replenished. Setup converged before the preservation baseline and was never replayed. Credentials remain protected locally and were not copied into the packet.

The exact-final `owner-navigation-final13-run02` passed56 bounded programmatic step assertions. These include effective attributes, all six guarded-route denials for anonymous and customer identities, the Operator four-destination menu, Administrator/Superuser six-destination menus, all permitted area routes, disposal after navigation completion, Back from every area, menu Back to Home, Superuser diagnostic reachability without actuation, footer Sistema from an area, both Catalog/Stock shortcuts with S4 and the same ProductId, unsaved price/quantity/observation preservation, retired-panel rejection and footer logout clearing the workspace. No emulator or serial transport was opened and no financial/stock/physical action was submitted in the navigation run. These56 assertions are not an aggregate with earlier campaigns or the judge's planned coverage rows.

External SELECT-only before/after snapshots show equality for14 local and10 remote selected column sets around all navigation attempts, including exact-final13. This is projection-level business preservation, not whole-database byte equality or a claim that transient authentication/session rows did not change. The customer welcome and catalog preparation are explicit setup effects. No prior prepared installation was opened by this worker.

Exact-final app5740 and Host40756 exited normally. Cleanup recorded zero pending workers and open provider sessions before Watchdog shutdown. The handoff process inventory is empty, Access and its writer-lock file are exclusively readable, and the Access sidecar is absent. Protected-file identities are recorded at handoff for later comparisons. The shared SQL server was never stopped.

## Preserved unsuccessful evidence

`build-run01.log` records four intermediate compile errors and two warnings from the split/probe construction; subsequent builds fixed them and the exact-final build is clean. No failed log was replaced by a successful one.

`owner-navigation-run01` failed its old-menu-disposal assertion after polling `Current`. The public lifecycle contract publishes Current before load/enter/cleanup; the helper was changed to await the documented `Navigated` terminal. `owner-navigation-run02` then passed54 assertions. Those results belong to their candidate artifacts, not the final56-step run.

The first provisional13 run passed profile/routes/back and supplemental diagnostic/footer checks, then threw in an uninstrumented button lookup after a synchronous Stock re-render. The entire publication is preserved as `fresh-demo-delivery-20261127-13-attempt01`, with its output manifest and qualification-helper source. Its original missing-control cause was not conclusively observed. The next helper explicitly settled WPF layout and recorded a button inventory on lookup failure; the final run passed56 assertions. No conclusive original-cause claim is made from that success.

A historical symbol-comparison helper was unavailable: Release uses `DebugType none`, so external/embedded consumer PDB comparison could not run. Its empty initial counts are not a pass. The packet-sealing script also stopped after constructing manifests/archive/freeze because Select-Object could not expand an OrderedDictionary key; tree/summary were completed directly from those already written manifests without changing product inputs or restarting runtime. These helper limitations remain recorded rather than promoted to acceptance evidence.

## Identities and pending review

Publication: `work/desktop-publish/fresh-demo-delivery-20261127-13`.

| Identity | SHA256 |
|---|---|
| Desktop DLL | `84C991C03B574AE2078E920FE32C279183E027A2D0F1B085138E3E879DD50C3F` |
| Source manifest | `DA40629A47EB13326E4E22190C3D7094FE1AABCF43A8231D646CF6D4605825D2` |
| Output manifest | `02F43321945513F1F8E36884FDD6A963BDA4C3B51E90643E81DD5F411E74A4FC` |
| Source archive | `09B99BB63F3E0671B7AFB4C5617D0B1F4CFB479C56E952C66CFF49371511D227` |

The independent judge still owns native footer/profile/menu/six-page/Back/context acceptance and original menu/area screenshots on the required monitor. Root controls runtime transfer and validates the independent report before final acceptance. Physical hardware/touch, broad historical reruns and older-installation database migration maintenance remain outside this focused update. No existing historical result count is expanded or combined.

`evidence-manifest.json` uses final13 packet-relative paths. It excludes itself, `packet-seal.json` and the separately bound `reviewed-source.zip`. Source/publication writers are stopped; only evidence/report work remains authorized for this worker.
