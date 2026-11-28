# DungeonMarketplace

DungeonMarketplace is a Windows x64 WPF kiosk built with the published NekoLib packages. A customer buys supplies from a **Spring** channel or collects an individual item from a **Locker**. The application records inventory and wallet changes in Access and synchronizes events to SQL Server. The UI is in Brazilian Portuguese.

This guide covers build 19 on `migration/nekolib-2.0`, validated at `c764245` with **NekoLib 2.0.0**. The original 1.4.0 baseline is `38612cb`. See the native kiosk screen, the resolved package versions and the five tests that already failed on 1.4 in the linked records. [WPF screenshot](docs/Nekolib-2.0-walkthrough/evidence/native/nekolib2-supervision.jpg) · [2.0 migration report](docs/Nekolib-2.0-walkthrough/FINAL-REPORT.md) · [1.4 walkthrough](docs/nekolib-v1.4-walkthrough/README.md)

## Choose what to test

| Goal | Requirements |
| --- | --- |
| Review the application | The Git checkout contains the walkthroughs, native screenshots and test reports. |
| Build from source | Windows x64, Git LFS for the Idle video, the **.NET SDK 9.0.319** pinned in `global.json`, and NuGet access. [SDK downloads](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) |
| Run the kiosk | **.NET 9 Windows Desktop Runtime x64** and **ACE 16 x64**. A fresh installation also needs a SQL Server development instance on `127.0.0.1:1433`. Once provisioned, the kiosk can browse cached data while SQL is offline. Browsing works without an emulator or a COM driver. [Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) · [Access Runtime](https://support.microsoft.com/en-us/office/download-and-install-microsoft-365-access-runtime-185c5a32-8ba9-491e-ac76-91cbe3ea09c9) |
| Import products | A demo Superuser account and HTTPS access to the D&D 5e SRD API. |
| Try the board protocols on their own | The Windows x64 self-contained **NekoPcbEmulator 1.2.1** release includes both boards and a TestClient for TCP or named pipes. These two modes work without com0com. [Emulator release](https://github.com/Sakamoto0110/NekoPcbEmulator/releases/tag/v1.2.1) |
| Run a withdrawal or diagnostic through build 19 | The kiosk uses serial COM for its two emulated controllers. For this virtual serial setup, install **com0com** and configure the two pairs below. The emulator opens existing ports. [com0com project](https://sourceforge.net/projects/com0com/) |

## Hardware transports

| Transport | PCB-A (Spring) | PCB-B (Locker) | Client in the documented setup |
| --- | --- | --- | --- |
| TCP on localhost | `127.0.0.1:5001` | `127.0.0.1:5002` | Emulator TestClient |
| Windows named pipes | `\\.\pipe\pcb-a` | `\\.\pipe\pcb-b` | Emulator TestClient with `--pipe` |
| Virtual serial | Kiosk **COM6** ↔ emulator **COM5** | Kiosk **COM3** ↔ emulator **COM4** | DungeonMarketplace build 19, 115200 baud, 8 data bits, no parity, 1 stop bit, no flow control |

NekoLib Devices supplies `SerialCommTransport`, `TcpCommTransport` and `NamedPipeCommTransport` behind `ICommTransport`. Build 19 wires its withdrawal adapter to serial. A kiosk selector for all three transports is in development. The verification record above applies to the named build.

**Try a board without a serial driver.** Extract the emulator release. In one PowerShell window, run `.\NekoPcbEmulator.App.exe --power all`. In another window in the same directory, run `.\NekoPcbEmulator.TestClient.exe a` and enter `SYS ID;` to identify PCB-A over TCP. For named pipes, restart the emulator with `--pipe --power all` and the TestClient with `a --pipe`. The `b` client opens the PCB-B prompt.

## Run a compact distribution

On a workstation with a provisioned installation, open `Start.cmd` to browse. To try the virtual hardware:

1. Configure the two COM pairs in the table above. In the compact package directory, open **`Start-Emulator.cmd` first**, then **`Start.cmd`**. One emulator process hosts both boards. If the kiosk was open, close and reopen it through `Start.cmd` so the launcher can pass the emulator process ID.
2. In `Sistema` → `Supervisão`, choose `Verificar conexão dos controladores`. As Superuser, open `Testes do emulador` and pulse a channel to see its LED. This diagnostic also works with an empty inventory.
3. Close the kiosk and then the emulator. The 1.4 and 2.0 packages use the same serial endpoints, so run one serial demonstration at a time.

The compact distribution includes the emulator and launchers. Its prepared Access file, SQL login and Windows CurrentUser DPAPI keys belong to the installation that created them. For a different Windows account or machine, create a fresh installation as described below.

## Build and provision from the Git checkout

Run in PowerShell from the repository root on `migration/nekolib-2.0`:

```powershell
git lfs pull
$publication = Join-Path $PWD 'work\review-publish'
$data = Join-Path $PWD 'work\review-data'
dotnet restore DungeonMarketplace.sln --configfile NuGet.Config --locked-mode
dotnet build DungeonMarketplace.sln -c Release --no-restore
dotnet publish src/DungeonMarketplace.Desktop/DungeonMarketplace.Desktop.csproj -c Release -r win-x64 --self-contained false --no-restore -o $publication
```

Use a new data directory for the first run. The provisioner uses SQL Server authentication with the local development `sa` account to create a dedicated database and application login. Supply its password through `NEKOLIB_SQLSERVER_PASSWORD` in the provisioning shell. Initialization exits when it finishes. Start the kiosk with the same data directory on subsequent runs.

```powershell
# First run only, with the development SQL credential in the environment
.\tools\start-fresh-demo.ps1 -Publication $publication -DataDirectory $data -Initialize

# Reopen the same installation for browsing
.\tools\start-fresh-demo.ps1 -Publication $publication -DataDirectory $data
```

To connect a **source-built kiosk** to visible board windows, close the browsing instance and extract the self-contained v1.2.1 release into `work\emulator`. After provisioning and configuring the COM pairs, run:

```powershell
$emulator = (Resolve-Path 'work\emulator\NekoPcbEmulator.App.exe').Path
Set-Content -LiteralPath (Join-Path $data 'emulator-release-path.txt') -Value $emulator -Encoding utf8
$board = Start-Process -FilePath $emulator -ArgumentList '--serial','--com-a','COM5','--com-b','COM4','--power','all' -PassThru
& (Join-Path $publication 'DungeonMarketplace.Desktop.exe') --data-dir $data --emulator-pid $board.Id
```

The kiosk checks the emulator executable identity. The workstation-specific `-WithEmulator` shortcut uses a fixed release path and `--no-main`. The explicit launch above works from an arbitrary checkout path. The standard source build uses the Watchdog sidecar; the compact publication uses SameExecutable supervision.

## Walk through a sale

1. As a Superuser, open `Sistema` → `Catálogo` → `Acessar API` and import a compatible product.
2. In `Alocação`, an Administrator or Superuser assigns the product and its price to a Spring channel or Locker door. In `Estoque`, replenish that position and select `Salvar`. A fresh store has 16 Spring positions and 25 Locker doors, all initially empty.
3. Register a customer, sign in with the username and use the 1,000 welcome credits. Choose a stocked Spring and quantity, or a stocked Locker door, then purchase. The selected Spring pulses for five seconds per unit. A Locker opens for 7.5 seconds.
4. Staff can review the withdrawal and credit history in `Supervisão`. A missing reply keeps the original reservation open for reconciliation.

Fresh provisioning creates the initial staff accounts. Use the credentials supplied for your demo installation. The UI returns to Idle after five minutes without user input and clears the session. Once SQL connectivity is available, the kiosk normally synchronizes committed events every 120 seconds. [Operating contract](contracts/CURRENT.md) · [Fulfillment timing](contracts/fresh-demo-20261125.md)

## Current fulfillment and indication

Spring supports up to 16 physical channels 0..15 and shows assigned products with positive on-hand stock. Its list scrolls independently from the selected product, quantity, integral credit total and purchase action. Each admitted unit uses its original quoted price and one green 5000ms withdrawal; successive units wait at least 5000ms after the preceding accepted ACK. Locker opens green for 7500ms and remains unavailable until its busy interval ends even after early fulfillment.

Confirmed proven-no-effect errors can produce a separately audited red 5000ms emulator status phase through the normal application handler. Eligible explicit waiting status is amber 5000ms. These are EXTRA LED frames using documented commands, and each replaces the previous emulated LED timer. They do not debit, fulfill, restock, refund or resend a withdrawal. NoReply is amber in UI; confirmed IO/protocol/validation failure is red even when physical outcome remains Unknown. An uncertain/quarantined link receives no status write or query-based rearm. Unknown retains original holds until authorized attempt-specific D10 evidence resolves them. Color alone is never physical evidence.

Operator can replenish existing allocation and perform supported D10 reconciliation. API import requires Superuser. Allocation, price changes, credit adjustments and refunds require Administrator or Superuser. Toggle and empty-slot physical test require Superuser, persisted reason and safe resolved/unheld state. Stocked maintenance/removal exceptions, staff reset and a physical spell representation remain pending policy; spells remain unallocatable/unsellable. Development faults and manual status controls additionally require explicit synthetic-fixture/deployment opt-in. Normal automatic error indication does not depend on that opt-in or optional observers.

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
