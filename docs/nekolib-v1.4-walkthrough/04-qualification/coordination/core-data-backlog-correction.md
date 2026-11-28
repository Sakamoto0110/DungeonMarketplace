# Prepared correction: independent T06 backlog finding

Status: ACTIVE after the closed independent CORE-SYNC-001/P2 verdict was received and verified. Product owner remains consumer_owner. No real transport work is released yet.

## Observed condition

Judge replay passed all 26 baseline cases, but backlog-repro-02.json confirmed that the fixed TOP4096 pending/leased window can exclude later independent work forever. Fixture: 4096 distinct streams, each with an earlier State3/version1 parent and a State0/version2 child; independent work is later in EventSeq order. Two ticks made zero remote calls and left pending4097 unchanged. Control with4095 sent the independent event. The judge additionally measured ClaimOutbox holding the local transaction/gate: Tick18099ms and concurrent GetStatus waited16976ms after being queued1s into the scan. See the final judge report for authoritative paths/numbers.

The first backlog-repro-01.json did not reproduce the hypothesis and is retained. An unrelated surprising ACE combined predicate at version2502 is an observation without attributed cause; do not blame or inspect external implementation. The successful reproduction isolates simple versions1/2 in different streams.

## Required correction

Implement fair forward progress through a pending backlog of arbitrary size while keeping scan/transaction work bounded. Preserve complete immutable groups, per-stream predecessor ordering, high-water exclusion of new events, nonoverlap, leases/backoff/conflict quarantine and receiver identity checks. Independent streams must progress past a window filled with blocked/leased/backoff descendants. Earlier work must be revisited when it becomes eligible. A larger fixed TOP limit alone does not meet this requirement.

Keep each local transaction/gate hold short and cancellation-aware. Avoid thousands of per-candidate provider queries under one ClaimOutbox transaction. Bound selected rows/pages/groups and establish progress across ticks or use a proven eligible-frontier query. Preserve validated business/identity/fulfillment policies, 600k generation/legacy verification and terminal-wide lease behavior. Use only allowed public contracts/own consumer code.

Add a meaningful regression reproducing the4096 blocked-stream case and4095 control, proving independent ACK and unchanged blocked parents/children/original bytes. Assert bounded scan/tick behavior and a concurrent state read completing promptly, using a documented environment-tolerant bound. Cover cursor wrap/new events/expiry where the chosen algorithm needs it. Retain the judge's old candidate reproduction as failing evidence; record corrected timings against the same setup. Do not disguise a fixture/clock/sink substitute as actual SQL/hardware.

Run the full current26-case real ACE/SQL suite plus the new regression against a fresh published candidate. Version any schema/contract amendment needed; preserve the earlier freezes and immutable published candidate02. The coordinator has already archived all44 compilation inputs and54 packet artifacts at qualification/coordination/snapshots/core-data-candidate-02. Work in your existing code/root/contract scopes and a fresh qualification/core-data correction run namespace; judge-owned prefixes remain excluded.

Deliver fresh canonical code/managed-output hashes, classified results, corrected report/amendment/manifest and explicit no-writer/process closure. The independent judge must replay the correction and backlog probe before the Core/Data gate is accepted. No GUI, actual serial/emulator, unrelated project source/DB, shared-server stop, push or publication.


## Algorithm review note

Owner proposed keyset EventSeq pages + persisted cursor, with earliest unsent stream event ordered by EventSeq, separate short discovery transactions and atomic revalidation/claim, and aggregate status reads. Coordinator requested a stable scan-round watermark across ticks so continuous appends cannot prevent wrap/revisit, and full group/predecessor revalidation in the final claim. Also ensure SyncScheduler executes in background when constructed from a WPF SynchronizationContext; current constructor-started async loop can otherwise capture its caller's context. Native UI proof remains a later wave; this is within background T06 behavior.
