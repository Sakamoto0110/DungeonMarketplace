# PCB indication: actual green proof and red constraint (revision02)

Terminology correction to preserved revision01: GET_STATE is a hardware query. The absence guarantee concerns actuation and timer changes, not all hardware commands.

The owner reported an apparently unlit controller and requested green while working, red on error, with the original expiry unchanged. The consumer previously sent opaque amber `0xFFB84DFF`; the public protocols define `0xRRGGBBAA`, so its alpha was already255. No opacity or initial-darkness root cause has been established. The consumer now sends opaque green `0x00FF00FF`, retaining2500ms for Spring and7500ms for Locker.

## Completed actual observation

Exact candidate: `work/desktop-publish/fresh-demo-pcb-green-candidate-01`. Evidence: `functional06-pcb-green-native-attempt02/`. Interrupted attempt01 remains failed, with no capture gate released and probe-only traffic.

The retained marked adverse fixture was used, never the owner's prepared installation. Persisted Superuser authorization and a reason admitted one emptyS3 test (PCB-A address2) and one emptyA2 test (PCB-B address1). Each received exactly one actual actuation command; both empty slots remain disabled for inspection. No credit, purchase or stocked-content operation was submitted.

Actual native original JPEG bytes show A off→bright green→off, and B off→green→off. They were exported through the documented Computer Use Screenshot.url without retouching. A's configured duration is2500ms; its protocol has no LED readback, so these frames bound the visible transition rather than measuring its exact expiry instant. B's documented GET_STATE additionally returned on=true, RGBA16711935 (`00FF00FF`), remaining7438ms, then on=false/RGBA0/remaining0. The B green frame contains an unrelated Snipping Tool notification overlapping the lower-right; LED1 remains visible. The original frame is preserved.

The GET_STATE implementation requires an already ready, clean, anchored link, holds its gate, checks sequence/opcode/CRC/length/noise and uses separate StateProbe traffic/probe counters. It cannot admit a dirty or quarantined link and does send a read-only hardware query, but sends no actuation command and does not reset a timer. The native image hashes are in the attempt's native-image-manifest.json.

PID37712, matching Host2988 and owned release emulator41068 closed normally. The launcher recorded no remaining family and stopped only its emulator after family closure. No PCB hardware claim is made: these were actual COM pairs and the verified release emulator.

## Concrete red limitation

Frozen public references are the verified v1.2.1 protocol-a.md and protocol-b.md under the original handoff dependencies. Neither protocol has a color-only command that preserves the existing expiry:

- A uses LIGHT[index] with state and duration. A valid timed command replaces/restarts that LED's countdown; zero cancels it. A rejected command changes neither color nor timer. SYS STAT's LIT describes the pixel panel, not these LEDs.
- B's LED_SET similarly replaces the complete LED state and countdown. GET_STATE is read-only; it cannot recolor a LED.

Thus a red follow-up on the same address is another physical LIGHT/LED_SET command. On an uncertain or dirty link it risks repeating a withdrawal and cannot be sent as an automatic recovery action. On a known rejection it may turn a previously unactuated channel into an actuation. A later command with the original full2500/7500 duration also extends the requested expiry and is excluded.

A possible emulator-only design would explicitly distinguish a status-color write from a financial actuation, send at most the remaining budget computed from the original monotonic send deadline, and retain both TX records without adding a unit/debit/stock movement. Even then, the receiving board restarts its timer and communication latency prevents a general guarantee of exactly unchanged expiry; the same physical opcode has no separate status-only contract. This must not be represented as safe physical PCB behavior or silent compliance with no-resend.

A separate permitted status indicator or an explicit protocol that preserves expiry would avoid sharing the dispensing command. Such mapping/protocol support is not currently provided. UI-only red is another possible presentation, but it does not satisfy an actual PCB-red request and has not been silently substituted. The coordinator has the concrete options for the owner's necessary direction. Red physical error indication and final freeze remain open until that direction is resolved.

