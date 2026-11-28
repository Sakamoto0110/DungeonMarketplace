# Scoped green PCB evidence addendum

## Disposition

**PASS within the saved empty-slot inspection lane:** both boards of the release emulator visibly changed from off to green and back to off. The recorded commands retain the original 2500 ms Spring and 7500 ms Locker durations, with exactly one actuation TX per board. This is an independent review of worker evidence, not a judge runtime replay, a physical PCB qualification, or final demo acceptance. Red-on-error remains pending.

## Frozen inputs and method

Reviewed only `qualification/desktop/functional-wave-20261125-01/functional06-pcb-green-native-attempt02/` and `pcb-green-and-red-constraint.md`. The separate `evidence-review.json` binds all 44 packet files and the constraint by SHA-256, records six capture checks, and retains decoded traffic, timing and cleanup evidence. The constraint hash at review is `E389011685297DDAB48227E4E9691B1E42AA9B6EFF40D882069B6CAA43319FB6`.

I personally inspected all six original JPEGs, matched their sizes and SHA-256 against both the native-image manifest and individual capture metadata, and independently decoded the recorded commands and B frames. All ten B TX/RX frames have valid headers, declared lengths and CCITT-FALSE CRCs. No application, provider, live UI, build or moving product source was accessed by this review.

The saved smoke identifies `work/desktop-publish/fresh-demo-pcb-green-candidate-01/DungeonMarketplace.Desktop.exe`, consumer PID 37712, Host PID 2988, .NET 9.0.22 x64. This bounded packet supplies path/PID identity, not a full source/publication hash manifest; final artifact binding remains a later gate. Its WPF SourceInitialized/ContentRendered records are application observations, not independent native first-SHOW proof.

## Actual green and expiry evidence

| Board | Independent byte/capture finding | Timing limit |
|---|---|---|
| A, S3/address 2 | Exactly `LIGHT[2] 0x00FF00FF true 2500;`, one 30-byte TX and `OK;` response. Native LIGHT[2] is green in the during frame and off in the before/after frames. | During capture is 333.3903 ms after TX; off capture is 9397.3903 ms after TX. A has no LED readback. The packet does not measure the exact expiry instant. |
| B, A2/address 1 | One 14-byte LED_SET, sequence 2, address 1, RGBA `00FF00FF`, duration 7500. GET_STATE sequence 3 independently decodes address 1 on/green/7438 ms; sequence 4 decodes off/zero/0 ms. Native LED1 agrees. | During capture is 426.3471 ms after TX; off capture is 16643.3471 ms after TX. Readback brackets expiration and is consistent with the requested countdown, without measuring its exact instant. |

Capture metadata consistently identifies the release emulator process path under `work/integrations/emulator-v1.2.1/`, A HWND 42800052 on COM5 and B HWND 6166370 on COM4. Consumer traffic uses their paired COM6 and COM3 ports. These are actual serial exchanges with the release emulator, not physical board hardware.

The B during image contains the original Snipping Tool notification over the lower-right portion of the board. LED1 remains visible, so the green finding is supported. The image was retained without retouching; obscured lower addresses are not assessed from that frame.

The six exact image hashes are retained in `evidence-review.json`. The byte/size checks all passed, including the occluded B original (`423DF4A89708494F18F9C919B4FC9FB0F2F8CD610C1562EF7864E6BF04C20753`).

## Pulse counts, probes and side effects

The complete saved serial lifecycle has 16 rows, eight TX and eight RX, all reported off the Dispatcher. It contains two actuation TXs total, tied to attempts `70c10730-e722-4334-a9f0-9634c5621647` and `93361e9f-df91-4054-b333-5991a2c07edf`. There is no retry, recolor, extension or other actuation in that lifecycle.

Final counters reconcile with the raw lifecycle: A has one actuation/30 TX bytes and two readiness probes/14 TX bytes; B has one actuation/14 TX bytes and four read-only probes/28 TX bytes. B's four probes comprise two readiness requests and two GET_STATE requests. RX totals are A 117 and B 402 bytes; resynchronization TX is zero and neither link is quarantined. The narrower `campaign-traffic.json` is empty and is not used as evidence that no traffic occurred. Emulator CMD/FRAMES totals include probes and must not be counted as withdrawal commands. A's displayed LIT counts its pixel panel, not these LEDs.

The ready snapshots show product/exemplar null, OnHand 0, Held 0, not busy/unknown, for S3 and A2. The login record reports the Superuser role, and the scenario is explicitly an in-process normal-service action with synthetic confirmation. The constraint records persisted authorization/reason and disabled-after-inspection state, but this packet does not independently export those durable authorization or final slot rows. It is not native user input.

The saved wallet is posted 0, held 0, available 0 after each pulse. No purchase, credit or stocked-content action is recorded in this lane. This supports the scoped non-financial inspection account; it is not a complete independent before/after ledger/stock/outbox comparison. Existing amber transport and finance proofs keep their original scope. They are not retroactively relabeled as green customer-purchase proofs.

The old color `FFB84DFF` and current `00FF00FF` both have alpha FF under the recorded RGBA contract. These observations establish the new visible green result; they do not establish the cause of the owner's earlier dark observation or an opacity defect.

## Closure

Saved launcher ownership records initial PID 37712 exiting 0, observed Host 2988, owned emulator 41068, no remaining exact family, and emulator shutdown after application/Host family closure. Application cleanup records zero pending workers and open provider sessions before watchdog shutdown. Operations cleanup records drained worker, removed WPF/crash hooks, disposed inspection/logger and zero provider calls after disposal. Safe-stream metadata suppresses raw output. These are reviewed saved closure records, not a fresh live process/session inventory by the judge. SQL convergence records pending 0/conflicts 0; it does not substitute for a financial-state comparison.

## Pending red decision and later requirements

The assigned public-contract constraint states that LIGHT and LED_SET replace/restart a countdown; GET_STATE cannot recolor. A second red command therefore cannot be silently treated as a non-actuating status update. A full-duration red command extends the requested expiry. A remaining-budget command still restarts the device timer and does not guarantee the original absolute expiry under transport latency. Rejected and uncertain outcomes also require different handling: a rejected original can otherwise acquire a new actuation, while an uncertain original risks a repeat.

Red is **PENDING owner direction**, with no red implementation or acceptance inferred here. Later evidence must bind the selected behavior to the exact frozen artifact; preserve the no-retry/unknown-outcome and financial reconciliation rules; show both boards' actual indication; separate status/probe traffic from actuation; and demonstrate the accepted timing contract. An alternative UI indicator must be identified as such and requires explicit owner acceptance if it replaces the requested PCB red. No dependent runtime work was performed.

Full independent demo replay, durable admission/state verification where applicable, exact artifact freeze and complete functional acceptance remain outstanding. Older-installation maintenance is deferred and was not investigated.
