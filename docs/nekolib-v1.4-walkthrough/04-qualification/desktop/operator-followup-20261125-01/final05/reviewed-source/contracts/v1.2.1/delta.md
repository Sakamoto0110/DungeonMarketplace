# Sender fairness and local-work amendment v1.2.1

This amendment corrects CORE-SYNC-001 from the independent v1.2.0 candidate-02 review. It changes consumer sender scheduling and executable qualification only. Compiled Core DTOs, event schemaVersion 1, immutable payloads/effect identities, physical DDL/fingerprints and the initial migration remain unchanged. The preserved v1.2.0 report/output is historical and T06 was not accepted by that review.

## Finite fair rounds

The sender uses EventSeq keyset pages of at most 16 pending/leased metadata rows rather than restarting a fixed prefix. A round captures one tail watermark and retains it across ticks. Appends beyond that watermark cannot prolong the round. When the keyset reaches its end, the next tick starts at zero with a fresh tail, revisiting earlier repaired groups, backoff and expired leases. The in-memory cursor/page/partial inspection are scheduling hints, not financial or delivery authority: service reconstruction starts a fresh round; durable outbox/lease/quarantine/receipts remain authoritative. Repeated process death can postpone work; one continuing sender has finite progress through any finite captured round.

Default per-tick budgets are 128 candidate rows, 128 discovery frontier checks, 64 complete groups and 1024 claimed events. Constructor qualification overrides are bounded. The atomic claim's separate frontier revalidation is bounded by the complete 1024-event group and batches of 16 streams; it is not included in the discovery check counter. Full atomic groups are never split. A multi-stream group inspection can pause across ticks and resumes within those budgets. Group headers are capped at 1025 rows to detect violations of the existing 1024-event producer/receiver limit. Metadata discovery reads no payload blobs. Group-size configuration must accommodate producer groups, as before.

## Transaction boundaries and ordering

Discovery and frontier checks use separate short read sessions. Each frontier read session checks at most eight streams, with cancellation checks between provider calls. The first non-sent EventSeq in a stream must belong to the candidate transaction. EventSeq is immutable local append order; the producer writes contiguous versioned groups atomically, sent history is terminal and no command can insert an earlier sequence. This avoids relying on the unexplained combined numeric-version predicate in the judge's first fixture; no external implementation cause is attributed.

The final atomic claim reloads and compares the entire group's identities/versions/hashes, current state, lease/backoff and watermark. It also rechecks preceding non-sent events for its stream frontiers in batches of at most 16 stream/sequence predicates before claiming the complete group. Thus discovery is not treated as permission to overwrite a changed lease or predecessor. Claim/ACK/conflict/retry changes remain atomic and preserve original bytes. No external work occurs inside the local transaction. The maximum legitimate group still bounds claim/ACK row mutations; native provider-call latency is not hard real-time.

Tick and discovery check cancellation at bounded boundaries. GetStatus uses grouped counts/oldest timestamps instead of loading every historical payload. A later eligible independent group is reached over multiple bounded ticks even when all earlier pending children have quarantined parents. Earlier work is revisited after wrap, including during continuous appends.

## Scheduler and retained policies

SyncScheduler starts its loop on the thread pool, so construction on a WPF caller context does not attach timer/ADO continuations to its dispatcher. Headless qualification uses a deliberately nonpumping SynchronizationContext; native WPF integration remains a later gate. Normal cadence remains 120 seconds, with explicitly labeled qualification overrides.

All prior identity/finance/physical rules remain: 600000-iteration new credentials and legacy verification/preservation; global TerminalId thread-owned mutex; current persisted roles; original D10 evidence/hold/price; no post-marker resend; immutable groups/receipts, quarantine, backoff, leases and nonoverlap. Real ACE regression covers 4096 blocked streams plus 4095 control, concurrent read and actual admission, exact blocked identities/bytes, continuous-tail exclusion, authorized original retry after wrap, lease expiry and cancellation. Its remote receipt sink is a substitute; the unchanged 26-case campaign still exercises real SQL separately.
