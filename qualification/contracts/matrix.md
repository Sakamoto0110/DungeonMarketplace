# T00 qualification inventory

Contract: `dmp-contracts/1.0.0`. This inventory is a plan/fixture review, not an application pass. Every F/B/X case below is **Unimplemented** until an implementation run with evidence supersedes its row. T00 has no consumer build, provider transaction, HTTP import, window, Host or serial run.

Allowed implementation classifications: Implemented and validated with real dependencies; Implemented and validated with substitutes; Built only; Blocked by environment; Failed with evidence; Unimplemented. Split mixed dependency results. An individual failed attempt stays in the run ledger even after a successful rerun.

## Module cases

| ID | Proof and retained evidence | Initial state |
|---|---|---|
| F01 Core | Same operation/unit correlation across business/navigation/sinks; optional null observer identical effects | Unimplemented |
| F02 Logging | Bounded rolling/recent logs/flush; seeded synthetic secret scan incl. exceptions | Unimplemented |
| F03 Telemetry | Reservation/dispatch/settle/sync timing; one terminal, retry distinguished from delivery | Unimplemented |
| F04 Inspection | Safe bounded/partial read-only snapshot; slow/unavailable provider/disposal | Unimplemented |
| F05 Diagnostics | Single fatal incident; bundle/partial/failed contributor evidence, safe contents | Unimplemented |
| F06 Diagnostics.Windows | WPF hook ownership; recoverable same PID/fatal new PID; scoped disposal; dump only on confirmed synthetic dump | Unimplemented |
| F07 Http | Actual potion typed member + level-one spell + goblin import; dedup/localization/zero stock/cache/offline; 404/429/timeout/malformed fixtures | Unimplemented |
| F08 Navigation | Three reuse/load policies, selection/auth/back/guards, idle/reset, no cross-user data | Unimplemented |
| F09 Navigation.Wpf | Native focus/touch/nested input block/IsEnabled/mask/popover/shutdown; actual coordinates per PID | Unimplemented |
| F10 Data | Real ACE reserve/settle/rollback/race/parameter ordering + SQL receipt transaction/lost ACK | Unimplemented |
| F11 Mvvm | Actual property/command state, direct invalid-role/quantity bypass rejection, late results | Unimplemented |
| F12 Devices | Codec/fake/loopback/emulator separately; exact TX/unit, timing, wrong/partial/late/reconnect and holds | Unimplemented |
| F13 Pipes | Real distinct Host PID structured ping/status and bounded unavailable path; read-only | Unimplemented |
| F14 Watchdog | Fatal/forced/sustained-hang replacement once; short stall/modal negatives; clean session/position/cleanup | Unimplemented |
| F15 Host | Exact package/TFM/RID/payload/runtime/handshake/status/restart/clean stop | Unimplemented |

## Acceptance cases

| ID | Required scope | Initial state |
|---|---|---|
| B01 | Restore graph/one entry/window/Host/dependencies/roles/canary coverage | Unimplemented |
| B02 | Two Ana accounts/distinct usernames/emails/same password; duplicate constraints; 1,000 once/restart/login/roles/own history | Unimplemented |
| B03 | Idle/Home/Spring/Locker, nested auth and preserved quote/quantity, revalidation/focus/video fallback/input timeout | Unimplemented; final video playback also blocked by external media |
| B04 | Import/approve/allocate/replenish/overfill/audit/disable/test, durable exemplar and historical prices | Unimplemented |
| B05 | Spring buy 3/reject 4; insufficient credit/empty/unknown/failure/partial/concurrent; Locker uncollected/unknown; D10 role/evidence/replay/conflict | Unimplemented |
| B06 | Ten sync cases + X06–X08/X13/X16, real Access/SQL ID/version/receipt convergence | Unimplemented |
| B07 | X01–X17, clean shell/recovery/no repeat TX/no duplicate charge | Unimplemented |

## Fault cases

| ID | Injection and required invariant | Initial state |
|---|---|---|
| X01 | Fatal dispatcher after durable marker; one report/replacement; Unknown/no resend | Unimplemented |
| X02 | Truly unhandled worker; prior rows intact; new PID/no extra TX | Unimplemented |
| X03 | Kill only owned consumer after Access commit; durable reopen/one replay/new PID | Unimplemented |
| X04 | Recoverable refresh; same PID/last usable catalog/zero money-stock-TX | Unimplemented |
| X05 | Sustained native hang after grace; Host status/reason/new PID; short stall/modal retain PID | Unimplemented |
| X06 | Client SQL unavailable at boot/mid-sync; local sale/outbox then one remote effect; server preserved | Unimplemented |
| X07 | Disposable Access unavailable; degraded/zero writes/TX/SQL bypass | Unimplemented |
| X08 | Pre-reserve commit failure rolls back/zero TX; post-send settle failure retains marker/holds | Unimplemented |
| X09 | Independently proven pre-send failure; zero TX/release/no debit | Unimplemented |
| X10 | Peer consumes/suppresses ACK; one TX/Unknown/holds | Unimplemented |
| X11 | Late generic A OK/mismatched B seq; no wrong settlement; fenced readiness | Unimplemented |
| X12 | Post-send crash or ACK/local commit gap; one TX/Unknown/no replay | Unimplemented |
| X13 | SQL receipt+effect commit/ACK loss; matching ID/hash one effect on restart | Unimplemented |
| X14 | Failing guard/navigation before activation; current page/focus recover/zero effects | Unimplemented |
| X15 | Late/failing load after nav/signout; no replacement-page/user exposure; mask clears | Unimplemented |
| X16 | Conflicting SQL digest/version; original retained/dependent wait/independent progress | Unimplemented |
| X17 | Three Spring: first settled, second marked unknown, third unsent; restart no TX; original holds/deltas; D10 once | Unimplemented |

Ten sync rows to execute independently: SY01 both available; SY02 SQL absent boot; SY03 drop mid-batch; SY04 commit/lost ACK; SY05 crash/lease; SY06 restart pending with zero hardware replay; SY07 matching duplicate and changed-payload duplicate; SY08 conflict/gap/order; SY09 Access write failure pre/post I/O; SY10 new events beyond watermark + overlapping ticks. All are Unimplemented.

## T00 trace review actually performed

Fixture `contracts/fixtures/three-traces.json` was reviewed against the frozen invariants by its author, without a consumer. Welcome: repeated operation keeps one +1000 effect; second independent account has its own +1000. Partial Spring: reserve 30; after first charge posted=990/held=20; release third leaves held=10/available=980/onHand=2/heldStock=1, slot blocked; recovery TX remains 2. Resolution fulfilled yields posted=980/onHand=1; NoEffect yields posted=990/onHand=2, both without another pulse. SQL lost ACK leaves one receipt/effect and pending locally, exact replay clears pending without another effect. These are **specification arithmetic/state checks**, not implemented tests or real/substitute dependency qualification.

Resolution additional required assertions: Common denied; each Operator/Admin/Superuser allowed with sufficient evidence; missing reason/evidence denied; Locker item-present alone denied for NoEffect; same resolution replay idempotent; conflicting second resolution rejected; original price preserved; zero new TX; operator still denied arbitrary adjustments/refunds/price changes. Independent reviewer must rerun the exact executable once implemented.

## Evidence packet

Each run records run/test/requirement IDs; contract/build revision; exact packages; OS/TFM/RID/CLR/bitness; UTC start/end; fixture/DB namespace and before counts; actor role (safe ID); command/purchase/unit/attempt/event/transaction IDs; injection cut; expected/actual ledger/holds/stock/receipt/hash/version/TX; dependency class; consumer/Host/peer PIDs; observed native window rectangle/DPI; cleanup; sanitized artifact paths; result/limits/rerun link. Credentials/passwords/raw email/connection strings never appear. Raw dumps only in explicitly synthetic credential-free runs.

No independent reader/judge review has occurred for T00. The coordinator is the next reviewer. No implementation acceptance row is closed by this packet.
