# Additive binding of earlier process evidence to final02

Scope: read-only consumer PE/IL metadata and already retained evidence. No product, tool, test or dependency source was changed; no application/provider/emulator was launched. Frozen143source/76output manifests and the original1731evidence manifest remain unchanged. This new subfolder has its own additive manifest. The independent judge retains verdict authority.

The retained Desktop publications05,06,08,09 have DebugType=none and no PDB. No portable-PDB document checksum or archived historical Desktop source for those exact functional publications was found. Whole Desktop binaries differ from final02. This note supplies bounded method/configuration binding, not a whole-assembly equivalence claim.

`ConsumerMethodMetadata.cs` reads only the consumer Desktop DLL through PEReader/System.Reflection.Metadata. It does not Assembly.Load/execute the product or open dependency implementation IL. Metadata tokens are replaced by consumer-referenced type/member names and decoded signatures; user-string literals are SHA256-hashed, not emitted. Body hashes include opcode/operand sequence, IL offsets, maxstack, initlocals, decoded locals and exception regions. Numeric branch displacements are retained. RVA/token numbering/MVID are not treated as behavior. This is an exact normalized-IL comparison, not a general semantic equivalence prover; generated-method numbering can cause false negatives. Type names do not independently encode assembly scope, so the relevant unchanged dependency hashes below are a separate required part of the binding.

## Exact positive matches

All seven DevelopmentFaults methods, including dispatcher/worker/hang lambdas and closure constructors, match05/06/08/09→final02. Key normalized hashes:

| Consumer method | SHA256 | Concrete behavior in unchanged current consumer source |
|---|---|---|
| DevelopmentFaults.Trigger | DC66860F8FD2F13FF800299A6DEF4606BF520C321EB6E29B210744B5C3231989 | Routes DispatcherFatal/WorkerFatal/ForcedExit/DispatcherHang/BriefStall. ForcedExit is Environment.FailFast; BriefStall sleeps3000ms. |
| DisplayClass0_0.<Trigger>b__0 | 25A7C99EDF90F68C88CB89F5D7E85F2FB95E1B3C7927C11242CAF78657C7DAD3 | Dispatcher callback throws unhandled InvalidOperationException. |
| DisplayClass0_0.<Trigger>b__2 | EFF29AA20CCD27C01256AAE4BCA3037988444B09D455D86A5A9E8D320AAF6E7C | Separate named background worker thread throws unhandled InvalidOperationException. |
| DevelopmentFaults.<>c.<Trigger>b__0_1 | 6922C22B28C8A88FD8BB39F3BE8CDAC9E383FCC07D86AB2F5C763317286E2FFD | Dispatcher callback sleeps Timeout.Infinite. |
| App Watchdog Configure lambda | C760DB190FE4E6EDF241BB24583A2C1560AF006C1242DF319BB794FAB12B2A58 | Handshake10000, Hotkeysfalse, UiHangDetectiontrue, timeout15000, startupGrace30000. |

The Configure lambda has different compiler-generated outer ordinal names in some publications, so it is identified by its referenced setters and exact normalized body. `configuration-and-trigger-binding.json` contains each actual method identity and configuration instructions. `same-name-comparison.json` contains the wider positive/negative comparison; do not infer async-state-machine equality from an identical small kickoff wrapper.

Twenty exact runtime/dependency files per older publication also match final02: Desktop runtimeconfig/deps, NekoLib.Core/Watchdog/Diagnostics/Diagnostics.Windows and the complete14-file deployed NekoLib.Watchdog.Host family. This is80/80matching file comparisons in `release-dependency-binding.json`, not inspection of dependency implementations. Final real startup smoke separately observed activeSidecar and the same enabled15000/30000uiResponsiveness settings (`final-observed-watchdog-settings.json`). The hang06 campaign independently captured those applied settings and rawui_hang timing. Identical lambda alone does not erase an earlier activation/observation failure; hangattempt01 remains limited/failed as before.

## Lane mapping and limits

| Retained runtime evidence | Published consumer input | Reusable exact portion | Changed/unbound portion |
|---|---|---|---|
| functional05-dispatcher-fatal-attempt01 / worker-fatal / forced-exit | functional-candidate05 | Exact trigger and actual thrown callback, same release Diagnostics/Watchdog/Host and runtime config. Historical nativePID/restart/bundle/family closure remain actual observed outcomes. | Final OperationsRuntime constructor, callback collection, logging/telemetry and teardown changed. Whole final crash-reporting/cleanup execution is not proven by05method matches alone. |
| functional05-dispatcher-hang-attempt02; brief-stall and functional06-modal-negative | functional-candidate06 | Exact Trigger hang/stall body; exact15000/30000config and sameHost. Real rawui_hang/grace/threshold/old→newPID and ordinary20sShowDialog negative remain historical actual process evidence. | Modal-negative workflow/async generated bodies are not promoted to final byte-equivalent. Final App.OnStartup orchestration/state machine differs. |
| functional06-actual-ack-crash-attempt01 | functional-candidate08 | Same FailFast trigger semantics where invoked, same releaseHost/config. The historical rawACK/localcommit cut, recovery and original-price D10 remain actual evidence. | Complete cut harness, Core/Persistence and later5000/status additions are not whole-binary equivalent. Refer to current backend reuse/R9/actual5000packet for those separate changed inputs. |
| functional06-pending-ui-fatal-attempt01 / pending-external-kill-attempt01 | functional-candidate09 | Same dispatcher fatal callback, releaseHost/config. External exactPID Stop-Process was an external runner action, not DevelopmentFaults.ForcedExit. | Entire PendingCrashAsync orchestration, async source-generated identity and later signal/telemetry changes are not claimed byte-identical. Prepared invocation alone never proves physical dispatch. |

OperationsRuntime's final constructor/Dispose/recording workers, App's full OnStartup/Stop async bodies and DesktopCampaign/FunctionalCampaign full workflows changed or are not bound at methodbody level. Several small wrappers/accessors match but are deliberately not used to claim their asynchronous MoveNext bodies match. Consumer C# currently shows one fully configured CrashHandler and owner-dispatcher HookWpf; this is final source inspection, not a normalized equality claim for the older whole constructor. If the judge requires an actual final fatal/hang replay to close that integration boundary, this addendum does not replace it.

`retained-consumer-inputs.json` records all five actual current retained DLL hashes/last-write times, and the per-publication methods JSON records exact input hash. Historical case smoke identifies the executed publication path; this metadata work does not retrospectively manufacture a pre-run DLL hash where a historical lane did not record one. Earlier packet hashes/reviews remain their own evidence. No historic source was reconstructed or falsely labeled an archived exact source.
