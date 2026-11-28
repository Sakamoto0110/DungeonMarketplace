# Packages and public API migration

## Sources consulted

- Local authored release notes: `C:\Users\Nekovih\dev\NekoLib\docs\release-notes-2.0.0.md`.
- Local public Data guide: `C:\Users\Nekovih\dev\NekoLib\docs\modules\Data\migrations\querybuilder-structured-api.md`.
- Module references under the same `docs/modules` tree, as each used contract requires.
- Actual official package indices, for example [Core](https://api.nuget.org/v3-flatcontainer/nekolib.core/index.json), [Data](https://api.nuget.org/v3-flatcontainer/nekolib.data/index.json), [Navigation](https://api.nuget.org/v3-flatcontainer/nekolib.navigation/index.json) and [Watchdog.Host](https://api.nuget.org/v3-flatcontainer/nekolib.watchdog.host/index.json).
- Matching 2.0.0 DLL/XML/nuspec/build assets obtained by NuGet restore. Public metadata may be inspected; implementation bodies may not.

## Documentation discrepancy

On 2026-11-28 the local release notes and Data migration guide still label 2.0.0 unreleased and retain an earlier candidate's qualification limitations. The official flat-container indices already advertise 2.0.0. Record both facts: installed-package identity and observed consumer results determine this walkthrough's claim, while old documentation status is not silently treated as updated approval. Search-engine results and gallery HTML were insufficient for release discovery; the official JSON feed was authoritative for availability.

## Initial compatibility map

| Area | Documented change | Consumer action |
| --- | --- | --- |
| Data | Four deprecated QueryBuilder overloads removed | Check actual builder calls; preserve predicates, null behavior and join type when a replacement is needed. |
| Watchdog / Host | Stop-request receipt contract; matching Sidecar deployment | Update the full family and test the actual net9 Sidecar/start/close path. Do not equate request acceptance with process exit. |
| Navigation | Input/Idle/prompt lifecycle fixes; TimeSpan timeout overloads | Review the existing five-minute InputOnly configuration and real Back/modal/signout behavior. Do not opt into an absolute session lifetime without a product request. |
| Diagnostics | Crash root required for file reports; minidump explicit opt-in | Preserve the consumer's intended existing report/dump behavior using documented options. |
| Inspection | Timeout is a shared provider wait budget, not a hard callback-abort guarantee | Keep bounded observations and describe that distinction accurately. |

## Resumed stable release instruction and dependency gate

The owner confirmed stable public 2.0.0 and clarified that the installation command embedded in the package README is stale. The corrected repository README now installs2.0.0; the corrected release notes identify the November 28 release from `8f31843`. Use those authored documents, not the old embedded installation example. No upstream implementation source was consulted.

All 23 live direct NekoLib references now use the exact range `[$(NekoLibFamilyVersion)]`, with `NekoLibFamilyVersion=2.0.0` defined once in `Directory.Build.props`. This includes the legacy helper; there is no live 1.4 package exception. SDK and target framework are unchanged.

Before any resumed tests, executed `dotnet restore` followed by the owner's exact `dotnet list package --include-transitive` command at the consumer root. [Full output](evidence/dotnet-list-package-include-transitive.txt) and [machine-checked gate](evidence/package-gate.json): all 45 listed NekoLib rows, including 22 transitive rows, resolve exactly to2.0.0. All 45 corresponding restored-assets entries are packages, not project references. The 15 unique package IDs include Watchdog.Host. The subsequent complete Release solution build passed with zero warnings/errors.
