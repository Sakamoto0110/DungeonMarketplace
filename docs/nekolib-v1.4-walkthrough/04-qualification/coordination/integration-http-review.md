# In-progress HTTP and catalog review

This is a coordinator work log, not final integration acceptance. The sole consumer_owner remains active; no independent integration verdict exists yet. Desktop import acceptance remains open.

## Executed checkpoint

integrations-data-attempt-03 completed 6/6 PASS using real ACE/SQL. It covers explicit populated v1 upgrade/failure cuts and locale/provenance rows, v2 welcome/partial-D10 checks, injected HTTP/media errors and actual D&D HTTP/media import. Earlier attempts are retained: attempt02 failed the spell negative because its fixture had not yet approved/priced the product; setup was corrected before the next fresh run.

The real observed path followed equipment-categories/potion to magic-items/potion-of-healing-common, fetched level-one alarm and goblin in pt-BR/en, persisted SQL master plus Access cache, and added zero physical stock. Goblin HP7 and six abilities were imported source attributes. Actual PNG hash: c30d9df8ba2e78ea0196090caba73f91cf54bc6e10f41923823239bbe6334b31. Image verification and offline reopen passed in that headless path; no WPF flow is implied.

## Concrete review items sent to owner

Already adjusted in product, pending final-packet evidence: reject Verified media outside PNG/JPEG; reject ProductId mismatch for an existing external key; repair local media availability at an unchanged master revision; preserve upgrade credentials/roles/protected email/unit/attempt/Unknown/ledger/hold/outbox/key bytes and exclusive maintenance authority.

Remaining after attempt03: a Retry-After value must not be clamped down and retried before its valid deadline. When the server's wait exceeds the owned budget, return/defer rather than send early. Add a fixture with a long valid delay and assert no early retry; do not wait against the public provider.

Media uses ResponseHeadersRead, so HttpClient.Timeout does not bound subsequent response-body reads. Apply one linked owned deadline through headers and stream consumption. Add a fixture returning headers immediately and a body that stalls, proving bounded return, no half-activated image/catalog and retained usable cache. No live rate exhaustion is authorized.

The generic runner Dependencies.Catalog label in attempt03 says substitute even for I-HTTP-LIVE. Preserve that historical result and use correct per-case classifications in the final packet. Raw source content is not emitted to operational logs; observation records have endpoint/status/language/UTF8 size/hash/outcome.

## Transport direction reviewed

wire-boundary.md establishes persisted dirty readiness, no fabricated nonce, external fresh-session evidence after uncertain fence/crash, fixed 2500 ms and 7500 ms business commands, whole-PCB single flight and separate probe/fence/actuation counts. Codec/substitute, actual port pairs and verified emulator remain separate evidence lanes. Codecs and correlation precede real I/O. A readiness probe never resolves a financial Unknown.

## Additional checkpoint results

Owner reports integrations-http-attempt-01 PASS for deferred long Retry-After and a stalled response body bounded by the linked owned deadline; these close the two concrete code-review requests in the implementer's checkpoint. Codec and real paired-port probes also passed separately in integrations-codec-attempt-01 and integrations-pairs-attempt-01. COM6/COM5 and COM3/COM4 exchanged nonce bytes bidirectionally through NekoLib.Devices at 115200/8-N-1; these are pair-only results, with no emulator, GUI or actuation. The final stable integration publication and independent review remain pending.


## Retry-After across calls

Additional concrete review request: the first defer fix suppressed only retries within one SendAsync invocation. Retain the provider/endpoint not-before state between successive/concurrent calls in the long-lived client, rather than permitting an immediate new UI refresh to send before the valid server deadline. Preserve the actual long delay without overflow; prove suppression through handlers/clock without long blocking sleeps or public API rate tests. This is pending at this log update and does not invalidate the separately passed codec/real-pair checkpoints.

HTTP02 completed the repeated-call cooldown fixture: ProviderNotBefore suppressed a subsequent request until the advanced test clock crossed the retained deadline, and an extreme long value remained deferred without overflow. This closes the cross-call review request in the implementer's checkpoint. The final stable publication/independent review still owns acceptance.
