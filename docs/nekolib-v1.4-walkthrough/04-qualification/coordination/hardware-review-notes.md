# Hardware integration review notes

Prepared from the allowed versioned public PCB-A ASCII/1.1 and PCB-B v1 protocol documents for the later T05/T07 transport wave. No emulator or serial endpoint was opened.

## Protocol boundaries

- PCB-A accepts Latin-1 semicolon-terminated statements and emits ordered semicolon/CRLF responses. LIGHT succeeds with generic OK; SYS ID has a typed PCB-A/ASCII revision/topology payload. No sequence/checksum and no LED state readback. SYS STAT LIT counts panel pixels, not indicator LEDs.
- A timed Spring LIGHT is one unit at 2500 ms. Acceptance starts the device timer; issuing another LIGHT on that channel restarts the timer. Pace from ACK, do not merge quantity into one pulse.
- PCB-B total frame length is LEN+5, body length includes SEQ and CMD; CRC covers LEN+body, CCITT-FALSE/IBM-3740, big-endian, check vector 123456789 -> 29B1. ACK must echo sequence and include the accepted opcode. A NAK cmd=00 from framing failure is not a proven rejection of the business command.
- GET_INFO v1 identifies 5x5 PCB-B. GET_STATE exposes LED state/remaining_ms only. Timer expiry sends no message and is no pickup/door sensor. Locker opening is one accepted LED_SET at 7500 ms under the confirmed simulation convention.
- Serial defaults 115200/8-N-1/no handshake; actual port pairs must be qualified. Registry candidates are not proof. Count ActuationCommandCount separately from read-only probes and resynchronization bytes.

## Recovery review focus

Closing/reopening client serial does not reset the emulator's parser. Never append a simple semicolon to an unknown partial ASCII LIGHT as an innocent probe: that can finish the pending statement. Any fence must be designed against incomplete statements, ordered delayed generic OK, overflow/discard behavior and typed readiness replies. The board must remain quarantined if readiness/correlation cannot be established. A probe/fence never resolves an Unknown purchase or releases its hold.

PCB-B public docs describe a 260-zero-byte serial parser resynchronization followed by draining. Preserve the original attempt as Unknown while fencing and account for potential old-frame completion; do not infer no physical effect from a subsequent read-only response. Test wrong CRC/length/sequence/opcode, split/coalesced/noisy/stale frames and sequence wrap. Never treat sequence bytes as durable attempt IDs.

Positive pre-send proof is required for NoEffect. After any possible write, a timeout, I/O exception, mismatched response or failed local settlement commit remains Unknown. A received ACK followed by local failure must recover from the durable marker without resending. Device retries are for read-only readiness, not actuation.

A complete real qualification must retain the verified emulator release/hash, actual COM mapping, settings, raw timestamped TX/RX and local purchase/attempt/hold/ledger/stock evidence. Codec, substitute peer, paired-port-only and real emulator results stay separate. Do not follow the protocol document's implementation-source links.

## Qualified setup route for the later runner

The release README supports `NekoPcbEmulator.App.exe --serial --com-a COM5 --com-b COM4 --power all --no-main`. It still shows the two board windows; no headless mode is documented. The Marketplace client endpoints are COM6 (A) and COM3 (B) on the candidate pairs. Confirm both boards with typed identity probes and bounded deadlines; startup has no explicit ready signal. Preserve the verified ZIP and extract only the compiled release when that wave is authorized. Do not run the README's source-based test/build commands or change drivers, Secure Boot or machine security policy.
