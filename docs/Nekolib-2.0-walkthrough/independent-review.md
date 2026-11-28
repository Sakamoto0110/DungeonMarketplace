# Independent review — NekoLib 2.0.0 migration

**Verdict: PASS for the bounded dependency migration and reviewed consumer checks, with the existing five failed cases and untested areas retained below.** No migration-specific defect was found in the reviewed evidence. This is not a green verdict for the entire test suite or a repeat of earlier Marketplace acceptance.

Review date: November 28, 2026. Branch: migration/nekolib-2.0. Consumer: C:\Users\Nekovih\dev\DungeonMarketplace. Reviewed application: work/desktop-publish/fresh-demo-delivery-20261128-19; Desktop.dll SHA256 AABDF00DF23AB764E7BD39F2EE6E98DE5B2F2F4645D1308E8FD6AB8D6768C9A3.

## Authority and method

The reviewer performed **read-only source, public documentation/metadata and saved-artifact review**. All restore/build, probe, provider, MCP/WPF and native-capture executions were performed by the coordinator, not independently rerun by the reviewer. Only this report was written by the reviewer.

Permitted upstream material was authored documentation and package XML/nuspec/public metadata. No upstream implementation source, decompilation, application launch, test campaign, SQL/Access connection or hardware action was performed by the reviewer. Private before/after exports were compared as files; they were not copied into the walkthrough.

## Dependency and compatibility gate

The required sequence is documented by [restore](evidence/restore-2.0.0.json), the [full direct/transitive CLI listing](evidence/dotnet-list-package-include-transitive.txt), [package gate](evidence/package-gate.json) and [Release build](evidence/build-2.0.0.json). The coordinator's restore and build exited0; the build log reports0 warnings/errors.

The reviewer independently enumerated13 live projects and23 direct NekoLib references. All use the exact range [$(NekoLibFamilyVersion)], centrally set to2.0.0. All45 restored NekoLib assets entries are packages resolving2.0.0; the CLI listing has23 direct and22 transitive rows. PositionOfferLegacyProbe is included. Its rebuilt helper is not the frozen historical1.4 qualification artifact.

NuGet.Config maps the sole feed to nuget.org. All15 [package provenance](evidence/package-provenance.json) entries were independently matched to official-source cache metadata, content hashes and actual archive SHA256 values. This comparison is not a new package-signature verification. [Published app/Sidecar dependency graphs](evidence/published-package-graph.json) contain only2.0.0 NekoLib packages.

All18 [recorded mapped NekoLib module rows](evidence/live-module-bindings.json), across app PID31924 and Host PID36728, were independently matched to their actual file hashes and public assembly versions2.0.0.0. This qualifies mapped modules; it does not claim every lazy package API was executed.

Consumer compatibility review found no required public API replacement. QueryExperiment already uses the structured QueryBuilder comparison API. The existing crash setup supplies a report root and explicitly requests no dump. InputOnly/300-second configuration remains; no fixed maximum session lifetime was introduced. The matching Sidecar was deployed. Authored current release notes explain the stale installation example embedded in package READMEs.

## Reviewed executions and scope

| Evidence | Reviewed result and limit |
| --- | --- |
| [HTTP/telemetry regression probe](evidence/adoption/regressions.json) | PASS, with actual new consumer DLL bindings. Effective deterministic transport requests preserve application/json, pt-BR and the language query; unit results map Fulfilled→Succeeded, FailedNoEffect→Failed, Unknown→Unknown. Synthetic transport/commit observations are not withdrawal or hardware execution. |
| [QueryBuilder](evidence/adoption/query.json) | PASS using real ACE/SQL reads: structured and parameterized identity/facts agree, reversed raw parameter enumeration is handled, repeated/absent reads agree;0 DML. It remains an isolated experiment, not a newly adopted normal query. |
| [Codec case](evidence/codec-results.json) | I-CODECS PASS:5 vectors,73 split boundaries and documented framing/sequence checks. Consumer codec/parser logic; no provider or hardware. |
| [WPF/runtime checks](evidence/runtime-checks.json) |14 recorded checks PASS. Three raw SDK transcripts contain29 calls:28 expected/successful calls and1 preserved wrong-page sync expectation failure. Actual API discovery returned237 members; real SDK Back, modal open/cancel, customer authorization, signout and normal close were exercised. |
| [Watchdog](evidence/watchdog-status.json) | Public Ping/Status succeeded for actual child31924, responsive with restartCount0. This is not a stop-receipt or fault-recovery campaign. |

The reviewer independently verified all8 recorded adoption consumer-module bindings against delivered files and read the actual SDK transcripts. The first sync command was refused on Supervision with CommandUnavailable; navigating to Sync and executing once then succeeded with pending0/conflicts0. The initial failure remains a harness precondition failure, not a successful sync or library defect.

The coordinator also reported a safe initial MCP attachment refusal caused by the new run root missing from the client allowlist. The inspected BridgeLeaseReader diff adds only that explicit qualification root; existing lease/hash/fixture verification remains. No arbitrary execution or general permission bypass was added.

The [original native supervision image](evidence/native/nekolib2-supervision.jpg) was reviewed as an artifact:1080×1872 at recorded origin(2560,-348), containing physical(2700,-200). Its visible labels/actions fit. This is one coordinator-captured frame, not an independent native interaction or complete visual campaign.

## Preservation, failures and remaining limits

The reviewer independently compared all27 full selected local/remote rowsets from the private saved exports: zero differences. Three protected identities are recorded unchanged. This is selected-set preservation, not a claim that every lifecycle/audit field remained byte-identical.

[Closure](evidence/runtime-closure.json) records normal exit0, app/Sidecar family closed, owned emulator stopped,0 workers/providers/scroll registrations, lease removed, no Access sidecar and shared SQL still running. These are reviewed saved observations; the reviewer did not start a new observer.

All five selected cases remain genuinely **FAIL on both1.4 and2.0**, with byte-identical failure logs and matching assertions: B02-WELCOME and B03-ACCOUNT-CREATE fail SQL convergence assertions; X17-PARTIAL, I-CATALOG-ROWS and I-HTTP-FIXTURES fail at Import Forbidden. The latter use an older Administrator fixture context while current import requires Superuser, so they do not reach the intended HTTP/import behavior. [Baseline comparison](evidence/baseline-comparison.json) records0 newly passing cases. None is relabeled as a2.0 regression, passing migration test or repaired test.

No2.0 withdrawal/D10 actuation, real hardware,300-second inactivity wait, broad fault campaign or exhaustive API behavior coverage was executed in this round. Existing baselines, releases and prior acceptance retain their own scope. Deferred old-installation migration maintenance was neither investigated nor qualified.

**Disposition and release:** the exact2.0 dependency gate, reviewed build and bounded package-bound consumer checks support this scoped migration verdict. Existing failures and untested behavior remain explicit. The reviewer has finished and releases the assignment; no runtime/provider ownership was held or requested.

