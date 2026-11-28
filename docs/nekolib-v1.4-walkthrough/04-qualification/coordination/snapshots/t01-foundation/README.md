# DungeonMarketplace

NEKO MARKETPLACE is a Windows WPF demo under active implementation. The T01 foundation builds on .NET SDK 9.0.319 for `net9.0-windows`, x64 and `win-x64`, using the coordinated NekoLib 1.4.0 NuGet family and automatic external Sidecar hosting.

This foundation is not a working vending terminal yet. Identity, sales, inventory, catalog import, business persistence/replication, board protocols, full navigation and the fault campaign are subsequent implementation waves. No serial actuation is enabled. The public service declarations are in Core; Desktop currently contains only a minimal anonymous shell and the supervision smoke path.

Read [contracts/CURRENT.md](contracts/CURRENT.md) for current interfaces and ownership. Historical preparation snapshots under `qualification/contracts` and `qualification/platform` are retained unchanged. The sole Core/Data owner owns both operational Access and SQL projection schemas; Desktop must use application services.

## Build and launch

```powershell
Set-Location C:\Users\Nekovih\dev\DungeonMarketplace
dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode
dotnet build DungeonMarketplace.sln -c Release --no-restore
.\src\DungeonMarketplace.Desktop\bin\Release\net9.0-windows\win-x64\DungeonMarketplace.Desktop.exe
```

Every test window starts at physical top-left `(2700,-200)`; use one Marketplace window at a time. The shell's Sair action performs cleanup before confirmed Watchdog detach. Do not rebuild/publish over an active Host output directory.

## Foundation qualification

```powershell
.\tools\qualify-foundation.ps1 -RunId t01-owner-review-01
```

The script performs locked restore/build, real headless ACE/SQL primitive checks, publishes to a fresh ignored work directory and observes a single real WPF/Sidecar session. It rejects reused run directories, retains failed attempts, removes infrastructure credential variables from the GUI launch environment and checks native first-show placement and app/Host exit. It does not run upstream qualification or hardware/fault scenarios.

Prerequisites: x64 Desktop runtime 9, x64 ACE 16, ADOX catalog creation, and the existing SQL endpoint `127.0.0.1:1433`. The provisioner consumes the authorized `NEKOLIB_SQLSERVER_PASSWORD` environment route without printing it. It creates only the marked `DungeonMarketplace_Foundation_20261124` database, its dedicated DML-only login/table and a CurrentUser DPAPI credential in ignored `work/foundation/private`. It never resets an existing unknown login or stops the shared server. These fixture tables are not the future operational business schema. Provider errors are reported by structural code only.

See [qualification/foundation/final-report.md](qualification/foundation/final-report.md) for actual results and limits after the wave closes. Source access remains limited to this new consumer; other projects may only supply public docs, package metadata/XML and compiled releases. Preventive read isolation is not established and complete read-audit coverage is UNKNOWN.
