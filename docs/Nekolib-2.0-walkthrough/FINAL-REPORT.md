# Final report — NekoLib 2.0 migration

Disposition: **PASS for the scoped dependency migration and reviewed consumer checks**, following [independent read-only review](independent-review.md). Implementation and scoped runtime verification are complete. The five pre-existing broad-harness failures remain FAIL; this report does not claim complete business requalification.

## Delivered change

- Branch: `migration/nekolib-2.0`, based on clean `main` commit `38612cbd68276ee0bff02f0ce176a9826b8c0a0f`.
- Target: stable **NekoLib 2.0.0 from NuGet.org**, preserving Windows x64, `net9.0-windows` and SDK 9.0.319.
- All **23 direct references in seven live projects** use the central exact family version, including the legacy helper. All **45 resolved NekoLib rows**, of which **22 are transitive**, are **2.0.0** across the solution. There is no live 1.4 package exception.
- Matching NuGet Watchdog.Host payload and managed modules are deployed with the application. Historical 1.4 publications, their frozen helpers and prior verdicts remain unchanged.
- New publication: `work/desktop-publish/fresh-demo-delivery-20261128-19`. The migration branch's launcher selects it; archived launchers still select their original versions.
- No business API rewrite was necessary. Existing structured QueryBuilder calls already use the supported API. The only executable-source edits concern the explicitly scoped disposable MCP migration-run allowlists; normal MCP/dev modes remain off.

No upstream implementation source, decompilation or local NekoLib project reference was used. Documentation, package XML/nuspec metadata, public assembly identities and release binaries were sufficient. [Documentation source hashes](evidence/documentation-sources.json).

## Owner's objective gate

Ran these commands from the consumer root before resumed tests:

```powershell
dotnet restore DungeonMarketplace.sln --force-evaluate --no-cache --source https://api.nuget.org/v3/index.json -v minimal
dotnet list package --include-transitive
```

Restore passed. The full listing is appended below and retained as [the original text output](evidence/dotnet-list-package-include-transitive.txt). The [machine gate](evidence/package-gate.json) verifies every NekoLib Resolved column and corresponding restored package entry. [Package provenance](evidence/package-provenance.json) records all 15 unique archives, source URLs, content hashes and SHA256 values; every source is NuGet.org.

The README embedded in the public package has a stale installation example. The owner explicitly clarified the stable version; the corrected repository README and release notes install/describe 2.0.0. Earlier local “unreleased” documentation was observed before the pause and is retained as a historical difficulty, not a current release claim.

## Results by scope

| Check | Result | Practical meaning |
| --- | --- | --- |
| Full solution Release build, 1.4 baseline | PASS, zero warnings/errors | Starting solution compiles. |
| Required restore/resolved-version gate | PASS, all 45 NekoLib rows exactly 2.0.0 | Tests use the requested package family. |
| Full solution Release build, 2.0 | PASS, zero warnings/errors | All live projects rebuild against 2.0. |
| Published app and Sidecar dependency graphs | PASS | Both deployments declare only 2.0 NekoLib packages. |
| Actual app/Host module identities | PASS, 18 mapped rows at 2.0.0.0 | Observed runtime, rather than package declarations alone. |
| Module-bound HTTP and telemetry probes | PASS | Six captured deterministic requests; language/headers/query preserved; three unit outcomes retain their intended mappings. |
| Module-bound QueryBuilder on real ACE/SQL | PASS | Structured/raw reads, parameter order, repeated and absent-identity queries agree; no DML. |
| Consumer codecs | PASS | Existing wire-codec checks; no real-board actuation claim. |
| Actual WPF/SDK behavior | PASS in scoped checks | 29 actual calls: 28 expected/successful; one wrong-page sync precondition failure retained and corrected by navigation. |
| Data/identity preservation | PASS | 27 complete selected business row sets and three protected fixture files unchanged. |
| Watchdog Ping/Status and shutdown | PASS | Public 2.0 API observations plus actual exit0/closed family, not merely stop acceptance. |
| Five selected broad-harness cases | FAIL on both 1.4 and 2.0 | Identical pre-existing assertions, retained below; not a new five-test pass. |

The WPF run used the existing isolated b86e fixture and one maximized main window on the monitor containing physical `(2700, -200)`. It observed Superuser login, Allocation/API navigation, 237 live API results, actual SDK history Back, real account-dialog opening/cancel, actual synchronization, existing customer login/restrictions and signout to Idle. It submitted no purchase, import, replenishment, credit, allocation Save or actuation.

[Detailed validation](03-validation.md), [runtime checks](evidence/runtime-checks.json), [module bindings](evidence/live-module-bindings.json), [Watchdog status](evidence/watchdog-status.json), [closure](evidence/runtime-closure.json). The app, Sidecar and owned emulator exited normally; worker/provider/scroll counts are zero. The shared SQL server remains running. Normal prepared data was not opened; raw synthetic provider exports stay outside Git in private work.

## Existing failures and migration difficulties

1. **The baseline is not green.** B02-WELCOME and B03-ACCOUNT-CREATE fail SQL receipt/convergence expectations on both package families; their cause was not established in this migration. X17-PARTIAL, I-CATALOG-ROWS and I-HTTP-FIXTURES stop at forbidden import because their fixture defaults to Administrator while the current consumer requires Superuser. The blocked HTTP case is not HTTP coverage. [Exact before/after failures](evidence/baseline-comparison.json).
2. **Release instructions needed correction.** NuGet already exposed 2.0.0 while the initial local notes said unreleased. The owner's resumed instruction and corrected README resolved the intended version; all live references, including the initially considered legacy-helper exception, were moved to 2.0.0.
3. **Qualification plumbing had explicit allowlists.** The first MCP attachment rejected the new run root before any command. Both ends now allow that one migration directory while retaining marked-fixture, process, path, hash and MVID checks. This is not an upstream Pipes failure.
4. **A script used the wrong route.** Sync invoked on Supervision was refused with CommandUnavailable. The script navigated to Sincronização and performed the operation successfully. The original failed expectation remains in its transcript; no initial sync or business write was admitted.
5. **Historical archives are large.** Searches and edits were restricted to live project/source paths and named upstream documentation. The old 1.4 walkthrough and source/evidence copies were not rewritten.

## What made the migration easier

- The coordinated package family retained the package IDs and the .NET 9 / WPF target; no SDK/framework move was necessary.
- QueryBuilder had already been adopted through structured predicates. Removed overloads did not occur in the consumer's actual builder call sites.
- One exact `NekoLibFamilyVersion` property coordinates all direct pins and the Sidecar build. Lock files make the resolved graph reviewable.
- Existing package-bound probes and the disposable MCP separate runtime proof from assumptions about dependencies.
- The current consumer already supplies a crash directory, explicitly requests no native dump, observes InputOnly inactivity and awaits navigation cleanup before shutdown. No new minidump or absolute-session feature was enabled merely to use 2.0.
- Public documentation, matching package XML and metadata were sufficient; upstream source access was unnecessary.

## Limits and disposition

This is a completed package/source migration with scoped runtime evidence. It is **not a green full business acceptance suite**: the five baseline failures remain open. New 2.0 withdrawal/D10/credit-mutation admission, real PCB/touch/LED behavior, a new 300-second inactivity wait, minidump/crash/restart injection, malformed/concurrent initialization and net481 were not qualified here. Earlier 1.4/36-case results retain their own scope.

Old-installation database maintenance remains excluded and was not investigated, repaired or re-evaluated. No database schema resource or maintenance implementation was changed. No main-branch merge or remote push is part of this delivery.

## Reproduce

```powershell
Set-Location C:\Users\Nekovih\dev\DungeonMarketplace
git switch migration/nekolib-2.0
dotnet restore
dotnet list package --include-transitive
dotnet build DungeonMarketplace.sln -c Release --no-restore
.\tools\start-fresh-demo.ps1 -WithEmulator
```

The normal launcher reopens the existing prepared configuration without initialization, qualification MCP or synthetic fault tools. The migration-specific tests used only isolated synthetic data. Published executable: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-19\DungeonMarketplace.Desktop.exe`.

![Original native WPF 2.0 frame](evidence/native/nekolib2-supervision.jpg)

## Appendix — complete requested package listing

The following is the actual `dotnet list package --include-transitive` output. Only trailing console padding is omitted in this Markdown copy; the original text is retained separately.

```text
Project 'DungeonMarketplace.Core' has the following package references
   [net9.0-windows7.0]: No packages were found for this framework.
Project 'DungeonMarketplace.Desktop' has the following package references
   [net9.0-windows7.0]:
   Top-level Package                  Requested   Resolved
   > Microsoft.Data.SqlClient         [7.1.2]     7.1.2
   > NekoLib.Core                     [2.0.0]     2.0.0
   > NekoLib.Data                     [2.0.0]     2.0.0
   > NekoLib.Devices                  [2.0.0]     2.0.0
   > NekoLib.Diagnostics              [2.0.0]     2.0.0
   > NekoLib.Diagnostics.Windows      [2.0.0]     2.0.0
   > NekoLib.Http                     [2.0.0]     2.0.0
   > NekoLib.Inspection               [2.0.0]     2.0.0
   > NekoLib.Logging                  [2.0.0]     2.0.0
   > NekoLib.Mvvm                     [2.0.0]     2.0.0
   > NekoLib.Navigation               [2.0.0]     2.0.0
   > NekoLib.Navigation.Wpf           [2.0.0]     2.0.0
   > NekoLib.Pipes                    [2.0.0]     2.0.0
   > NekoLib.Telemetry                [2.0.0]     2.0.0
   > NekoLib.Watchdog                 [2.0.0]     2.0.0
   > NekoLib.Watchdog.Host            [2.0.0]     2.0.0
   > System.Data.OleDb                [9.0.23]    9.0.23

   Transitive Package                                               Resolved
   > Microsoft.Bcl.Cryptography                                     9.0.21
   > Microsoft.Data.SqlClient.Extensions.Abstractions               7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                      7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                           7.1.2
   > Microsoft.Extensions.Caching.Abstractions                      9.0.21
   > Microsoft.Extensions.Caching.Memory                            9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions          9.0.21
   > Microsoft.Extensions.Logging.Abstractions                      9.0.21
   > Microsoft.Extensions.Options                                   9.0.21
   > Microsoft.Extensions.Primitives                                9.0.21
   > Microsoft.IdentityModel.Abstractions                           8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                          8.16.0
   > Microsoft.IdentityModel.Logging                                8.16.0
   > Microsoft.IdentityModel.Protocols                              8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect                8.16.0
   > Microsoft.IdentityModel.Tokens                                 8.16.0
   > Microsoft.SqlServer.Server                                     1.0.0
   > Newtonsoft.Json                                                13.0.3
   > runtime.android-arm.runtime.native.System.IO.Ports             9.0.0
   > runtime.android-arm64.runtime.native.System.IO.Ports           9.0.0
   > runtime.android-x64.runtime.native.System.IO.Ports             9.0.0
   > runtime.android-x86.runtime.native.System.IO.Ports             9.0.0
   > runtime.linux-arm.runtime.native.System.IO.Ports               9.0.0
   > runtime.linux-arm64.runtime.native.System.IO.Ports             9.0.0
   > runtime.linux-bionic-arm64.runtime.native.System.IO.Ports      9.0.0
   > runtime.linux-bionic-x64.runtime.native.System.IO.Ports        9.0.0
   > runtime.linux-musl-arm.runtime.native.System.IO.Ports          9.0.0
   > runtime.linux-musl-arm64.runtime.native.System.IO.Ports        9.0.0
   > runtime.linux-musl-x64.runtime.native.System.IO.Ports          9.0.0
   > runtime.linux-x64.runtime.native.System.IO.Ports               9.0.0
   > runtime.maccatalyst-arm64.runtime.native.System.IO.Ports       9.0.0
   > runtime.maccatalyst-x64.runtime.native.System.IO.Ports         9.0.0
   > runtime.native.System.IO.Ports                                 9.0.0
   > runtime.osx-arm64.runtime.native.System.IO.Ports               9.0.0
   > runtime.osx-x64.runtime.native.System.IO.Ports                 9.0.0
   > System.Configuration.ConfigurationManager                      9.0.23
   > System.Diagnostics.EventLog                                    9.0.23
   > System.Diagnostics.PerformanceCounter                          9.0.23
   > System.IdentityModel.Tokens.Jwt                                8.16.0
   > System.IO.Ports                                                9.0.0
   > System.Security.Cryptography.Pkcs                              9.0.21
   > System.Security.Cryptography.ProtectedData                     9.0.23
   > System.Threading.RateLimiting                                  9.0.21

Project 'DungeonMarketplace.FoundationProbe' has the following package references
   [net9.0-windows7.0]:
   Top-level Package               Requested   Resolved
   > Microsoft.Data.SqlClient      [7.1.2]     7.1.2
   > NekoLib.Data                  [2.0.0]     2.0.0
   > System.Data.OleDb             [9.0.23]    9.0.23

   Transitive Package                                           Resolved
   > Microsoft.Bcl.Cryptography                                 9.0.21
   > Microsoft.Data.SqlClient.Extensions.Abstractions           7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                  7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                       7.1.2
   > Microsoft.Extensions.Caching.Abstractions                  9.0.21
   > Microsoft.Extensions.Caching.Memory                        9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions      9.0.21
   > Microsoft.Extensions.Logging.Abstractions                  9.0.21
   > Microsoft.Extensions.Options                               9.0.21
   > Microsoft.Extensions.Primitives                            9.0.21
   > Microsoft.IdentityModel.Abstractions                       8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                      8.16.0
   > Microsoft.IdentityModel.Logging                            8.16.0
   > Microsoft.IdentityModel.Protocols                          8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect            8.16.0
   > Microsoft.IdentityModel.Tokens                             8.16.0
   > Microsoft.SqlServer.Server                                 1.0.0
   > System.Configuration.ConfigurationManager                  9.0.23
   > System.Diagnostics.EventLog                                9.0.23
   > System.Diagnostics.PerformanceCounter                      9.0.23
   > System.IdentityModel.Tokens.Jwt                            8.16.0
   > System.Security.Cryptography.Pkcs                          9.0.21
   > System.Security.Cryptography.ProtectedData                 9.0.23
   > System.Threading.RateLimiting                              9.0.21

Project 'DungeonMarketplace.Persistence' has the following package references
   [net9.0-windows7.0]:
   Top-level Package               Requested   Resolved
   > Microsoft.Data.SqlClient      [7.1.2]     7.1.2
   > NekoLib.Data                  [2.0.0]     2.0.0
   > System.Data.OleDb             [9.0.23]    9.0.23

   Transitive Package                                           Resolved
   > Microsoft.Bcl.Cryptography                                 9.0.21
   > Microsoft.Data.SqlClient.Extensions.Abstractions           7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                  7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                       7.1.2
   > Microsoft.Extensions.Caching.Abstractions                  9.0.21
   > Microsoft.Extensions.Caching.Memory                        9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions      9.0.21
   > Microsoft.Extensions.Logging.Abstractions                  9.0.21
   > Microsoft.Extensions.Options                               9.0.21
   > Microsoft.Extensions.Primitives                            9.0.21
   > Microsoft.IdentityModel.Abstractions                       8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                      8.16.0
   > Microsoft.IdentityModel.Logging                            8.16.0
   > Microsoft.IdentityModel.Protocols                          8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect            8.16.0
   > Microsoft.IdentityModel.Tokens                             8.16.0
   > Microsoft.SqlServer.Server                                 1.0.0
   > System.Configuration.ConfigurationManager                  9.0.23
   > System.Diagnostics.EventLog                                9.0.23
   > System.Diagnostics.PerformanceCounter                      9.0.23
   > System.IdentityModel.Tokens.Jwt                            8.16.0
   > System.Security.Cryptography.Pkcs                          9.0.21
   > System.Security.Cryptography.ProtectedData                 9.0.23
   > System.Threading.RateLimiting                              9.0.21

Project 'DungeonMarketplace.Core.Data.Tests' has the following package references
   [net9.0-windows7.0]:
   Transitive Package                                               Resolved
   > Microsoft.Bcl.Cryptography                                     9.0.21
   > Microsoft.Data.SqlClient                                       7.1.2
   > Microsoft.Data.SqlClient.Extensions.Abstractions               7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                      7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                           7.1.2
   > Microsoft.Extensions.Caching.Abstractions                      9.0.21
   > Microsoft.Extensions.Caching.Memory                            9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions          9.0.21
   > Microsoft.Extensions.Logging.Abstractions                      9.0.21
   > Microsoft.Extensions.Options                                   9.0.21
   > Microsoft.Extensions.Primitives                                9.0.21
   > Microsoft.IdentityModel.Abstractions                           8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                          8.16.0
   > Microsoft.IdentityModel.Logging                                8.16.0
   > Microsoft.IdentityModel.Protocols                              8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect                8.16.0
   > Microsoft.IdentityModel.Tokens                                 8.16.0
   > Microsoft.SqlServer.Server                                     1.0.0
   > NekoLib.Data                                                   2.0.0
   > NekoLib.Devices                                                2.0.0
   > NekoLib.Http                                                   2.0.0
   > Newtonsoft.Json                                                13.0.3
   > runtime.android-arm.runtime.native.System.IO.Ports             9.0.0
   > runtime.android-arm64.runtime.native.System.IO.Ports           9.0.0
   > runtime.android-x64.runtime.native.System.IO.Ports             9.0.0
   > runtime.android-x86.runtime.native.System.IO.Ports             9.0.0
   > runtime.linux-arm.runtime.native.System.IO.Ports               9.0.0
   > runtime.linux-arm64.runtime.native.System.IO.Ports             9.0.0
   > runtime.linux-bionic-arm64.runtime.native.System.IO.Ports      9.0.0
   > runtime.linux-bionic-x64.runtime.native.System.IO.Ports        9.0.0
   > runtime.linux-musl-arm.runtime.native.System.IO.Ports          9.0.0
   > runtime.linux-musl-arm64.runtime.native.System.IO.Ports        9.0.0
   > runtime.linux-musl-x64.runtime.native.System.IO.Ports          9.0.0
   > runtime.linux-x64.runtime.native.System.IO.Ports               9.0.0
   > runtime.maccatalyst-arm64.runtime.native.System.IO.Ports       9.0.0
   > runtime.maccatalyst-x64.runtime.native.System.IO.Ports         9.0.0
   > runtime.native.System.IO.Ports                                 9.0.0
   > runtime.osx-arm64.runtime.native.System.IO.Ports               9.0.0
   > runtime.osx-x64.runtime.native.System.IO.Ports                 9.0.0
   > System.Configuration.ConfigurationManager                      9.0.23
   > System.Data.OleDb                                              9.0.23
   > System.Diagnostics.EventLog                                    9.0.23
   > System.Diagnostics.PerformanceCounter                          9.0.23
   > System.IdentityModel.Tokens.Jwt                                8.16.0
   > System.IO.Ports                                                9.0.0
   > System.Security.Cryptography.Pkcs                              9.0.21
   > System.Security.Cryptography.ProtectedData                     9.0.23
   > System.Threading.RateLimiting                                  9.0.21

Project 'DungeonMarketplace.Integrations' has the following package references
   [net9.0-windows7.0]:
   Top-level Package      Requested   Resolved
   > NekoLib.Devices      [2.0.0]     2.0.0
   > NekoLib.Http         [2.0.0]     2.0.0

   Transitive Package                                               Resolved
   > Newtonsoft.Json                                                13.0.3
   > runtime.android-arm.runtime.native.System.IO.Ports             9.0.0
   > runtime.android-arm64.runtime.native.System.IO.Ports           9.0.0
   > runtime.android-x64.runtime.native.System.IO.Ports             9.0.0
   > runtime.android-x86.runtime.native.System.IO.Ports             9.0.0
   > runtime.linux-arm.runtime.native.System.IO.Ports               9.0.0
   > runtime.linux-arm64.runtime.native.System.IO.Ports             9.0.0
   > runtime.linux-bionic-arm64.runtime.native.System.IO.Ports      9.0.0
   > runtime.linux-bionic-x64.runtime.native.System.IO.Ports        9.0.0
   > runtime.linux-musl-arm.runtime.native.System.IO.Ports          9.0.0
   > runtime.linux-musl-arm64.runtime.native.System.IO.Ports        9.0.0
   > runtime.linux-musl-x64.runtime.native.System.IO.Ports          9.0.0
   > runtime.linux-x64.runtime.native.System.IO.Ports               9.0.0
   > runtime.maccatalyst-arm64.runtime.native.System.IO.Ports       9.0.0
   > runtime.maccatalyst-x64.runtime.native.System.IO.Ports         9.0.0
   > runtime.native.System.IO.Ports                                 9.0.0
   > runtime.osx-arm64.runtime.native.System.IO.Ports               9.0.0
   > runtime.osx-x64.runtime.native.System.IO.Ports                 9.0.0
   > System.IO.Ports                                                9.0.0

Project 'DungeonMarketplace.FunctionalProbe' has the following package references
   [net9.0-windows7.0]:
   Top-level Package       Requested   Resolved
   > NekoLib.Pipes         [2.0.0]     2.0.0
   > NekoLib.Watchdog      [2.0.0]     2.0.0

   Transitive Package                                           Resolved
   > Microsoft.Bcl.Cryptography                                 9.0.21
   > Microsoft.Data.SqlClient                                   7.1.2
   > Microsoft.Data.SqlClient.Extensions.Abstractions           7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                  7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                       7.1.2
   > Microsoft.Extensions.Caching.Abstractions                  9.0.21
   > Microsoft.Extensions.Caching.Memory                        9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions      9.0.21
   > Microsoft.Extensions.Logging.Abstractions                  9.0.21
   > Microsoft.Extensions.Options                               9.0.21
   > Microsoft.Extensions.Primitives                            9.0.21
   > Microsoft.IdentityModel.Abstractions                       8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                      8.16.0
   > Microsoft.IdentityModel.Logging                            8.16.0
   > Microsoft.IdentityModel.Protocols                          8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect            8.16.0
   > Microsoft.IdentityModel.Tokens                             8.16.0
   > Microsoft.SqlServer.Server                                 1.0.0
   > NekoLib.Core                                               2.0.0
   > NekoLib.Data                                               2.0.0
   > System.Configuration.ConfigurationManager                  9.0.23
   > System.Data.OleDb                                          9.0.23
   > System.Diagnostics.EventLog                                9.0.23
   > System.Diagnostics.PerformanceCounter                      9.0.23
   > System.IdentityModel.Tokens.Jwt                            8.16.0
   > System.Security.Cryptography.Pkcs                          9.0.21
   > System.Security.Cryptography.ProtectedData                 9.0.23
   > System.Threading.RateLimiting                              9.0.21

Project 'DungeonMarketplace.AdoptionProbe' has the following package references
   [net9.0-windows7.0]:
   Transitive Package                                               Resolved
   > Microsoft.Bcl.Cryptography                                     9.0.21
   > Microsoft.Data.SqlClient                                       7.1.2
   > Microsoft.Data.SqlClient.Extensions.Abstractions               7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                      7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                           7.1.2
   > Microsoft.Extensions.Caching.Abstractions                      9.0.21
   > Microsoft.Extensions.Caching.Memory                            9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions          9.0.21
   > Microsoft.Extensions.Logging.Abstractions                      9.0.21
   > Microsoft.Extensions.Options                                   9.0.21
   > Microsoft.Extensions.Primitives                                9.0.21
   > Microsoft.IdentityModel.Abstractions                           8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                          8.16.0
   > Microsoft.IdentityModel.Logging                                8.16.0
   > Microsoft.IdentityModel.Protocols                              8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect                8.16.0
   > Microsoft.IdentityModel.Tokens                                 8.16.0
   > Microsoft.SqlServer.Server                                     1.0.0
   > NekoLib.Core                                                   2.0.0
   > NekoLib.Data                                                   2.0.0
   > NekoLib.Devices                                                2.0.0
   > NekoLib.Diagnostics                                            2.0.0
   > NekoLib.Diagnostics.Windows                                    2.0.0
   > NekoLib.Http                                                   2.0.0
   > NekoLib.Inspection                                             2.0.0
   > NekoLib.Logging                                                2.0.0
   > NekoLib.Mvvm                                                   2.0.0
   > NekoLib.Navigation                                             2.0.0
   > NekoLib.Navigation.Wpf                                         2.0.0
   > NekoLib.Pipes                                                  2.0.0
   > NekoLib.Telemetry                                              2.0.0
   > NekoLib.Watchdog                                               2.0.0
   > NekoLib.Watchdog.Host                                          2.0.0
   > Newtonsoft.Json                                                13.0.3
   > runtime.android-arm.runtime.native.System.IO.Ports             9.0.0
   > runtime.android-arm64.runtime.native.System.IO.Ports           9.0.0
   > runtime.android-x64.runtime.native.System.IO.Ports             9.0.0
   > runtime.android-x86.runtime.native.System.IO.Ports             9.0.0
   > runtime.linux-arm.runtime.native.System.IO.Ports               9.0.0
   > runtime.linux-arm64.runtime.native.System.IO.Ports             9.0.0
   > runtime.linux-bionic-arm64.runtime.native.System.IO.Ports      9.0.0
   > runtime.linux-bionic-x64.runtime.native.System.IO.Ports        9.0.0
   > runtime.linux-musl-arm.runtime.native.System.IO.Ports          9.0.0
   > runtime.linux-musl-arm64.runtime.native.System.IO.Ports        9.0.0
   > runtime.linux-musl-x64.runtime.native.System.IO.Ports          9.0.0
   > runtime.linux-x64.runtime.native.System.IO.Ports               9.0.0
   > runtime.maccatalyst-arm64.runtime.native.System.IO.Ports       9.0.0
   > runtime.maccatalyst-x64.runtime.native.System.IO.Ports         9.0.0
   > runtime.native.System.IO.Ports                                 9.0.0
   > runtime.osx-arm64.runtime.native.System.IO.Ports               9.0.0
   > runtime.osx-x64.runtime.native.System.IO.Ports                 9.0.0
   > System.Configuration.ConfigurationManager                      9.0.23
   > System.Data.OleDb                                              9.0.23
   > System.Diagnostics.EventLog                                    9.0.23
   > System.Diagnostics.PerformanceCounter                          9.0.23
   > System.IdentityModel.Tokens.Jwt                                8.16.0
   > System.IO.Ports                                                9.0.0
   > System.Security.Cryptography.Pkcs                              9.0.21
   > System.Security.Cryptography.ProtectedData                     9.0.23
   > System.Threading.RateLimiting                                  9.0.21

Project 'DungeonMarketplace.McpServer' has the following package references
   [net9.0-windows7.0]:
   Top-level Package                                 Requested   Resolved
   > Microsoft.Extensions.Hosting                    [10.0.0]    10.0.0
   > ModelContextProtocol                            [2.4.0]     2.4.0
   > NekoLib.Pipes                                   [2.0.0]     2.0.0
   > System.Security.Cryptography.ProtectedData      [9.0.10]    9.0.10

   Transitive Package                                             Resolved
   > Microsoft.Extensions.AI.Abstractions                         10.11.0
   > Microsoft.Extensions.Caching.Abstractions                    10.0.14
   > Microsoft.Extensions.Configuration                           10.0.0
   > Microsoft.Extensions.Configuration.Abstractions              10.0.14
   > Microsoft.Extensions.Configuration.Binder                    10.0.0
   > Microsoft.Extensions.Configuration.CommandLine               10.0.0
   > Microsoft.Extensions.Configuration.EnvironmentVariables      10.0.0
   > Microsoft.Extensions.Configuration.FileExtensions            10.0.0
   > Microsoft.Extensions.Configuration.Json                      10.0.0
   > Microsoft.Extensions.Configuration.UserSecrets               10.0.0
   > Microsoft.Extensions.DependencyInjection                     10.0.0
   > Microsoft.Extensions.DependencyInjection.Abstractions        10.0.14
   > Microsoft.Extensions.Diagnostics                             10.0.0
   > Microsoft.Extensions.Diagnostics.Abstractions                10.0.14
   > Microsoft.Extensions.FileProviders.Abstractions              10.0.14
   > Microsoft.Extensions.FileProviders.Physical                  10.0.0
   > Microsoft.Extensions.FileSystemGlobbing                      10.0.0
   > Microsoft.Extensions.Hosting.Abstractions                    10.0.14
   > Microsoft.Extensions.Logging                                 10.0.0
   > Microsoft.Extensions.Logging.Abstractions                    10.0.14
   > Microsoft.Extensions.Logging.Configuration                   10.0.0
   > Microsoft.Extensions.Logging.Console                         10.0.0
   > Microsoft.Extensions.Logging.Debug                           10.0.0
   > Microsoft.Extensions.Logging.EventLog                        10.0.0
   > Microsoft.Extensions.Logging.EventSource                     10.0.0
   > Microsoft.Extensions.Options                                 10.0.14
   > Microsoft.Extensions.Options.ConfigurationExtensions         10.0.0
   > Microsoft.Extensions.Primitives                              10.0.14
   > ModelContextProtocol.Core                                    2.4.0
   > System.Diagnostics.DiagnosticSource                          10.0.14
   > System.Diagnostics.EventLog                                  10.0.0
   > System.IO.Pipelines                                          10.0.13
   > System.Net.ServerSentEvents                                  10.0.14
   > System.Text.Encodings.Web                                    10.0.13
   > System.Text.Json                                             10.0.13

Project 'DungeonMarketplace.McpClient' has the following package references
   [net9.0-windows7.0]:
   Top-level Package                                 Requested   Resolved
   > ModelContextProtocol                            [2.4.0]     2.4.0
   > System.Security.Cryptography.ProtectedData      [9.0.10]    9.0.10

   Transitive Package                                           Resolved
   > Microsoft.Extensions.AI.Abstractions                       10.11.0
   > Microsoft.Extensions.Caching.Abstractions                  10.0.14
   > Microsoft.Extensions.Configuration.Abstractions            10.0.14
   > Microsoft.Extensions.DependencyInjection.Abstractions      10.0.14
   > Microsoft.Extensions.Diagnostics.Abstractions              10.0.14
   > Microsoft.Extensions.FileProviders.Abstractions            10.0.14
   > Microsoft.Extensions.Hosting.Abstractions                  10.0.14
   > Microsoft.Extensions.Logging.Abstractions                  10.0.14
   > Microsoft.Extensions.Options                               10.0.14
   > Microsoft.Extensions.Primitives                            10.0.14
   > ModelContextProtocol.Core                                  2.4.0
   > System.Diagnostics.DiagnosticSource                        10.0.14
   > System.IO.Pipelines                                        10.0.13
   > System.Net.ServerSentEvents                                10.0.14
   > System.Text.Encodings.Web                                  10.0.13
   > System.Text.Json                                           10.0.13

Project 'DungeonMarketplace.FreshFeatureTool' has the following package references
   [net9.0-windows7.0]:
   Transitive Package                                           Resolved
   > Microsoft.Bcl.Cryptography                                 9.0.21
   > Microsoft.Data.SqlClient                                   7.1.2
   > Microsoft.Data.SqlClient.Extensions.Abstractions           7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                  7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                       7.1.2
   > Microsoft.Extensions.Caching.Abstractions                  9.0.21
   > Microsoft.Extensions.Caching.Memory                        9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions      9.0.21
   > Microsoft.Extensions.Logging.Abstractions                  9.0.21
   > Microsoft.Extensions.Options                               9.0.21
   > Microsoft.Extensions.Primitives                            9.0.21
   > Microsoft.IdentityModel.Abstractions                       8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                      8.16.0
   > Microsoft.IdentityModel.Logging                            8.16.0
   > Microsoft.IdentityModel.Protocols                          8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect            8.16.0
   > Microsoft.IdentityModel.Tokens                             8.16.0
   > Microsoft.SqlServer.Server                                 1.0.0
   > NekoLib.Data                                               2.0.0
   > System.Configuration.ConfigurationManager                  9.0.23
   > System.Data.OleDb                                          9.0.23
   > System.Diagnostics.EventLog                                9.0.23
   > System.Diagnostics.PerformanceCounter                      9.0.23
   > System.IdentityModel.Tokens.Jwt                            8.16.0
   > System.Security.Cryptography.Pkcs                          9.0.21
   > System.Security.Cryptography.ProtectedData                 9.0.23
   > System.Threading.RateLimiting                              9.0.21

Project 'DungeonMarketplace.PositionOfferLegacyProbe' has the following package references
   [net9.0-windows7.0]:
   Top-level Package               Requested   Resolved
   > Microsoft.Data.SqlClient      [7.1.2]     7.1.2
   > NekoLib.Data                  [2.0.0]     2.0.0
   > System.Data.OleDb             [9.0.23]    9.0.23

   Transitive Package                                           Resolved
   > Microsoft.Bcl.Cryptography                                 9.0.21
   > Microsoft.Data.SqlClient.Extensions.Abstractions           7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                  7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                       7.1.2
   > Microsoft.Extensions.Caching.Abstractions                  9.0.21
   > Microsoft.Extensions.Caching.Memory                        9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions      9.0.21
   > Microsoft.Extensions.Logging.Abstractions                  9.0.21
   > Microsoft.Extensions.Options                               9.0.21
   > Microsoft.Extensions.Primitives                            9.0.21
   > Microsoft.IdentityModel.Abstractions                       8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                      8.16.0
   > Microsoft.IdentityModel.Logging                            8.16.0
   > Microsoft.IdentityModel.Protocols                          8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect            8.16.0
   > Microsoft.IdentityModel.Tokens                             8.16.0
   > Microsoft.SqlServer.Server                                 1.0.0
   > System.Configuration.ConfigurationManager                  9.0.23
   > System.Diagnostics.EventLog                                9.0.23
   > System.Diagnostics.PerformanceCounter                      9.0.23
   > System.IdentityModel.Tokens.Jwt                            8.16.0
   > System.Security.Cryptography.Pkcs                          9.0.21
   > System.Security.Cryptography.ProtectedData                 9.0.23
   > System.Threading.RateLimiting                              9.0.21

Project 'DungeonMarketplace.PositionOfferCurrentProbe' has the following package references
   [net9.0-windows7.0]:
   Transitive Package                                           Resolved
   > Microsoft.Bcl.Cryptography                                 9.0.21
   > Microsoft.Data.SqlClient                                   7.1.2
   > Microsoft.Data.SqlClient.Extensions.Abstractions           7.1.2
   > Microsoft.Data.SqlClient.Internal.Logging                  7.1.2
   > Microsoft.Data.SqlClient.SNI.runtime                       7.1.2
   > Microsoft.Extensions.Caching.Abstractions                  9.0.21
   > Microsoft.Extensions.Caching.Memory                        9.0.21
   > Microsoft.Extensions.DependencyInjection.Abstractions      9.0.21
   > Microsoft.Extensions.Logging.Abstractions                  9.0.21
   > Microsoft.Extensions.Options                               9.0.21
   > Microsoft.Extensions.Primitives                            9.0.21
   > Microsoft.IdentityModel.Abstractions                       8.16.0
   > Microsoft.IdentityModel.JsonWebTokens                      8.16.0
   > Microsoft.IdentityModel.Logging                            8.16.0
   > Microsoft.IdentityModel.Protocols                          8.16.0
   > Microsoft.IdentityModel.Protocols.OpenIdConnect            8.16.0
   > Microsoft.IdentityModel.Tokens                             8.16.0
   > Microsoft.SqlServer.Server                                 1.0.0
   > NekoLib.Data                                               2.0.0
   > System.Configuration.ConfigurationManager                  9.0.23
   > System.Data.OleDb                                          9.0.23
   > System.Diagnostics.EventLog                                9.0.23
   > System.Diagnostics.PerformanceCounter                      9.0.23
   > System.IdentityModel.Tokens.Jwt                            8.16.0
   > System.Security.Cryptography.Pkcs                          9.0.21
   > System.Security.Cryptography.ProtectedData                 9.0.23
   > System.Threading.RateLimiting                              9.0.21

```
