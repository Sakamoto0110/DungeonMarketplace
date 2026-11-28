# Next implementation wave: durable Core/Data and headless application use cases

Status: ACTIVE after the independently replayed T01 PASS was accepted on 2026-11-24.
Owner: existing consumer_owner, sole implementation executor and permanent Access/SQL schema owner.
Coordinator: visible chat 01a20f79-617f-7290-9ea0-5f190100b760.

## Intended outcome

Implement T03/T04/T06 and the headless inventory/catalog/fulfillment application use cases required to validate their monetary and physical-boundary invariants. Desktop remains the qualified foundation until this packet is accepted. No real serial actuation yet. Hardware and catalog ports may use explicitly labeled substitutes for this wave; actual Access and SQL must be used for durable acceptance.

Complete and version the immutable commit DTO fields, records, physical ACE/SQL DDL, migrations and transaction mapping from the accepted v1.1.0 seam before coding adapters. Keep one schema owner and freeze the packet for later Desktop/transport work. Do not replace required provider constraints with memory-only checks, save financial state only in an unreviewed snapshot blob, or permit Desktop database side channels. Use NekoLib.Data through documented APIs, canonical @pN positional markers, one short session per transaction and affected-row checks. Retain old qualification outputs and the exact qualified T01 publish.

## Required behaviors

- Process-wide local writer lease before operational admission; second instance denied; local failure stops monetary/stock/physical admission. SQL outage cannot bypass the local boundary.
- Four-field signup, unique canonical username and protected-email keyed index enforced by real provider constraints, repeatable personal names and chosen passwords, username-only login, salted adaptive per-user credentials, metadata/versioned verifier, constant-time verification and idempotent public +1000 welcome grant. Public role elevation denied. Staff provisioning preserves existing roles and changed credentials. No verifier/email/secret in SQL events, logs or evidence.
- Protect encryption/search keys and configuration outside source, qualify restore/collision/rotation behavior with synthetic isolated data, fail identity mutations closed on missing keys. Preserve existing pending production recovery/reset policy.
- Persisted current-role authorization in services. Own history/balance isolation. Operator replenishment and evidence-based D10 original-hold resolution; Administrator/Superuser allocation/catalog/prices/account/credit views and bounded adjustments/refunds; Superuser slot toggles and later empty hardware tests. No arbitrary finance via Operator, Pipes or Inspection.
- Separate imported product, local approval/price, allocation, stock, exemplar and movement. Import/approval creates zero stock. Empty/unheld/resolved reassignment only; capacity, unique placement, expected revisions and busy/Unknown exclusions are atomic. Implement the completed service read surfaces and frozen purchase totals/times.
- Quote revalidation, checked arithmetic, operation ID/payload binding, atomic per-unit holds/admission, durable dispatch marker before board handoff, one attempt per unit, historical-price effects. Accepted, proven-no-effect and Unknown paths; partial Spring releases only unsent units. Recovery never sends a command. Session cancellation after marker detaches rather than destroys durable work. Conservative busy/reuse timing survives restart. A substitute clock may shorten test wall time but does not establish actual hardware pacing.
- D10 verifies evidence type/reference/hash/attempt correlation and actual contractual event. Missing reason/evidence and Locker item-present alone cannot settle. Same resolution replays original; conflicting second rejects; original holds/price only, zero new actuation. Settled refunds remain separate authorized counter-entries.
- Atomic Access outbox groups with immutable bytes/hash/event/effect/stream identities. SQL transaction applies complete receipt/projection/version groups. Lost ACK replay, duplicates/conflicts/gaps, independent streams, leases/high-water/new-event/nonoverlapping ticks and bounded retries. Normal scheduler interval 120 seconds. Catalog download is separately versioned and never overwrites local wallet/stock authority. No board dependency in sync/recovery.

## Required qualification and packet

Run the three original traces through actual durable application services and real ACE/SQL, with substitute board/source labeled explicitly. Include concurrency of signup, wallet/slot admission, operation replay/conflicting payload, failures before local commit and after possible send, restart reconstruction, original price after catalog change, partial fulfillment and all D10 role/evidence/replay/conflict cases. Assert actuation-command count separately from probes.

Execute all ten synchronization cases from the handoff against real stores, simulating outages at the client or fixture seam without stopping the shared server. Compare before/after rows, immutable event bytes/hashes, receipts, stream versions and business effects. Preserve failed runs and reruns. Test meaningful invariants rather than methods mirroring their own implementation.

Use dedicated marked Marketplace databases/logins and scoped runtime credentials. Preserve NEKOLIB_SQLSERVER_PASSWORD secrecy. No unrelated project source, upstream internal tests, PDB/Source Link/decompilation, shared-server stop, global security changes, push or publication. Code/docs English; UI remains Portuguese. Headless tests create no windows. Do not run the upstream 168-case suite.

Deliver qualification/core-data/final-report.md, classified matrix, exact repeatable commands, schema/contract packet, changed-path and source/build/output hash manifests, synthetic fixture identities and evidence of no remaining provider sessions/background writers. The independent judge will replay the critical actual-store traces before enabling real actuation or connecting full Desktop flows. Partial and blocked rows stay explicit; do not substitute a provider or call open business work complete.

