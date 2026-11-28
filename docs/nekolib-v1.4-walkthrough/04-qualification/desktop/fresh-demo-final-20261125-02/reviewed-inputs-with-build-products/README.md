# DungeonMarketplace fresh-install demo

NEKO MARKETPLACE is a Portuguese WPF application for Windows x64, targeting `net9.0-windows` with SDK 9.0.319 and exact NekoLib 1.4.0 NuGet packages. The delivered shell composes the durable Access authority, SQL replication, live SRD importer/cache, customer identity and wallet/history, stock administration, per-unit fulfillment/D10, Idle media, navigation and supervised operations.

The local delivery is `work/desktop-publish/fresh-demo-delivery-20261125-02`. Its source/output hashes, full 49-row disposition, classified dependency evidence and runtime closure are in `qualification/desktop/fresh-demo-final-20261125-02`. Independent final replay is a separate gate; historical packets retain their own scope.

## Run the retained demonstration

```powershell
Set-Location C:\Users\Nekovih\dev\DungeonMarketplace
.\tools\start-fresh-demo.ps1 -WithEmulator
```

This reopens `work/fresh-demo/installation-20261125-01` using its existing CurrentUser DPAPI configuration and identity. It does not seed, reset, expand or reprovision that prepared installation. Keep the same Access file, keys and SQL database between sessions. The launcher verifies the retained release-emulator hash, uses actual paired COM6/COM5 and COM3/COM4, owns the emulator across Watchdog replacements and closes it only after its exact application/Host family has exited. Preserve any already-running session. Close the application normally to end the launcher.

One primary Marketplace shell starts maximized on the monitor containing physical point (2700,-200), with that restore anchor. A losing second executable with the same TerminalId, including a correctly paired copy at another path, exits before another shell. A genuine local-store/provider/configuration failure displays a safe unavailable state; it does not enable SQL-only sales.

Without `-WithEmulator`, the application can browse cached data but sales require a configured, typed-ready controller. Missing media uses an accessible static Idle fallback. The included owner-supplied video loops only while Idle is active and stops decoding on leave/shutdown. Public catalog HTTP and SQL failures retain bounded visible recovery/status paths; the shared SQL server is never stopped by the application.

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

