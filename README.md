# DungeonMarketplace

[![Windows CI](https://github.com/Sakamoto0110/DungeonMarketplace/actions/workflows/windows.yml/badge.svg)](https://github.com/Sakamoto0110/DungeonMarketplace/actions/workflows/windows.yml)
[![Release](https://img.shields.io/github/v/release/Sakamoto0110/DungeonMarketplace)](https://github.com/Sakamoto0110/DungeonMarketplace/releases)

DungeonMarketplace is a Windows x64 WPF kiosk built with the published NekoLib packages. A customer buys supplies from a **Spring** channel or collects an individual item from a **Locker**. The application records inventory and wallet changes in Access and synchronizes events to SQL Server. The UI is in Brazilian Portuguese.

**`main` is the NekoLib 2.0.0 baseline**, including the controller connection page. The original NekoLib 1.4.0 baseline at `38612cb` is preserved on `baseline/nekolib-1.4`. The migration report retains its original build-19 scope. [Download the release](https://github.com/Sakamoto0110/DungeonMarketplace/releases/latest) · [WPF screenshot](docs/Nekolib-2.0-walkthrough/evidence/native/nekolib2-supervision.jpg) · [2.0 migration report](docs/Nekolib-2.0-walkthrough/FINAL-REPORT.md) · [Controller update and tests](docs/Nekolib-2.0-walkthrough/controller-configuration.md) · [1.4 walkthrough](docs/nekolib-v1.4-walkthrough/README.md)

## Install a public release

1. Download the Windows x64 ZIP and `SHA256SUMS.txt` from [Releases](https://github.com/Sakamoto0110/DungeonMarketplace/releases/latest). Compare its hash with `Get-FileHash <zip-path> -Algorithm SHA256`.
2. Extract the **whole ZIP** into a writable directory. Keep the EXE, `Assets`, `Emulator`, launchers and `docs` together.
3. Install **.NET 9 Windows Desktop Runtime x64** and **ACE 16 x64**; prepare SQL Server at **127.0.0.1:1433** as described below.
4. Run **`Initialize.cmd` once**. Enter the local SQL `sa` password when prompted. An authorized provisioning shell may supply `NEKOLIB_SQLSERVER_PASSWORD` instead. The credential is passed through the initialization child's environment, never in command-line arguments.
5. Initialization creates a fresh `demo-data/marketplace.accdb`, a dedicated SQL database/login and new Windows CurrentUser DPAPI-protected configuration and identity keys. It exits after initialization. Open **`Start.cmd`** to run the kiosk.
6. Reopen **`Start.cmd`** on subsequent sessions. Use the same directory to retain accounts, stock, credits and synchronization events.

The public ZIP contains **no workstation database, SQL password or DPAPI keys**. A nonempty `demo-data` directory is refused by initialization; it is never reset. If initialization was interrupted, preserve its existing files while diagnosing it. These releases target **fresh installations**; old-installation database migration remains deferred.

The compact app is framework-dependent, with **zero loose DLLs**. Its normal dependencies are the installed .NET 9 Desktop Runtime and ACE x64. Watchdog uses **SameExecutable**, so a second headless instance of the same EXE supervises the kiosk; no separate Sidecar is deployed. The official emulator's two executables are also included. The bundled emulator is self-contained and adds no separate .NET 10 installation requirement.

## Choose what to test

For a review of the versioned consumer, start with the [1.4 adoption walkthrough](docs/nekolib-v1.4-walkthrough/README.md) or the [2.0 migration walkthrough](docs/Nekolib-2.0-walkthrough/README.md). The [1.4 fresh-install verdict](docs/nekolib-v1.4-walkthrough/03-outputs/fresh-demo-final-02/independent-review.md) includes independent execution. The [2.0 qualification report](docs/Nekolib-2.0-walkthrough/FINAL-REPORT.md) records the migration runs and outstanding failures. The [independent 2.0 review](docs/Nekolib-2.0-walkthrough/independent-review.md) assessed those saved results without rerunning them.

| Goal | Requirements |
| --- | --- |
| Review the application | The Git checkout contains the walkthroughs, native screenshots and test reports. |
| Build from source | Windows x64, Git LFS for the Idle video, the **.NET SDK 9.0.319** pinned in `global.json`, and NuGet access. [SDK downloads](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) |
| Run the kiosk | **.NET 9 Windows Desktop Runtime x64** and **ACE 16 x64**. A fresh installation also needs a SQL Server development instance on `127.0.0.1:1433`. Once provisioned, the kiosk can browse cached data while SQL is offline. Browsing works without an emulator or a COM driver. [Desktop Runtime](https://dotnet.microsoft.com/en-us/download/dotnet/9.0) · [Access Runtime](https://support.microsoft.com/en-us/office/download-and-install-microsoft-365-access-runtime-185c5a32-8ba9-491e-ac76-91cbe3ea09c9) |
| Import products | A demo Superuser account and HTTPS access to the D&D 5e SRD API. |
| Try the board protocols on their own | The Windows x64 self-contained **NekoPcbEmulator 1.2.1** release includes both boards and a TestClient for TCP or named pipes. These two modes work without com0com. [Emulator release](https://github.com/Sakamoto0110/NekoPcbEmulator/releases/tag/v1.2.1) |
| Connect the updated 2.0 kiosk to the emulated boards | Choose loopback TCP or Windows named pipes for a driver-free setup. For virtual serial, install **com0com** and configure the two port pairs below. The original build 19 and the 1.4 baseline use serial. [com0com project](https://sourceforge.net/projects/com0com/) |

## Hardware transports

| Transport | PCB-A (Spring) | PCB-B (Locker) | Start the emulator from the compact package directory (PowerShell) |
| --- | --- | --- | --- |
| TCP on localhost | `127.0.0.1:5001` | `127.0.0.1:5002` | `.\Emulator\NekoPcbEmulator.App.exe --power all` |
| Windows named pipes | Pipe name `pcb-a` | Pipe name `pcb-b` | `.\Emulator\NekoPcbEmulator.App.exe --pipe --power all` |
| Virtual serial | Kiosk **COM6** ↔ emulator **COM5** | Kiosk **COM3** ↔ emulator **COM4** | `.\Start-Emulator.cmd` (115200 baud, 8N1, no flow control) |

The public ZIP also supplies **`Start-Emulator-Tcp.cmd`** and **`Start-Emulator-Pipe.cmd`** for the first two rows. **com0com is required only for virtual serial.** TCP and named pipes work without a serial driver. Start the emulator manually with matching endpoints and power both boards. Open **`DungeonMarketplace.Desktop.exe` directly** or use `Start.cmd`; both connect to the saved endpoints without an emulator PID, launcher or executable-path binding. The launchers are conveniences and never automatically start or stop an emulator.

### Configure com0com for serial

Download [com0com](https://sourceforge.net/projects/com0com/) from its [official packages](https://sourceforge.net/projects/com0com/files/com0com/) and install a signed driver compatible with your Windows installation. Installation can require administrator rights and a reboot. Use its setup application to create or rename two **separate** pairs:

| Board | Emulator endpoint | Marketplace endpoint |
| --- | --- | --- |
| Spring / PCB-A | **COM5** | **COM6** |
| Locker / PCB-B | **COM4** | **COM3** |

Confirm that all four ports are present and working in Device Manager. The emulator and kiosk open **opposite ends** of each pair, using **115200 baud, 8 data bits, no parity, 1 stop bit and no flow control**. Close other terminals/test clients holding these ports. The emulator opens existing ports; it does not create or configure the driver. If a compatible driver is unavailable, choose TCP or named pipes. Run one serial demonstration at a time.

The kiosk creates the selected `TcpCommTransport`, `NamedPipeCommTransport` or `SerialCommTransport` for each board and verifies its typed protocol identity. PCB-A full and simplified layouts are supported. **Sistema → Supervisão → Configurar controladores → Testar conexões** retries identification with the active settings; save changed settings and reopen the kiosk to apply them first. This check sends no LED/motor/lock command. [Direct-connection fix and validation](docs/Nekolib-2.0-walkthrough/direct-controller-connections.md) · [Original controller test record](docs/Nekolib-2.0-walkthrough/controller-configuration.md)

**Try a board without a serial driver.** Extract the emulator release. In one PowerShell window, run `.\NekoPcbEmulator.App.exe --power all`. In another window in the same directory, run `.\NekoPcbEmulator.TestClient.exe a` and enter `SYS ID;` to identify PCB-A over TCP. For named pipes, restart the emulator with `--pipe --power all` and the TestClient with `a --pipe`. The `b` client opens the PCB-B prompt.

## Run a compact distribution

On a workstation with a provisioned installation, open `Start.cmd` to browse. To try the virtual hardware:

1. In the updated 2.0 kiosk, sign in as Operator or higher and open `Sistema` → `Supervisão` → `Configurar controladores`. Select a transport and endpoint for Spring and Locker. For a first driver-free trial, select TCP for both and use the defaults in the table. Select `Salvar` and close the kiosk. Cancel or Back discards edits.
2. Start **one** emulator with matching transport/endpoints and both boards powered. The supplied launch commands set the same transport for both emulated boards. Reopen `DungeonMarketplace.Desktop.exe` directly, or use `Start.cmd`, to apply the saved settings.
3. When finished, close the kiosk and then the manually opened emulator. For a virtual serial session, reserve both COM pairs for this package.

The compact distribution includes the emulator and launchers. Its local Access file, SQL login and Windows CurrentUser DPAPI keys are created by `Initialize.cmd` on the destination machine. They belong to that Windows account/installation. For a different account or machine, create another fresh installation rather than copying protected keys.

## Detailed dependencies and SQL Server setup

### Windows, .NET and Access

The application targets **Windows x64 / WPF / net9.0-windows**. From [.NET 9 downloads](https://dotnet.microsoft.com/en-us/download/dotnet/9.0), choose **Desktop Runtime → Windows → x64**. The ordinary .NET Runtime alone does not include WPF; an installation of only .NET 10 does not satisfy this baseline's 9.0 target. Check installed runtimes with `dotnet --list-runtimes` and look for `Microsoft.WindowsDesktop.App 9.0.x`. The source build uses the SDK **9.0.319** pinned in `global.json`.

Install the **x64** [Microsoft 365 Access Runtime](https://support.microsoft.com/en-us/access/download-and-install-microsoft-365-access-runtime), which includes the Access Database Engine. Marketplace requires the `Microsoft.ACE.OLEDB.16.0` provider, plus the ACE/ADOX components used to create its `.accdb`. Microsoft Access does not need to be opened to run the kiosk. Existing Office architecture/installation technology can affect Runtime installation; follow the official compatibility notes. A missing provider or x86/x64 mismatch can result in a database-unavailable startup screen.

### Local SQL Server

The provisioner currently connects to **`127.0.0.1,1433`**, authenticates as **`sa` for initial setup only**, and creates a dedicated development database and application login. Normal launches use that generated login from CurrentUser DPAPI protection. `Start.cmd` removes administrator provisioning variables from the application environment.

You may reuse an existing SQL Server instance with SQL authentication and TCP 1433 enabled. SQL is needed for provisioning and online synchronization/catalog operations; an initialized kiosk retains its local data for offline use. If port 1433 already belongs to a shared development instance, reuse its authorized configuration rather than starting another container on that port.

### Optional: a new Docker SQL Server

Install [Docker Desktop for Windows](https://docs.docker.com/desktop/setup/install/windows-install/) and enable Linux containers, or use an existing local Docker Engine. The following PowerShell example provisions a **new SQL Server 2022 Developer** container, binds it to localhost and retains SQL data in a named volume. It does not initialize Marketplace itself.

```powershell
docker pull mcr.microsoft.com/mssql/server:2022-latest
docker volume create dungeonmarketplace-sql-data

$sqlPassword = Read-Host 'Choose the local SQL sa password' -AsSecureString
$env:MSSQL_SA_PASSWORD = [System.Net.NetworkCredential]::new('', $sqlPassword).Password
try {
    docker run -d --name dungeonmarketplace-sql --restart unless-stopped `
        --publish 127.0.0.1:1433:1433 `
        --mount source=dungeonmarketplace-sql-data,target=/var/opt/mssql `
        --env ACCEPT_EULA=Y --env MSSQL_PID=Developer --env MSSQL_SA_PASSWORD `
        mcr.microsoft.com/mssql/server:2022-latest
} finally {
    Remove-Item Env:MSSQL_SA_PASSWORD
    $sqlPassword.Dispose()
}

docker logs dungeonmarketplace-sql
Test-NetConnection 127.0.0.1 -Port 1433
```

Choose a password accepted by SQL Server's password policy. Wait for its log to report that the server is ready for client connections, then run `Initialize.cmd` and supply that password. The TCP check confirms a listener; initialization additionally checks authentication and creates the schema. See Microsoft's [Docker quickstart](https://learn.microsoft.com/en-us/sql/linux/quickstart-install-connect-docker), [SQL Server downloads](https://www.microsoft.com/en-us/sql-server/sql-server-downloads) and [container troubleshooting](https://learn.microsoft.com/en-us/sql/linux/sql-server-linux-docker-container-troubleshooting).

### NuGet, build tools and emulator

All NekoLib modules are restored from **NuGet.org at exactly 2.0.0** via the central family version. The primary external data packages are **System.Data.OleDb 9.0.23** and **Microsoft.Data.SqlClient 7.1.2**; committed lock files record the complete dependency graph. No NekoLib or emulator implementation source/project reference is needed.

For source publication, install [Git](https://git-scm.com/downloads), [Git LFS](https://git-lfs.com/) and [PowerShell 7](https://learn.microsoft.com/en-us/powershell/scripting/install/installing-powershell-on-windows). `git lfs pull` must hydrate the Idle MP4. The end-user `.cmd` launchers use built-in Windows PowerShell.

The public package includes the complete **NekoPcbEmulator 1.2.1 Windows x64 self-contained ZIP** contents: App, TestClient, protocol docs, version and source-commit record. [Download/inspect the official release](https://github.com/Sakamoto0110/NekoPcbEmulator/releases/tag/v1.2.1). Its own self-contained runtime is included by upstream. Available NuGet license/notice files are retained in the package's `licenses` directory with a package inventory; historical walkthroughs retain their dependency attributions.

## Build and provision from the Git checkout

Run in PowerShell from the repository root on `main`:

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

To connect a **source-built kiosk**, configure its endpoints in **Sistema → Supervisão → Configurar controladores**, save and close the browsing instance. Start an emulator manually with matching endpoints, then open the kiosk directly. For example, with TCP ports 5001/5002:

```powershell
$emulator = (Resolve-Path 'work\emulator\NekoPcbEmulator.App.exe').Path
Start-Process -FilePath $emulator -ArgumentList '--power','all'
& (Join-Path $publication 'DungeonMarketplace.Desktop.exe') --data-dir $data
```

Normal controller connectivity depends on the configured endpoint and typed identity. The separate **emulator-only diagnostic panel** additionally requires verification of the bundled release process; this restriction never blocks normal connections. An optional `--emulator-pid` plus `emulator-release-path.txt` supports qualification with the pinned external release. The standard source build uses the Watchdog sidecar; the compact publication uses SameExecutable supervision.

## Walk through a sale

1. As a Superuser, open `Sistema` → `Alocação` → `Acessar API` and import a compatible product.
2. In `Alocação`, an Administrator or Superuser assigns the product and its price to a Spring channel or Locker door. In `Estoque`, replenish that position and select `Salvar`. A fresh store has 16 Spring positions and 25 Locker doors, all initially empty.
3. Register a customer, sign in with the username and use the 1,000 welcome credits. Choose a stocked Spring and quantity, or a stocked Locker door, then purchase. The selected Spring pulses for five seconds per unit. A Locker opens for 7.5 seconds.
4. Staff can review the withdrawal and credit history in `Supervisão`. A missing reply keeps the original reservation open for reconciliation.

Fresh provisioning creates demo staff accounts **`neko-op`** (Operator), **`neko-adm`** (Administrator) and **`neko-su`** (Superuser), with the demo-only initial password **`123456`**. The fresh store has no imported products, allocations or stock. The UI returns to Idle after five minutes without user input and clears the session. Once SQL connectivity is available, the kiosk normally synchronizes committed events every 120 seconds. [Operating contract](contracts/CURRENT.md) · [Fulfillment timing](contracts/fresh-demo-20261125.md)

## Current fulfillment and indication

Spring supports up to 16 physical channels 0..15 and shows assigned products with positive on-hand stock. Its list scrolls independently from the selected product, quantity, integral credit total and purchase action. Each admitted unit uses its original quoted price and one green 5000ms withdrawal; successive units wait at least 5000ms after the preceding accepted ACK. Locker opens green for 7500ms and remains unavailable until its busy interval ends even after early fulfillment.

Confirmed proven-no-effect errors can produce a separately audited red 5000ms emulator status phase through the normal application handler. Eligible explicit waiting status is amber 5000ms. These are EXTRA LED frames using documented commands, and each replaces the previous emulated LED timer. They do not debit, fulfill, restock, refund or resend a withdrawal. NoReply is amber in UI; confirmed IO/protocol/validation failure is red even when physical outcome remains Unknown. An uncertain/quarantined link receives no status write or query-based rearm. Unknown retains original holds until authorized attempt-specific D10 evidence resolves them. Color alone is never physical evidence.

Operator can replenish existing allocation and perform supported D10 reconciliation. API import requires Superuser. Allocation, price changes, credit adjustments and refunds require Administrator or Superuser. Toggle and empty-slot physical test require Superuser, persisted reason and safe resolved/unheld state. Stocked maintenance/removal exceptions, staff reset and a physical spell representation remain pending policy; spells remain unallocatable/unsellable. Development faults and manual status controls additionally require explicit synthetic-fixture/deployment opt-in. Normal automatic error indication does not depend on that opt-in or optional observers.

## Physical source map

All authored files are real disk files included by the SDK globs; solution folders group the buildable projects. Entry points and the App/MainWindow XAML pairs stay at the Desktop project root.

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

The historical `tools/DungeonMarketplace.PositionOfferLegacyProbe` remains on disk as an archived qualification helper. It binds to a specific workstation's older published binaries and is excluded from the portable solution/CI. Its implementation and deferred maintenance scenarios are unchanged; normal source builds require no archived `work` output.

## CI, releases and local verification

The [Windows workflow](https://github.com/Sakamoto0110/DungeonMarketplace/blob/main/.github/workflows/windows.yml) runs on `main` pushes, pull requests and version tags. It restores locked dependencies, checks the exact NekoLib family, builds the whole solution, runs protocol codecs and release-emulator TCP/named-pipe identification, then verifies/packages the compact distribution. Tags matching `version.json` publish the tested ZIP and SHA256 checksum to GitHub Releases.

Run the same bounded tests locally with fresh run identifiers:

```powershell
dotnet run --project tests/DungeonMarketplace.Core.Data.Tests -c Release --no-build -- local-codecs-01 --codecs
$emulator = ./tools/Get-ReleaseEmulator.ps1 -Destination ./work/ci-emulator
dotnet run --project tests/DungeonMarketplace.Core.Data.Tests -c Release --no-build -- local-connections-01 --controller-connections $emulator
./tools/Publish-Release.ps1 -OutputDirectory ./work/release-output
```

The connection check uses the official hash-verified emulator and sends identification requests only, with no withdrawal, light/motor/lock command, stock or credit change. Each run identifier must be new; previous evidence is preserved. Do not invoke the test console without an explicit selector unless its separate integration fixtures are prepared.

Hosted CI does **not** claim ACE/SQL integration, virtual/physical serial, touch-panel or full business acceptance. The retained [migration report](docs/Nekolib-2.0-walkthrough/FINAL-REPORT.md) and [independent review](docs/Nekolib-2.0-walkthrough/independent-review.md) keep their original scopes, including the five pre-existing broader-harness failures. Fresh-install behavior and previous-installation migration are separate; the latter remains deferred.

### Troubleshooting

| Symptom | Check |
| --- | --- |
| Access initialization/opening fails | ACE **x64**, compatible Office installation and writable package directory. |
| SQL provisioning fails | Server ready on localhost:1433, correct `sa` password and SQL authentication. |
| Initialization refuses existing files | Use `Start.cmd` to reopen. Preserve existing data instead of resetting it. |
| Controllers unavailable | Power both boards and match the configured transport/endpoints. Open the EXE directly; use Configurar controladores → Testar conexões to retry active settings. Uncertain withdrawal journals remain quarantined for authorized reconciliation. |
| TCP connection refused | Matching host/ports, powered emulator; defaults 5001/5002. |
| Pipe connection fails | Match `pcb-a`/`pcb-b`, use `--pipe --power all` in the same Windows session. |
| Serial missing or busy | Working com0com driver, both pairs, opposite endpoints and no competing owner. |
| Moved data fails on another user/PC | Create a fresh installation there; protected keys belong to the original Windows user. |
| Idle video fallback | Keep `Assets/Media` beside the EXE; hydrate Git LFS before source publication. |
| No purchasable positions | Import, allocate and replenish first; fresh positions start empty. |
