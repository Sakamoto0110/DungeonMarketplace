# Current PCB indication and timing decisions

This addendum records the latest owner instructions for the fresh-install demo and overrides the older Spring2500ms requirement for subsequent builds. Earlier publications, traces and verdicts retain their original timing and dependency scope. Previous-installation maintenance remains excluded.

## Confirmed owner decisions

The owner observed no visible PCB light and requested green for working and red for error. After native green evidence and a concrete protocol explanation, the owner allowed orange for no response and authorized a separate error command. The owner then explicitly selected: "Spring normal e sinal de erro: 5 segundos; Locker continua em 7,5 segundos".

- Normal Spring working pulse:5000ms per unit, with subsequent units paced from the preceding ACK by at least5000ms.
- Normal Locker working pulse:7500ms. Accepted opening still fulfills while busy; uncollected contents do not establish failed opening.
- New error-status signal:5000ms, separate from a financial purchase/withdrawal. No new unit, charge, refund, stock movement or hold disposition follows merely from a color or status ACK.
- Working indication is green. No reply is amber. A confirmed I/O/protocol/application failure is an error indication even when the physical result remains Unknown. Unknown is a financial/physical certainty classification, not a color or permission to resend.
- An uncertain physical attempt retains its original holds and requires the confirmed D10 evidence/reason/role process. Color cannot substitute for that evidence.

## Supported receiver and disclosed timer behavior

The current verified release supports LIGHT/LED_SET, not a new dedicated error opcode. The implementation remains consumer-only: an explicitly named emulator domain-status command uses those supported frames, with a separate durable signal identity, authorization/idempotency and status traffic accounting. Emulator source, decompilation and other projects remain outside the authorized source boundary.

Any accepted replacement LIGHT/LED_SET changes the emulated LED timer. A new fixed5000ms status phase therefore replaces the old visual expiry; the coordinator disclosed this to the owner after the new-command/duration decision. It must not be described as preserving the original absolute device expiry or as a status-only contract for real PCB hardware. Total physical LED-write counts must include the additional frame alongside the separate withdrawal and status counts.

A signal is eligible only for the verified emulator, a clean/ready/anchored link, a live finite authorized signal and healthy durable admission. No reply, quarantine, unresolved communication, failed local admission or expired signals cannot be bypassed to force a color. The application can display the intended amber/red error state while the device keeps its already-received automatic off timer. It must distinguish intended status from an acknowledged physical color and must not replay old signals after restart/sync.

## Required new evidence and reuse limits

Qualify green5000ms Spring, unchanged7500ms Locker and new5000ms error status with actual native observations and B GET_STATE where supported. Native snapshots bracket visibility; do not claim an exact expiry instant from them. Record all physical writes, status replies/uncertainty, single-use admission, exact finance/stock/hold deltas and no automatic replay.

Run relevant timed fulfillment, serial/codec/state, role/idempotency and restart cases affected by changed inputs. Do not inflate old2500ms results into current5000ms qualification, or rerun unchanged unrelated lanes merely to increase counts. Preserve the historical36 and fresh32 packets with explicit applicability maps. Final artifact freeze, final same-build native five-screen/Idle evidence and independent judge runtime replay remain mandatory before the consolidated final report.
