# DungeonMarketplace fresh-install demo

NEKO MARKETPLACE is a Portuguese WPF application for Windows x64, targeting `net9.0-windows` with SDK 9.0.319 and exact NekoLib 1.4.0 NuGet packages. The delivered shell composes the durable Access authority, SQL replication, live SRD importer/cache, customer identity and wallet/history, stock administration, per-unit fulfillment/D10, Idle media, navigation and supervised operations.

The current delivery is `work/desktop-publish/fresh-demo-delivery-20261125-12`. Its catalog-to-stock correction is scoped in `qualification/desktop/catalog-stock-followup-20261125-01`; the accepted delivery09 operator follow-up and delivery02 full49 report remain distinct immutable scopes. Revision11 preserves the selected imported product through approval and pricing, retains resource/locale and per-product price drafts, shows explicit prerequisites/errors and offers a shortcut from stock to catalog and back to the same chosen physical position. Its import-result publication also fences the exact interval while a parent refresh has invalidated the old view but not replaced it yet. Importing does not approve, guess a price, allocate or add units. Earlier automatic stock freshness, native InputOnly five-minute Idle, logoff and emulator diagnostics remain composed; targeted independent review of this new correction is a separate gate. Held delivery10 and its positive/partial evidence remain preserved.

The revision12 organization/adoption follow-up physically groups authored C# files by feature and responsibility, without changing namespaces, public type identities or XAML/schema resource names. Its bounded behavior changes correct unit telemetry outcomes and add explicit catalog Accept/Accept-Language headers while retaining locale and spell-level query parameters. Locker cells share one guarded typed command. HardwareEngine/IHardwareProtocol and QueryBuilder remain isolated read-only experiments; the normal withdrawal adapter is byte-identical to revision11. The earlier delivery11 catalog correction and all prior verdicts retain their own scope. See `qualification/desktop/organization-adoption-20261125-01` for the move ledger, exact Release bindings and bounded evidence.

## Run the retained demonstration

```powershell
Set-Location C:\Users\Nekovih\dev\DungeonMarketplace
.\tools\start-fresh-demo.ps1 -WithEmulator
```

This reopens `work/fresh-demo/installation-20261125-01` using its existing CurrentUser DPAPI configuration and identity. It does not seed, reset, expand or reprovision that prepared installation. Keep the same Access file, keys and SQL database between sessions. The launcher verifies the retained release-emulator hash, uses actual paired COM6/COM5 and COM3/COM4, owns the emulator across Watchdog replacements and closes it only after its exact application/Host family has exited. Preserve any already-running session. Close the application normally to end the launcher.

One primary Marketplace shell starts maximized on the monitor containing physical point (2700,-200), with that restore anchor. A losing second executable with the same TerminalId, including a correctly paired copy at another path, exits before another shell. A genuine local-store/provider/configuration failure displays a safe unavailable state; it does not enable SQL-only sales.

Without `-WithEmulator`, the application can browse cached data but sales require a configured, typed-ready controller. Missing media uses an accessible static Idle fallback. The included owner-supplied video loops only while Idle is active and stops decoding on leave/shutdown. Public catalog HTTP and SQL failures retain bounded visible recovery/status paths; the shared SQL server is never stopped by the application.

`Sair da conta` uses the existing complete logout lifecycle. After five minutes (300000ms) without native app input, the terminal returns to Idle and clears both session layers, sensitive drafts/pages and history. Background work, synchronization and media do not renew this InputOnly clock. SQL synchronization remains on its separate 120-second schedule.

## Staff stock and emulator controls

In `Sistema` → `Estoque`, select Spring or Locker and then a physical position. Read current product, stock, reserved units, capacity and free space. An Operator can replenish the existing assignment using `Unidades que você está adicionando` and its live preview. Administrator/Superuser can select an approved, priced compatible product and assign an eligible empty position; an explicit action may configure one previously unmodeled physical position at zero stock. Importing or assigning a product adds no units. Use `Catálogo` → `Atualizar catálogo do servidor` or the live import/approval/price tools before assignment when products are unavailable.

For a new API item, an Administrator/Superuser can use `Cadastrar novo item no Catálogo` from stock. Choose `Tipo de item` and the preferred language, press `Buscar itens na API`, select the desired `Item da API` and press `Importar item selecionado • zero unidades`. That exact imported ProductId stays selected in `Produto cadastrado`, with visible approval/current-price/stock-eligibility facts. Press `Aprovar produto selecionado`, enter an explicit positive whole-credit price and press `Salvar preço do produto selecionado`. `Usar produto no Estoque • escolher posição` preserves the chosen location and explains selecting an eligible empty position; allocation and replenishment are still explicit separate actions. Monsters require Locker; spells remain catalog-only. API responses may be English despite the preferred language; provenance is retained. Failed or obsolete asynchronous results cannot replace a newer target/session, and an empty selection/invalid price produces specific feedback.

Routine stock actions generate a descriptive audit context automatically. `Observação (opcional)` may add context; it is never a required manual reason. Missing required product/capacity/quantity fields are reported together beside the fields, with the first focused and drafts preserved. Locker capacity is fixed at one; a name is required only when adding its unit. Category, HP and six labeled attributes are optional; imported values are prefilled only when available. Existing explicit D10/credit/physical-maintenance evidence and reasons remain required.

`Sistema` → `Testes do emulador` is available to persisted Superusers with a verified owned release emulator even when development fault tools are OFF. Its 16 Spring and 25 Locker buttons, plus batch actions, light the actual emulator; WPF does not draw virtual lamps. Diagnostics includes stocked and unmapped physical addresses without changing stock, allocations, exemplars, balances or Enabled flags. Each finite green command is counted separately from withdrawals/status commands. Busy, held, Unknown, unhealthy or unverified channels are blocked. Cancel/logoff/shutdown stops future writes, drains an admitted ACK and preserves the finite pulse expiry. No retry or restart/sync replay is permitted. These emulator-only diagnostics do not authorize stocked physical-device maintenance.

## Create another new installation

Use a new empty dedicated path, an installed matching x64 ACE provider, the existing SQL instance at 127.0.0.1:1433, and the established `NEKOLIB_SQLSERVER_PASSWORD` provisioning environment route. Do not print or save its plaintext value.

```powershell
.\tools\start-fresh-demo.ps1 -DataDirectory 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\another-new-installation' -Initialize -WithEmulator
# Later sessions: use the SAME path, without -Initialize.
.\tools\start-fresh-demo.ps1 -DataDirectory 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\another-new-installation' -WithEmulator
```

Initialization creates a distinct Access file, dedicated development SQL database/login and protected configuration. Staff provisioning occurs only when the local store was actually created; reopen never restores changed staff credentials or stock. Obtain the existing locally established staff credentials through the owner's protected route. Ordinary customer signup uses personal name, unique username, unique email and password; username is used for login. Repeated personal names/passwords are allowed. Exactly 1,000 welcome credits are committed with account creation once.

Prior-installation maintenance is deferred and unavailable through this route. Do not point initialization at earlier installations or copy/reset their keys. The normal prepared fixture must not be used for destructive qualification; marked `functional-*` installations have separate retained identities and SQL stores.

## Current fulfillment and indication

Spring supports up to 16 physical channels 0..15 and shows assigned products with positive on-hand stock. Its list scrolls independently from the selected product, quantity, integral credit total and purchase action. Each admitted unit uses its original quoted price and one green 5000ms withdrawal; successive units wait at least 5000ms after the preceding accepted ACK. Locker opens green for 7500ms and remains unavailable until its busy interval ends even after early fulfillment.

Confirmed proven-no-effect errors can produce a separately audited red 5000ms emulator status phase through the normal application handler. Eligible explicit waiting status is amber 5000ms. These are EXTRA LED frames using documented commands, and each replaces the previous emulated LED timer. They do not debit, fulfill, restock, refund or resend a withdrawal. NoReply is amber in UI; confirmed IO/protocol/validation failure is red even when physical outcome remains Unknown. An uncertain/quarantined link receives no status write or query-based rearm. Unknown retains original holds until authorized attempt-specific D10 evidence resolves them. Color alone is never physical evidence.

Operator can replenish existing allocation and perform supported D10 reconciliation. Approval/import/allocation/price/credit/refund require Administrator or Superuser. Toggle and empty-slot physical test require Superuser, persisted reason and safe resolved/unheld state. Stocked maintenance/removal exceptions, staff reset and a physical spell representation remain pending policy; spells remain unallocatable/unsellable. Development faults and manual status controls additionally require explicit synthetic-fixture/deployment opt-in. Normal automatic error indication does not depend on that opt-in or optional observers.

## Build and evidence

```powershell
dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode
dotnet build DungeonMarketplace.sln -c Release --no-restore
dotnet publish src/DungeonMarketplace.Desktop/DungeonMarketplace.Desktop.csproj -c Release -r win-x64 --self-contained false -o work/desktop-publish/a-new-candidate
```

Never replace a frozen delivery with a later build. See [current contract](contracts/CURRENT.md) and [current timing/status amendment](contracts/fresh-demo-20261125.md). Access remains the operational authority. SQL receives immutable effect groups and unique receipts, normally every 120 seconds, without driving hardware. Real ACE/SQL and actual release-emulator/COM cases are distinguished from explicit serial peers, substitute boards and accelerated clocks. Physical PCB hardware and native touch input were not observed. Preventive source isolation and complete independent read auditing remain UNKNOWN.


## Physical source map

All authored files are real disk files included by the SDK globs; solution folders only group the eight buildable projects. Entry points and the App/MainWindow XAML pairs stay at the Desktop project root.

| Project | Responsibilities |
|---|---|
| `src/DungeonMarketplace.Desktop/Views` | Home, Spring, Locker, Account, Authentication, Idle and Staff (Catalog, Inventory, Diagnostics) views |
| `src/DungeonMarketplace.Desktop/Presentation` | Shared controls/design and view model |
| `src/DungeonMarketplace.Desktop/Runtime` | Composition, observability and supervision |
| `src/DungeonMarketplace.Desktop/Qualification` | Explicit campaigns, fixtures and media review helpers |
| `src/DungeonMarketplace.Core` | Common, Identity, Wallet, Catalog, Inventory, Fulfillment, Devices, Sync and persistence contracts |
| `src/DungeonMarketplace.Persistence` | Stores, Security, Catalog, Inventory, Fulfillment, Wallet, Administration, Devices, Sync and existing Schema resources |
| `src/DungeonMarketplace.Integrations` | Catalog HTTP, media cache, devices and protocol codecs |
| `tests/DungeonMarketplace.Core.Data.Tests` | Entry point, infrastructure and scenario families; run only explicitly selected applicable cases |
| `tools` | FoundationProbe, FunctionalProbe and bounded AdoptionProbe; launcher at tools root |

The organization ledger maps historical source paths to live files; immutable reports/archives retain their original paths. No deferred old-installation scenario was run by this follow-up.
