# Operations and fault qualification public-contract notes

Prepared from permitted NekoLib 1.4.0 Diagnostics/Windows documentation and XML. Later-wave review pointers only; no incident or fault campaign has run.

- Configure the complete CrashHandlerOptions before constructing one handler; options are captured once. Retain one scoped WindowsCrash.HookWpf(dispatcher, markHandled:false) lease on the dispatcher owner thread. Dispose the hook and handler at shutdown; Dispose is terminal.
- CrashHandler observes unobserved task faults and marks them observed after recording. Therefore an ignored Task.Run exception is not a proof of a truly fatal worker exception. X02 needs a genuinely unhandled worker boundary and independent process-exit/replacement evidence.
- Redact covers persisted dynamic crash text, exceptions, notes, evidence and tails and fails closed on timeout/failure. Raw exceptions still reach CrashDetected and ExternalNotifier callbacks. Those callbacks are synchronous, unbudgeted and must neither block nor persist raw data.
- The crash sequence logs fatal before bundle collection. Ensure the supplied logger sanitizes its own ingress as well; do not assume bundle Redact alone protects every rolling log/event subscriber. Business/Navigation/telemetry/snapshots should emit allowlisted IDs/counts/codes rather than raw requests, credential values, email or connection strings.
- EvidenceCollectionTimeout is per contributor, not a total incident deadline. Timed-out contributor threads are abandoned, not cancelled. Bound provider work, retained items, ExtraLines count and tail-file count in consumer, and retain partial/failed-artifact evidence. Subscribe to CrashBundleFailed as well as Written.
- Do not configure a native dump writer in credential-bearing runs. Dump bytes cannot be text-redacted; a reserved DumpPath alone does not prove a dump, only DumpWritten does. Optional dump qualification must be a separate explicitly synthetic credential-free run.
- Restricted in-shell faults need development-deployment and persisted Superuser authorization, an audited single-use fixture invocation and no business writes through Pipes/Inspection. A restart must not replay a fault argument forever. Persist invocation consumption before the trigger, correlate old/replacement/Host PIDs and require old native window exit before replacement.
- X05 sustained dispatcher hang must begin after the configured startup grace and exceed consecutive failure threshold. Short stall and normal modal are negatives with the same PID. A process heartbeat is not UI responsiveness.
- Real crash/forced-exit/ACK-gap/restart tests must reopen durable markers/holds and demonstrate zero repeated actuation and a clean anonymous session, at native first-show (2700,-200). App cleanup completes before WatchdogController.Shutdown; assert owned app/Host gone before building or starting the next run.

No upstream tests/implementation, PDB or decompilation was used. Complete F02-F06/F13-F15 and X01-X17 acceptance remains for actual consumer runs and the independent judge.

## Native fatal-output hygiene

The CLR/Windows fatal path may emit the raw exception to redirected stderr independently of CrashHandler.Redact. If qualification redirects child stdout/stderr, sanitize in memory before persisting, or retain only safe exit/type/incident metadata. Do not write a raw stream file and redact it afterwards. Seeded-secret checks must cover external runner outputs as well as rolling logs and bundles. Keep raw credentials out of command-line arguments; pass only nonsecret fixture IDs/config paths and protected runtime config.
