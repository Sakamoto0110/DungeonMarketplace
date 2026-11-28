# Error signal command: exact layer and eligibility (revision02)

Status: reviewable proposal, not implemented. The normal Spring5000ms question is still awaiting the owner's answer; no duration changed. This revision distinguishes a consumer command from a new receiver opcode.

## Proposed layer for the existing release

The feasible consumer-only proposal is a separate **domain status command**, using the release's existing documented LIGHT/LED_SET frames. It is not a newly supported wire opcode. It must be restricted to the verified owned emulator, explicitly called emulator status, and record the additional LED write. It cannot establish a status-only/motor-free contract for physical PCB hardware merely by changing the color.

A genuinely new wire status/error opcode is a different option. The current release cannot execute it, and no opcode has been invented or sent. That option needs an explicit receiver scope decision plus a supported public contract and verified release. Emulator implementation/source remains outside the current read/write boundary.

## Proposed state mapping and physical reachability

| Situation | Consumer indication | Physical command eligibility |
|---|---|---|
| Initial/not ready or waiting before dispatch | Neutral/amber waiting, with a concrete connection instruction | No LED write before typed readiness; neither query nor signal may establish readiness by itself. |
| Command sent, response pending | Amber awaiting confirmation | A working-green command may already have reached the device. Do not interleave another frame while its reply is unresolved. |
| No reply, late/uncorrelated response, or uncertain connection | Amber **communication error / physical result unknown**, not success | The link stays quarantined. No blind amber/red frame, no GET_STATE bypass and no withdrawal resend. A local pending signal is not a claim of physical delivery. |
| Confirmed error on a clean, already-ready link | Red | A separate emulator status write is eligible only if its durable single-use signal can commit, its original attempt/outcome binding is valid, its explicit status deadline is still live, and the owner has accepted the additional frame/timer semantics. |
| Local store degraded, expired signal, or unsupported receiver/scope | Explicit unavailable/expired status, with error retained | No status TX. SQL cannot bypass failed local admission. No delayed replay pretending the original five-second status was displayed. |

Thus uncertain communication is an error while its financial/physical outcome remains Unknown. Amber does not release a hold, prove failure or authorize a refund. A red display likewise cannot become D10 evidence of NoEffect.

## Timer semantics that must remain explicit

For the current documented wire, any accepted replacement LIGHT/LED_SET starts/replaces that LED's timer. There are two materially different behaviors:

1. A new fixed5000ms **error-status phase** replaces the displayed LED timer. This is an additional status TX and a new expiry. It must not be called an unchanged original expiry. The durable purchase worker and ledger do not acquire another unit or restart a financial withdrawal, but the underlying emulated LED receives a second command.
2. A status frame uses only a remaining budget from the original monotonic send deadline. This can conservatively reduce the extension risk, but communication/acceptance latency and the receiver's timer-replacement contract prevent a general exact unchanged-expiry guarantee. It is not a solution for an unresolved/quarantined stream.

If strict unchanged device expiry and no second dispensing opcode remain required, the consumer must report unsupported physical recoloring until a status-only receiver operation or a separately permitted indicator exists. UI-only error color would be explicitly scoped and would not be counted as actual PCB red.

The owner's5000ms answer determines the normal Spring working pulse. It does not silently settle whether an error phase replaces the old device expiry. Locker remains7500ms unless explicitly changed.

## Separation and evidence

A domain signal uses its own stable signal ID, attempt ID, board/address, classification and deadline. Its one-time admission/result belongs in the durable operation/audit path. It never calls PurchaseAsync, creates a UnitRow, consumes/releases a hold, changes stock or produces a charge/refund. A manual synthetic signal remains Superuser-only; a future automatic signal must be bound to the application's recorded attempt/outcome, not arbitrary customer parameters.

Counters must expose both purposes: original actuation TX and separate status TX, plus total physical LIGHT/LED_SET frames. Relabeling the second frame must not hide its existence. A lost signal response is an indicator-delivery uncertainty, not permission to replay a withdrawal or extend the signal deadline after restart/sync.

Acceptance needs native green/amber/red and expiry observations, actual response/state evidence where supported, precise original-versus-error deadlines and complete finance/stock/hold/TX deltas. Current green/native and read-only-state results remain valid with their original2500/7500 scope. No red/amber physical implementation is being claimed while this proposal is awaiting direction.
