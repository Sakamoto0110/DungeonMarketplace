# In-progress transport adapter review

Status: sole consumer_owner implementing. Codec and actual paired-port checkpoints passed separately. The real emulator publication/campaign and independent integration verdict are pending. These are concrete coordinator review notes, not a closed independent finding list.

## Established checkpoints

integrations-codec-attempt-01 passed golden CRC/frame/ASCII, split/coalesced/noisy input, invalid CRC/length, wrong sequence/opcode, wrap, framing NAK and an explicit partial-statement overflow model. This is consumer codec/substitute evidence, not emulator acceptance.

integrations-pairs-attempt-01 passed bidirectional 41-byte nonce exchanges through NekoLib.Devices on COM6/COM5 and COM3/COM4, 115200/8-N-1, no handshake. Both transports closed. No emulator, GUI or actuation occurred in this pair-only proof.

## Adapter review requests

ProbeAsync initially decoded one typed identity but did not reject decoder tails/noise: require ASCII HasPartial=false and binary zero InvalidCrc/InvalidLength/NoiseBytes/BufferedBytes, just as actuation uses a strict complete batch. An identity plus partial/unexpected trailing input cannot mark the link clean/ready.

Actuation must reject a mismatched frozen ProfileVersion before transport; Core emits PCB-A/ASCII-1.1 and PCB-B/1. Configuration cannot alias board ports/journal paths inadvertently. An existing journal must validate its required fields and board/config binding; an empty JSON object or another board's clean marker is not a clean-ordering proof for an old external anchor.

Core currently wraps the adapter call in a five-second WaitAsync without canceling the underlying invocation. The new adapter can wait for monotonic NextUse and accepts response timeouts up to ten seconds. Couple the attempt deadline/cancellation/configuration so a pre-write delay cannot emit a new physical write after its caller has already timed out/recorded Unknown. Qualify this seam with a delayed transport/clock substitute. Preserve conservative Unknown after any possible write and do not rewrite passing codecs without a reason.

The external fresh-session anchor is rig evidence, not an invented wire nonce. A fresh owned verified emulator process must actually represent the session serving the configured port pair. A dirty/inconclusive old session is never rearmed solely by receiving a typed identity, and readiness never decides D10. Original business attempts/holds remain the durable finance authority.

## Implementer checkpoint follow-up

integrations-serial-sub-attempt-01 completed two top-level cases PASS: eleven explicit real-COM/substitute-peer outcomes plus strict readiness/journal/config probes, and the deferred pre-write Core-deadline case. The latter observed the canceled deadline token, zero deferred writes and a retained10-credit hold/Unknown. Source now rejects mismatched profiles and strict probe tails, validates bound journals/config, and links the Core attempt cancellation deadline. This is implementer evidence, pending the final stable publication and independent replay.

The verified emulator's first attempt opened two owned board windows and passed both real identities, but stopped without actuation because the harness incorrectly expected anonymous Quote to fail. Quote remains public for confirmed pre-login selection; the negative belongs on Purchase. A later negative similarly moved credit denial from quote to purchase. Preserve those failed attempts and do not change business policy to satisfy them.

Final canonical real-rig assertions requested: initial stock3/request4 rejects with zero TX; Locker local Fulfilled/debit is observable after ACK while Busy remains true during its7500ms cycle. Awaiting the completed purchase Task alone cannot demonstrate that intermediate separation. Include these in the planned canonical run rather than replaying old attempts merely to add labels.
