# DungeonMarketplace

NEKO MARKETPLACE is a Windows WPF demo under active implementation. The solution uses .NET SDK 9.0.319, net9.0-windows, x64/win-x64, exact coordinated NekoLib 1.4.0 NuGet packages and the accepted OleDb 9.0.23 / SqlClient 7.1.2 providers.

Core/Data implements durable headless identity, wallets, inventory, per-unit fulfillment/reconciliation and Access-to-SQL replication. Desktop remains the minimal anonymous T01 shell; it is not connected to these services yet. No real serial controller, live D&D source or complete vending UI is enabled. Headless qualification uses real ACE/SQL and explicitly substituted board, catalog source and accelerated cycle/lease clock.

Read [contracts/CURRENT.md](contracts/CURRENT.md), [public API](contracts/v1.2.0/public-api.md), [transaction map](contracts/v1.2.0/transaction-map.md) and the [sender fairness amendment](contracts/v1.2.1/delta.md). The sole Core/Data owner owns both schemas/repositories and sync. Desktop consumes services without database side channels.

## Build

```powershell
Set-Location C:\Users\Nekovih\dev\DungeonMarketplace
dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode
dotnet build DungeonMarketplace.sln -c Release --no-restore
```

The exact qualified T01 source backup and published output remain preserved separately. Building live sources does not replace that historical qualification. The shell can still be launched from src/DungeonMarketplace.Desktop/bin/Release/net9.0-windows/win-x64; visible tests use one window at physical (2700,-200), including replacements. This Core/Data wave runs no GUI tests.

## Headless real-store qualification

```powershell
.\tools\qualify-core-data.ps1 -RunId core-data-owner-review-01
.\tools\observe-core-data-runtime.ps1 -RunId core-data-owner-review-01
```

Use a fresh RunId. The script retains locked restore/build/publish logs and hashes exact managed DLLs/executable before running the published suite. Synthetic fixtures live beneath ignored work/core-data/RunId and evidence beneath qualification/core-data/RunId. Each run uses a separate marked SQL database/login. Existing runs are not deleted or silently reused. The runtime command separately reopens the database read-only and observes the same published binary's actual CLR/native architecture.

The provisioner consumes only the authorized NEKOLIB_SQLSERVER_PASSWORD environment route. Its dedicated runtime login has no sysadmin/db_owner/CREATE TABLE and no UPDATE/DELETE on immutable financial/audit/receipt projections. Generated credentials and identity keys are CurrentUser DPAPI-protected outside source. The shared server remains running; outage cases inject failures at the client/fixture boundary.

Access remains operational authority. Account+welcome+outbox, holds/admission, dispatch marker, original-price effects and D10 resolution are atomic. Unknown retains original holds and never automatically resends. D10 requires stored, hash-checked, attempt-specific and noncontradictory evidence; Locker contents alone cannot disprove opening. Operator reconciliation consumes/releases original holds only; refunds/adjustments remain Administrator/Superuser. SQL applies complete immutable event groups with receipts and normalized projections. Normal sync interval is 120 seconds.

A same-host global Windows terminal-identity mutex and database-path lease exclude concurrent writers, including a copied path. Mutex ownership/release stays on one dedicated synchronous thread; abandoned ownership requires recovery before admission. No ACL changes were made. New password verifiers use the profiled 600000 PBKDF2-SHA256 work factor (61 ms median here); persisted supported older parameters and changed staff credentials/roles remain preserved.

The first [Core/Data report](qualification/core-data/final-report.md) remains historical. Independent review passed its 26 cases but held T06 for CORE-SYNC-001: a fixed pending prefix starved later independent work and held the local transaction. The [correction report](qualification/core-data-correction/final-report.md) records finite keyset rounds, bounded scan sessions, the >4096 regression and fresh qualification. Independent correction replay is required before transport release.

Original preparation/foundation/judge packets remain intact. Full Desktop, real hardware/live HTTP/media and complete product fault qualification remain future work. Other-project source remains forbidden. Preventive isolation is not established and complete independent read-audit coverage is UNKNOWN.
