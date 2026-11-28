# Frozen functional attempt review: exact visual final 04

Date: 25 November 2026. Disposition: **population evidence is successful within its worker programmatic-WPF scope; real purchase fulfillment FAILED; safe pre-send financial/stock disposition is supported by the supplied durable post-state.** This is independent review of frozen files and consumer source, not the judge's own runtime or provider replay. The visual-only PASS for final 04 retains its original scope and does not promote this functional build.

Only the separate fixture was used: Terminal `DMP-FRESH-b20791f32c034ba7`, SQL database `DungeonMarketplace_FreshDemo_b20791f32c034ba7`, functional run `functional-20261125-01`. The owner's prepared installation is outside this review. Old-installation maintenance remains entirely excluded.

## Population: what the evidence establishes

`exact04-populate-attempt01/scenario-results.json` reports PASS at PID 33740. The frozen campaign invokes the running StaffPage public action methods also used by its commands, through real consumer identity/catalog services. `catalog-observation.json` explicitly labels this programmatic WPF path and records zero stock after import, then synthetic approval/prices/allocation/replenishment.

The observed potion-category member is Oil of Etherealness, not a fabricated healing-potion sample. The saved catalog includes two potion locale variants, Alarme from the level-one discovery and two goblin locale variants with imported attributes, including base HP 7. The reported dependency scope is live HTTP, SQL catalog master and Access cache. Final synthetic stock is Spring 6 and Locker 1 with a distinct local Grik exemplar. The unmapped spell allocation is required to reject by the campaign before stock is assigned elsewhere.

This is useful running-WPF provider evidence, not independent judge HTTP/SQL replay or a native button/touch journey. The campaign's `home.png`, `spring.png` and `locker.png` use `RenderTargetBitmap` according to the frozen helper. They are runtime WPF renders, **not native screen captures or first-SHOW evidence**. Full F07 offline/reopen/provenance/image acceptance and complete UI interaction remain broader requirements.

## Purchase failure and precise effects

`exact04-purchase-attempt01/scenario-results.json` records PID 32260, `Passed=false`, assertion **Three Spring units fulfilled**, with no completed case entry. Frozen control flow shows the three-unit PurchaseAsync call returned a successful service result containing a nonfulfilled purchase before that assertion failed. Later Spring command-count, Locker fulfillment, refund/authorization and offline assertions were not reached and must not be counted as passed.

The subsequently frozen external SELECT-only snapshot and durable summary identify purchase `6e3532a6-0a88-488f-b54e-8745eb771287` and agree with independent aggregation of their raw rows:

| Durable fact at the saved post-failure read | Observation |
|---|---|
| Purchase | Failed; requested 3 at original price 10 each |
| Unit states | First FailedNoEffect; second and third ReleasedUnattempted |
| Attempts | One PCB-A/address 0 attempt, 2,500 ms, NoEffectProven, reason RejectedBeforeTransport |
| Holds | Three original 10-credit holds, all released; zero active holds |
| Customer ledger | One 1,000-credit welcome entry; posted 1,000; zero negative/debit rows |
| Stock/movements | Spring on-hand 6; zero dispense movements for these units; original replenish movements remain |
| Persisted side effects | Two synthetic accounts' welcome grants, failed purchase/unit/attempt/hold/history records and 12 events for this purchase operation remain; 34 total outbox events |
| Remote business replication | Zero inbox receipts and no selected remote financial/purchase/unit/hold/slot projection rows at that read |

This was **not a no-op**. The welcome grants and durable failed-attempt/outbox history are intended recorded effects; there was no observed debit or stock deduction for this failed purchase. Zero remote receipts do not mean SQL was never written: population already used the separate SQL catalog master.

No independent pre-purchase snapshot exists. The initial grant and stock baseline are reconstructed from immutable welcome/replenishment facts and the saved post-state, rather than a separately observed before/after pair. No external emulator counter or timestamped serial TX/RX witness was supplied for this failure. Zero actuation is therefore supported by the adapter's persisted pre-send reason and frozen source path, **not independently measured on the external device**.

## Cause supported by frozen source

Frozen `DemoRuntime.OpenAsync` creates SerialControllerAdapter and connects it to Marketplace without invoking readiness probes. Its hardware text is based on the adapter being nonnull, which does not establish readiness. A new link's Ready field starts false. `ActuateOnceAsync` rejects `!Ready`/closed transport with NoEffectProven/RejectedBeforeTransport before dirtying the actuation journal, incrementing commands or writing bytes. Only a successful typed ProbeAsync establishes Ready.

The durable attempt matches this path. Core records dispatch intent before handing off, accepts the attempt-specific no-send proof, releases the first hold and unattempted remaining units, and retains the failure history. This identifies a real composition/readiness defect that blocks the normal purchase demonstration, while preserving the observed monetary/stock invariants. A correction must preserve external-anchor/journal safety rather than forcing a readiness flag or adding actuation retries.

## New external first-SHOW evidence

The finalized passive observer file `observer-tool/first-business/native-observation.json` independently matches supplied SHA-256 `04ADFF7391E446A5D327039A69D925C374C37A12C1B6474C76AD4BB639CF5EBE`. It was registered before either launch with no prior exact-path process recorded. Two positive first-observed primary SHOW callbacks identify population PID 33740/HWND 1708640 and purchase PID 32260/HWND 1511266 from the exact final-04 executable.

Both callbacks report visible/root/unowned, maximized, DPI 96, target monitor, outer rectangle 2552,-356 to 3648,1532, and DWM visible frame exactly matching work area 2560,-348 to 3640,1524. The raw WINDOWPLACEMENT normal origin is 2700,-200; this is not an independently exercised restore action. Maximum observed visible primary windows is one.

Coverage is explicitly limited. The observer records 8,598 identity-resolution failures over 7,954 samples. Its source reads MainModule before filtering to exact executable paths and increments a single global counter on Win32Exception for all visited window/event PIDs. Repeated unrelated inaccessible-process failures can contribute; this is not a count of distinct missed Marketplace windows. The counter lacks enough attribution to prove every failure unrelated. Retain the positive callback observations and sampled maximum, without claiming complete exclusion, absolute first-instant visibility or supervisor replacement coverage. The observer source matches the judge-prepared passive source; the judge did not run it.

This new scoped evidence extends the earlier visual report's first-SHOW limitation for these two normal launches only; it does not rewrite that historical report or close all startup/recovery requirements.

## Closure and next gate

Both attempt cleanup files report cleanup before Watchdog shutdown, zero pending workers and zero open provider sessions. This review did not independently run the app, connect to ACE/SQL, inspect the emulator or take the runtime slot. A later corrected artifact needs its own frozen identity, exact durable/TX evidence and independent replay before functional acceptance. See `functional-replay-requirements.md`.

Judge-owned binding: `functional-exact04-attempt01-evidence-review.json` stores input hashes, independent durable aggregations and the finalized observer association. No product, fixture, historical evidence or prepared-owner data was modified by this review.
