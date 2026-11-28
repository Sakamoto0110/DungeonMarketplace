# Separate error signal command: reviewable consumer plan

The owner has now requested amber for no response, red for an error, a new error command and5000ms. Whether5000ms also replaces the normal Spring2500ms remains an open question. Normal Spring remains2500ms and Locker7500ms until the coordinator receives that answer. The previous native green evidence remains scoped to those durations.

## Outcome and indication are separate

No response and uncertain connection are communication errors. They do not prove whether a previously sent withdrawal happened. Such a unit remains Unknown, retains its original hold/stock claim and never automatically resends. Amber can truthfully mean communication error / no confirmation. Red can denote a confirmed error; a red indication must not manufacture NoEffect evidence or authorize a refund.

The proposed consumer command concerns indication only. It carries its own immutable signal ID, the original attempt ID where applicable, board/channel, a known-error or no-reply classification and an explicitly defined status deadline. It is separate from PurchaseAsync and from dispatching/resolving a unit. Its durable single-use admission, result, telemetry and wire counters must be visible. It creates no unit, charge, credit, stock movement or new dispensing attempt. An uncertain indicator result cannot rearm a dirty dispensing link.

The receiver must explicitly guarantee that this status command has no motor/open/withdrawal effect and cannot reset an existing actuation deadline. A distinct5000ms error-status phase must be described as such; it cannot be presented as preserving an unchanged original expiry if the same displayed LED instead starts a fresh five-second timer. If working time changes to5000ms, the normal per-unit factories, busy/pacing checks and focused timing qualification must change together, while retained earlier attempts keep their original evidence.

## Current supported wire boundary

The verified release v1.2.1 exposes ASCII LIGHT and binary LED_SET, both of which replace/restart the complete addressed LED timer. It exposes no separate status-only/error operation. GET_STATE sends a read-only hardware query and is not a color command. It is insufficient to label a second LIGHT/LED_SET as status-only when the receiver contract still treats it as the same actuation opcode.

Consequently, a strict separate error command requires a supported receiver contract/release or an explicitly permitted separate indicator mapping. No unsupported wire opcode has been invented or sent, and no emulator source has been read. Receiver changes are outside the current consumer-only implementation boundary until the owner/coordinator explicitly resolves that scope and supplies the public contract and release. The consumer can expose an honest unsupported/pending indication rather than claim that an unknown device received it.

An emulator-only alternative could explicitly authorize a second supported LED write on a healthy link and count it as an additional status TX, with a remaining original deadline or a distinct new5000ms error phase as the owner chooses. It would still be a new supported LIGHT/LED_SET at the receiver, and would not establish safe physical PCB behavior. No such fallback has been implemented while the duration/receiver direction is pending. Dirty/no-reply links cannot blindly receive it.

## Required qualification after direction

- Working green: actual native on/off plus original configured duration/pacing; B's read-only state corroborates RGBA/remaining. No full-duration restart to aid capture.
- No reply: actual command consumption/lost or uncorrelated reply remains Unknown; amber label is explicit about uncertainty and holds. No second withdrawal, debit or movement.
- Confirmed error: red status result and its own wire count/deadline, with no additional unit/financial effect. Verify that the normal actuation clock is unchanged if that remains the selected requirement.
- Repeated signal ID, restart and sync: no repeated status dispatch or extended deadline; no actuation from reconciliation/sync. Failed or unsupported status delivery remains visible and does not become fabricated success.
- Connection uncertainty: explicit failure/unknown classification, quarantined link retained, no status-query or signal path bypasses the readiness/ordering fence.

The current new GET_STATE query is qualified separately against the actual release and nine explicit paired-COM peer cases. Existing successful green frames and every interrupted/failed attempt are preserved; this plan is not an implementation or acceptance claim for red/amber hardware indication.
