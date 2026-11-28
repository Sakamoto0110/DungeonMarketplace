# Basic candidate 05 process evidence: scoped review

25 November 2026. **Supported: one basic supervised replacement after each recorded dispatcher fatal, worker fatal and forced-exit scenario.** This is independent review of saved files and finalized external observations, not the judge's own runtime replay or final artifact acceptance. Moving product, ongoing hang/negative cases, providers and UI were not accessed. Only this judge packet was written.

| Scenario | Old → replacement PID | Same Host PID | restartCount | Host lastExitCode |
|---|---:|---:|---:|---:|
| DispatcherFatal | 13112 → 40112 | 16704 | 0 → 1 | -532462766 |
| WorkerFatal | 33848 → 39952 | 40808 | 0 → 1 | -532462766 |
| ForcedExit | 25612 → 41860 | 5984 | 0 → 1 | -2146232797 |

Old/new smoke records agree on candidate `fresh-demo-functional-candidate-05`, actual child PIDs and the distinct same-version x64 Host. Host attachedInitialProcessId retains the old PID while childPid becomes the replacement. Dispatcher launcher metadata omits its initial exit code; the table uses the Host's recorded lastExitCode. Worker/forced launcher exit codes agree with Host status. Raw restartReason remains **startup** in these observations; it is retained without imposing an unsupported ordinary-restart reason label. Actual PID/count changes establish the replacement.

All three replacements report Anonymous=true, FaultReplayed=false, two successful typed readiness probes and zero actuation commands. Their four serial rows are probe TX/RX only. Launcher ownership records exactly the old/new target pair, one Host and family closure, then stopping the owned emulator: dispatcher emulator 38472, worker 38648, forced-exit 2540. Each replacement cleanup records zero pending workers/provider sessions before Watchdog shutdown. These are completed-run launcher/consumer observations, not a fresh global process inventory; the owner remains active elsewhere.

## Native visibility and marker scope

Each finalized passive observer contains actual root/unowned/visible SHOW callbacks for the matching old and replacement PID/HWND, maximized on the target monitor at DPI 96 with DWM frame matching the work area. Maximum observed primary windows is one. This is separate from application `replacement.json/FirstShow`, which contains invisible SourceInitializedBeforeShow and visible/maximized ContentRendered, not WM_SHOWWINDOW.

Observer hashes: dispatcher `B31394D9154F678E6F9BA94FE5AC726288809F267759DB369A337919607AD410`; worker `74531FA684C088445167C010CFF571306C5E6BF13A1E1F6E29C6FD7FA45A1558`; forced `5E9A4191214E78AA71754D43BB0CB919ABD78AC8497F9447B9AED4209A5AE636`. Their resolution-failure/sample counts are 3023/2699, 736/504 and 733/525. Preserve positive callback evidence and sampled maximum; unclassified resolution failures, asynchronous event delivery and missing native destruction callbacks prevent an absolute complete-coverage/no-transient claim.

Prepared/consumed markers agree with each old runtime's operation ID, PID and kind. Prepared precedes consumed, which precedes the saved pre-trigger runtime capture; replacement count stays one and the fault is not replayed. **Persisted Superuser admission/authorization and atomic audit consumption are not proven by marker files alone.** Their sanitized durable audit export and final frozen trigger implementation remain pending. Scenario labels plus exit data support the basic process result; they do not alone qualify every fatal boundary implementation detail.

## Redaction and output scope

Saved scans report three random synthetic seeds, zero leak paths and no dump paths, scanning 23/25/25 runtime text files. Redaction markers are reported in the dispatcher/worker crash texts. Forced-exit scan lists the existing prior crash texts; it is not proof that forced termination produced a new crash bundle.

Launcher metadata says RawClrStreamsPersisted=false and lists four completed, content-suppressed streams per case. Old stderr had 2905/657/4470 characters; only counts are retained in the reviewed launcher records. No raw stream file is supplied in these assigned case folders. The judge did not decrypt the protected seed blobs or repeat the secret scan, inspect out-of-scope runtime text roots or prove system-wide dump absence. The no-leak/no-dump result is bounded to the worker's stated scan roots and captured-stream handling.

## Remaining gate

These are **basic process proofs**, with no admitted physical purchase/dispatch gap demonstrated. They do not close physical-pending X01/X12, transaction/ledger recovery, all of X02/X03, hang responsiveness or modal/brief-stall negatives. Final source/output binding, durable fault-admission facts and independent runtime replay remain later gates. Old-installation maintenance is entirely excluded. No new blocker to continuing the owner's authorized work was found in this bounded evidence review.

`evidence-review.json` binds the reviewed input hashes, PID/Host/status associations, native callback identity, marker ordering, probe-only return, closure and bounded redaction claims.
