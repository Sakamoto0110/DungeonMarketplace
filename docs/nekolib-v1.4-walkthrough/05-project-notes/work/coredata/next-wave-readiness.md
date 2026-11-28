# Prepared integration notes — no implementation released

Prepared after the CORE-SYNC-001 correction packet closed. Product, DDL, compiled output and qualification/core-data-correction remain frozen for independent replay. These are scratch planning notes only. No HTTP request, port, emulator, provider session or window was opened while preparing them.

## Read inputs

- qualification/coordination/next-integration-wave.md
- qualification/coordination/hardware-review-notes.md
- qualification/coordination/desktop-http-review-notes.md
- qualification/coordination/next-desktop-wave.md
- qualification/coordination/operations-review-notes.md
- dependencies/NekoLib/1.4.0/docs/docs/modules/Http/REFERENCE.md
- dependencies/NekoLib/1.4.0/docs/docs/modules/Devices/REFERENCE.md
- dependencies/NuGet/metadata/NekoLib.Http/lib/net9.0/NekoLib.Http.xml
- dependencies/NuGet/metadata/NekoLib.Devices/lib/net9.0/NekoLib.Devices.xml
- Current consumer ProductSnapshot, ProductRow, ICatalogSource and IBoardAdapter surfaces.

## Activation and first deliverable

Wait for the coordinator's independent T06 disposition and explicit integration activation. Keep the same sole Core/Data schema owner; no parallel schema or Desktop database side channel. First produce a versioned imported-resource/provenance DTO and physical-schema amendment before implementing HTTP/data adapters. Preserve both candidate-02 and the correction's exact outputs/evidence. Design any accepted-v1 upgrade explicitly; never silently reset an existing business database or reuse an incompatible fingerprint.

Current ProductSnapshot/ProductRow lack imported monster HP/attributes, source content URL/hash, resource attributes, locale snapshots, image/cache provenance and attribution status. ICatalogSource returns that limited snapshot. Extend those together under one owner instead of presenting an exemplar's manually entered HP as imported source evidence. Keep provider/ruleset/collection/index identity invariant across locale changes; local approval/retail price, physical stock and individual exemplar overrides stay separate. Imported attributes may have a bounded source snapshot, but no financial state is replaced by JSON. Spell import remains independent of its unconfigured physical representation; allocation/sale still rejects it.

## HTTP slice and evidence order

1. Build one owned, bounded HttpClient and immutable typed endpoint catalog, registering/sending the exact same endpoint objects. Use trailing-slash base, escaped individual URI segments and validated same-origin returned member links. Preserve the 2014 prefix exactly once.
2. Complete one real category-to-potion magic-item path through source, SQL master and atomic Access activation, then goblin attributes and a level-one spell. Requested locale and actual Content-Language/fallback are separate fields. Import and approval add zero stock.
3. Download/cache validated image bytes through an owned bounded client, checking type, size, dimensions, content hash and atomic cache reference. Unavailable artwork uses a local placeholder. Source response bytes/hashes are provenance, not authorization to overwrite retail/stock/wallet.
4. Use injected handlers for malformed/oversized/404/429/timeout and Retry-After/backoff cases; retain the last complete verified catalog/cache. Separate these from live provider observations. Do not exhaust the public API.
5. Qualify console/headless adapter and real-store behavior first. Actual C01-C03/F07 acceptance still requires the later running WPF import/restart/offline path.

Public NekoLib.Http owns no client, retry or timeout and non-success status does not automatically throw. Its default JSON response bound is 1 MiB. Safe evidence records IDs/status/language/size/hash rather than raw identity/credential material.

## Controller slice and evidence order

1. Reuse the already verified v1.2.1 compiled emulator ZIP/protocol inputs; do not redownload or inspect implementation/source/PDB/internal tests. Confirm wire address indexing from the public protocol before mapping the consumer's integer slot addresses.
2. Implement and test bounded consumer framing/correlation with golden/split/coalesced/noisy/CRC/length/sequence/opcode/wrap vectors before touching ports. PCB-B length is LEN+5; CRC covers LEN+body, big-endian CCITT-FALSE/IBM-3740, check 123456789=29B1. ACK must match sequence and accepted opcode. Sequence is not durable attempt identity.
3. Preserve one outstanding command per PCB and consumer-owned concrete transport disposal. NekoLib HardwareEngine serializes a transaction but its fixed ReadAll quiet period is 50 ms. If incremental framing/deadline/correlation requires finer control, drive the documented ICommTransport seam directly; never infer transport-byte ownership from mutable caller objects.
4. A generic ASCII OK can be stale. Reopening does not reset the emulator parser, and adding a semicolon can complete an old partial LIGHT. Design a safe readiness/fence from public behavior or remain quarantined; a readiness probe cannot settle an Unknown attempt. PCB-B zero-byte resynchronization/drain also does not prove no prior effect.
5. Treat any possible write, timeout, late/mismatched reply or ACK-local-commit failure conservatively. NoEffect requires positive pre-send/protocol-defined proof; generic errors or framing NAK cmd=00 are insufficient. No actuation retry, including after reconnect/restart. Read-only probes/fencing bytes have separate counters.
6. Only after release, qualify actual COM5↔COM6 (A) and COM4↔COM3 (B), 115200/8-N-1/no handshake, without driver/security changes or silent TCP substitution. Missing/busy pairs stay blocked. The emulator CLI --serial --com-a COM5 --com-b COM4 --power all --no-main still shows two board windows; no headless emulator is documented.
7. Actual ACK-based monotonic Spring pacing is 2500 ms per distinct pulse; Locker uses one accepted 7500 ms opening/cycle and may fulfill while uncollected. Sensors/pickup/door completion are not supplied. Reuse and Unknown/holds stay under the qualified durable service policy.
8. Preserve emulator release hash/PID, exact wire TX/RX timestamps, port mapping, command/probe counts and purchase/unit/attempt/hold/ledger/stock/outbox/receipt deltas. Distinguish codec, substitute peer, real pair and real emulator results. Some adverse peer cases require labeled substitutes rather than claims about emulator capabilities.

## Later Desktop/operations reminders

The integration wave is not full product UI delivery. Desktop remains the minimal shell until its own activation. Acquire the global TerminalId lease before the first primary native window; losing copied-path instances exit without another shell/MessageBox. Every Marketplace first appearance/replacement is at physical (2700,-200), one primary window; emulator dependency windows are distinct.

Use all fourteen exact modules and automatic same-version Host in actual composition. Global 120000 ms InputOnly observation covers the entire shell, including header/footer/modal surfaces; programmatic refresh cannot renew inactivity. Clear Core and Navigation identity, history, drafts/overlays and generation tokens on idle/signout; synchronous guards remain nonblocking. Keep the observer/scheduler/provider work off the dispatcher and reject stale late completions.

Native fatal/hang/Watchdog qualification is later. One scoped WPF crash hook and safe logger ingress are required; raw callback exceptions and redirected CLR stderr must be sanitized before persistence. Bound contributors/tails, avoid credential-bearing dumps and consume an audited Superuser-only synthetic trigger before faulting so replacements cannot loop it. App cleanup precedes Host shutdown. No new acceptance claim follows from these notes.

## Current limit

Read isolation remains NOT ESTABLISHED; complete independent read-audit coverage remains UNKNOWN. Source access is only the new consumer, plus permitted public documentation/package XML/release binaries elsewhere. The upstream 168 suite, push/publication, unrelated project writes and security/driver changes remain excluded.
