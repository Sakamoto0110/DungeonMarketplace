# Public API and build contract summary

This is a consumer preparation index, not an upstream implementation review. Use the pinned public references and NuGet XML for overloads, ownership, cancellation and error semantics. No third-party source, symbol file, Source Link or decompilation was read.

## Future executable properties

Set these in the sole WPF executable after contract freeze:

```xml
<TargetFramework>net9.0-windows</TargetFramework>
<UseWPF>true</UseWPF>
<PlatformTarget>x64</PlatformTarget>
<RuntimeIdentifier>win-x64</RuntimeIdentifier>
<Prefer32Bit>false</Prefer32Bit>
<NekoLibWatchdogAutoBootstrap>true</NekoLibWatchdogAutoBootstrap>
<NekoLibWatchdogHostingMode>Sidecar</NekoLibWatchdogHostingMode>
<NekoLibWatchdogHostDeploy>true</NekoLibWatchdogHostDeploy>
<NekoLibWatchdogHostRid>win-x64</NekoLibWatchdogHostRid>
```

Pin SDK 9.0.319 through the future new consumer's global.json. The package generator requires a Roslyn 4.12 compatible compiler. Reference both `NekoLib.Watchdog` and `NekoLib.Watchdog.Host` directly at exact 1.4.0, as well as the other applicable modules. Do not combine manual EnsureStarted with automatic bootstrap. Do not trim or use NativeAOT in this integration.

The Host owns `<output>/NekoLib.Watchdog.Host/`; build/publish replace that child directory. The modern x64 payload is framework dependent and requires x64 .NET 9. Configure application policy before automatic WPF Loaded activation. Capture `WatchdogAutoBootstrap.Warning`, actual `IsActive`, distinct Host PID and structured Pipes status. A package reference or copied payload does not prove attachment. Finish consumer cleanup before `WatchdogController.Shutdown`.

Use the public Watchdog/Host references for exact property defaults and failure behavior. Host has no compile-time public types. Native hang recovery defaults to a 30 second startup grace and 15 second consecutive failed native probe interval. A normal modal loop and a brief stall must remain negative controls; a worker heartbeat is not the UI responsiveness proof.

Sources: [Watchdog reference](https://raw.githubusercontent.com/Sakamoto0110/NekoLib/v1.4.0/docs/modules/Watchdog/REFERENCE.md), [Host reference](https://raw.githubusercontent.com/Sakamoto0110/NekoLib/v1.4.0/docs/modules/WatchdogHost/REFERENCE.md). Local copies are under `../../dependencies/NekoLib/1.4.0/docs/docs/modules/`.

## Module API entry points

| Module | Consumer-facing public entry points | Qualification |
|---|---|---|
| Core | ILogger, ITelemetry, IInspectionRecorder, snapshot contracts | F01 correlated purchase across components |
| Logging | Logger, LoggerOptions, RollingFileLogSink, GetRecentEntries | F02 bounds, flush, synthetic secret scan |
| Telemetry | TelemetryPipeline, StartOperation, Checkpoint, Complete | F03 unit/sync timing and terminal outcome |
| Inspection | InspectionRuntime, RegisterStateProvider, CaptureSnapshot | F04 bounded passive status, partial provider |
| Diagnostics | CrashHandler, CrashHandlerOptions, Install, bundle result events | F05 one incident, partial/failure evidence |
| Diagnostics.Windows | WindowsCrash.HookWpf; optional synthetic-only dump API | F06 dispatcher ownership, fatal/recoverable |
| Http | HttpEndpoint, HttpApiCatalog, HttpApiClient.SendAsync, response Headers | F07 actual D&D import, locale and offline |
| Navigation | PageNavBootstrap, NavigationService, NavigationSession, IGuard, IPageStateful, IBackgroundLoadable | F08 lifecycle, reuse/load modes, session reset |
| Navigation.Wpf | WpfPlatformAdapter, PageView, WPF surfaces and blocker | F09 native focus, nested modals, late completion |
| Data | DatabaseGateway, DbSession, QueryBuilder, Access/SqlServer translators | F10 real ACE and SQL transaction/replay |
| Mvvm | ViewModelBase.SetProperty, RelayCommand, RelayCommand<T> | F11 changes/commands and direct service denial |
| Devices | SerialCommTransport, IHardwareProtocol, HardwareEngine, ICommTransport | F12 real paired COM, validated framing |
| Pipes | PipeClient, PipeClientOptions, SendAsync | F13 genuine separate Host status/error |
| Watchdog | WatchdogAutoBootstrap, WatchdogOptions, WatchdogController | F14 real lifecycle, crash/hang/stop |
| Watchdog.Host | Direct package deployment contract; no public types | F15 exact payload, handshake, restart, cleanup |

All fourteen managed modules have XML extracted for their modern and legacy targets. Select modern XML (`net9.0` or `net9.0-windows7.0` as the inventory declares) for the selected consumer. No call signature was inferred from private code.

## Data and physical boundaries

Accepted provider pins for the next build are System.Data.OleDb 9.0.23 and Microsoft.Data.SqlClient 7.1.2; declared groups are in package-dependency-metadata.json. The future lock graph must close their transitive dependencies and native x64 assets. NekoLib.Data does not supply the concrete connection provider. Actual x64 ACE open/write/rollback and conditional uniqueness remain mandatory.

Use Access as the exclusive operational writer. Never span serial/HTTP/SQL work with an Access transaction. OleDb parameters follow placeholder occurrence order. The sync interval is two minutes; remote receipt/projection commit atomically and retries preserve event identity.

The owner-approved D10 update permits operator/admin/superuser resolution of an unknown attempt only with reason/evidence, consuming or releasing the existing hold at its original price, without actuation. Settled-charge refunds and discretionary credit changes remain admin/superuser-only. This update is newer than the initial handoff proposal.

Spring: exactly one accepted 2500 ms LED command per unit, serialized and paced. Locker: one accepted 7500 ms opening cycle; established opening fulfills even if content remains. Unknown persists holds and is never resent automatically, including after restart. Neither board reports physical removal sensors.
