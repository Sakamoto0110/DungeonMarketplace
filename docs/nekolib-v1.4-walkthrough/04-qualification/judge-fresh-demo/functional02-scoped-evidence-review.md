# Functional 02: scoped independent review of saved evidence

Date: 25 November 2026. **Assessment: the saved business/offline/reopen successes are corroborated by the external SELECT snapshots and recorded serial traffic, with no unexplained discrepancy found.** This is a file/evidence review, not final functional acceptance or the judge's own application/provider replay. Stable final source/output freeze and independent replay remain later gates.

Reviewed only `functional02-business-attempt01`, `functional02-offline-attempt01`, `functional02-reopen-sync-attempt01` and the associated business/offline/reopen external observations beneath `qualification/desktop/functional-wave-20261125-01`. No moving product source, application, build, native UI or provider was accessed/executed. Only judge-owned evidence was written.

## Fixture, process and artifact scope

All three raw external snapshots identify Terminal `DMP-FRESH-b20791f32c034ba7` and database `DungeonMarketplace_FreshDemo_b20791f32c034ba7`. They are the separate functional fixture, not the owner's prepared installation. Business PID 35548, offline PID 39096 and reopen/sync PID 16828 match their scenario, application smoke and cleanup records. All declare `fresh-demo-functional-candidate-02/DungeonMarketplace.Desktop.exe`, .NET 9.0.22, X64, successful handshake/ping/status and cleanup before supervisor shutdown with zero pending workers/provider sessions.

These files bind observations to their declared process/path and are individually hashed in the judge packet. They do **not yet provide the final frozen source/output identity** needed to establish equivalence to a later delivery. The three modes explicitly state normal WPF actions with synthetic confirmation, not native input. Production-action labels identify Spring/Locker purchase methods, but this review neither inspected moving implementations nor proved native button, keyboard, touch or form journeys. The earlier exact04 first-SHOW observer covers different PIDs/build and is not reused as functional02 first-SHOW proof.

## Wallet, stock and same-store persistence

Independent aggregation of the saved external raw rows yields:

| External snapshot | User balance | Active holds | S1 / A1 stock | User history | User charge rows / total | Local events / SQL receipts |
|---|---:|---:|---:|---:|---:|---:|
| After business | 945 | 0 | 3 / 0 | 2 | 4 / -55 | 74 / 74 |
| Offline process stopped | 935 | 0 | 2 / 0 | 3 | 5 / -65 | 85 / 74 |
| After reopen/sync | 935 | 0 | 2 / 0 | 3 | 5 / -65 | 85 / 85 |

The same user has exactly one 1,000-credit welcome entry in every snapshot. Saved programmatic before/after states show business balance 1,000 → 970 after three Spring units → 945 after Locker. All three Spring unit charges are 10; Locker is 25; the offline Spring charge is 10. Each fulfilled unit has one matching negative movement and one charge effect.

This campaign **reopened existing synthetic accounts**: its records explicitly say RegisteredThisRun/CreatedThisRun=false. It supports persistence/no repeated welcome credit rather than a new signup performed during functional02. Duplicate username/email records carry their expected rejection codes; a common-user adjustment returns Forbidden without changing the recorded balance. These are specific saved service/action checks, not the entire identity/role matrix.

The earlier exact04 failed purchase remains once in all three external snapshots, still Failed with its single RejectedBeforeTransport attempt. Its attempt ID appears in none of the new recorded actuation TXs. The failure history was preserved rather than reset to produce a clean success.

## Raw serial and unit/ledger correlation

The complete `serial-lifecycle.json` records are used for transport analysis; the narrower campaign-traffic files have different coverage and are not concatenated as if independent duplicate traffic. Business lifecycle records three PCB-A actuation TXs and one PCB-B actuation TX; offline records one further PCB-A actuation; reopen records read-only probes and no actuation.

Every one of those five TX attempt IDs maps in the final raw local snapshot to exactly one accepted attempt, one fulfilled unit, one original-price charge and one -1 stock movement. PCB-A TX payloads request 2,500 ms. The independent UTC trace calculations from each preceding Spring RX to the next TX are **2,560.9159 ms** and **2,540.9755 ms**, consistent with the saved monotonic-derived intervals and the required ACK pacing. The eight recorded PCB-B frames pass independent LEN+5/CRC checks; the Locker TX encodes 7,500 ms and its response matches the accepted sequence/opcode.

The saved early Locker observation at about 279 ms shows Fulfilled, on-hand zero, held zero, busy true and wallet 945, before the full cycle interval. This supports the confirmed opening-to-fulfill emulator convention; it does not imply a real pickup/door sensor. Startup records typed PCB-A ASCII/1.1 / 16 addresses and PCB-B/1 / 25 addresses. Lifecycle records label their transport callbacks off the dispatcher; this is supplied instrumentation, not an independently sampled thread monitor.

The four-from-three rejection leaves actuation counters at A=3/B=0. The insufficient-credit case quotes 1,500 against available 970, returns the expected rejection and preserves those counters. There is no actuation TX in the recorded interval covering these denials. This supports **zero additional consumer actuation in the saved traces/counters**, not an independent external emulator/device counter. The declared real COM/release-emulator scope still needs final dependency/artifact binding in the stable handoff.

## SQL convergence and idempotency scope

The business external snapshot has 74 local events and 74 distinct SQL receipts. While offline, the SQL event-ID set remains exactly those same 74, while local events increase to 85. After reopening, all 85 local events have exactly one matching receipt: terminal/event ID, transaction ID, stream ID/version, event type and payload hash agree. The 11 previously missing receipt IDs are now present without duplicates.

All nine final local ledger rows match their remote rows on the compared financial/effect fields; remote effect keys are distinct. Comparable purchase, unit, hold, movement and selected stock fields agree after convergence. The intentional offline divergence is S1 on-hand/revision lag before sync; it disappears after sync. The local SELECT export intentionally omits some slot allocation/topology columns, so those fields are not claimed as fully cross-checked. The broader first-pass comparison's MissingColumn entries are coverage limits, not product faults; canonical reconciliation distinguishes them from value differences.

Reopen/sync retains wallet 935, one welcome grant, three user purchases and zero active holds. Its lifecycle records no actuation TX despite readiness probes; the saved repeated-sync status stays converged. This establishes unique effects and no resend for these observed restart/sync passes. It does not by itself qualify lost remote-commit acknowledgments, conflicting payloads, forced lease expiry or every duplicate-arrival fault case.

The offline dependency failure is an explicitly audited **client remote-boundary outage**, not a stopped shared SQL server. The external SQL reads continuing to return the unchanged 74 receipts are consistent with that scope. Independent external pre/offline/post snapshots exist for this outage sequence; the business starting wallet/stock comparison instead uses saved application before-state plus immutable ledger/movement facts, not an independently captured pre-business provider snapshot.

## Limits and continuation

The evidence supports the three recorded worker scenarios on this persistent functional fixture and shows improvement over exact04's readiness failure. No new functional inconsistency was found in the reviewed rows/traces. This does not accept the moving/latest artifact or the complete Marketplace.

Still pending: final frozen source/output/dependency identity and own replay; the new stocked-only/16-channel Spring UI refinement; native authentication/focus/touch/idle behavior; uncertainty/D10 and remaining fault/role/refund scenarios; complete F/B/X/sync qualification. The separately reported fresh headless regression was not part of these assigned inputs and is not counted in this verdict. Old-installation maintenance remains entirely excluded. Earlier failures, exact04's absent independent before/transport witness, and previous visual/native scope limits retain their original classifications.

## Judge-owned binding

`functional02-reconciliation.json` contains hashes of 69 reviewed files, raw receipt/ledger/projection derivations, independent frame/timing calculations, unit-to-charge/movement correlation and PID/path associations. `functional02-snapshot-derivation.json` retains the first broader comparison with explicit missing-column entries. No product, prepared-owner data, functional fixture or historical evidence was changed.
