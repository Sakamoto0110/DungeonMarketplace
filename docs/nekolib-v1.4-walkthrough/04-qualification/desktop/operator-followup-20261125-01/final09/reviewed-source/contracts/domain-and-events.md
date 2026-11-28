# Domain, records and events

Contract: `dmp-contracts/1.0.0`. Logical records below are not provider DDL. Data owner exclusively implements/qualifies ACE and SQL schema/types/indexes. IDs are immutable GUIDs; persisted text is lowercase D format. UTC instants use one unambiguous provider representation; credits checked signed Int64 integral, price > 0, quantities positive Int32, revisions monotonic Int64.

## Invariants and transaction cuts

`posted = sum(CreditEntry.Amount)`; `availableCredit = posted - activeCreditHolds >= 0`; `availableStock = onHand - activeStockHolds >= 0`; `onHand <= capacity`. One active hold per unit/type, one active Locker placement by slot and exemplar. Import/approval adds zero stock. Effective price/allocation revision is frozen at admission. One writer lease before operational services; acquire wallet then slot in stable order; one outstanding command per PCB. Never hold Access transaction across serial/HTTP/SQL.

1. **Admit transaction:** bind terminal+operation ID to immutable request hash; revalidate session/role/quote/approval/stock/credits/slot/revisions. Commit purchase, unit rows, stock/credit holds, audit and outbox atomically. Identical operation returns original; changed payload rejects.
2. **Dispatch transaction:** Reserved → DispatchStarted with unique AttemptId/profile/address/duration, committed before transport handoff. Failed commit means zero handoff.
3. **Settle transaction:** accepted matching evidence → Fulfilled; atomically consume unit holds, append one historical-price debit, one stock deduction, unit/exemplar/audit/outbox. Never update historical ledger.
4. **Release transaction:** proven no effect or unattempted → terminal release of only that unit's holds, zero debit/physical stock move.
5. **Unknown transaction:** retain holds, evidence and blocked slot; stop remaining dispatches, release proven unattempted units. No auto resend or timeout-based disposition.
6. **D10 resolution transaction:** Operator/Admin/Superuser with sufficient independent contractual-event evidence + reason resolves one Unknown to Fulfilled or FailedNoEffect using original hold/price/effect keys. Same operation/outcome/evidence replay returns original; differing second resolution rejects `AlreadyResolved`/`OperationConflict`. Insufficient evidence changes nothing. No new dispatch. A refund of settled charge is a separate admin/su counter-entry.

## Unit transitions

| State | Meaning | Allowed next |
|---|---|---|
| Reserved | Durable holds, no dispatch marker | DispatchStarted; ReleasedUnattempted |
| DispatchStarted | Marker committed; physical effect possible | Fulfilled; FailedNoEffect; Unknown |
| Fulfilled | Accepted evidence + charge/stock settled atomically | Terminal; no dispatch |
| FailedNoEffect | Proven no physical effect; holds released | Terminal; fresh purchase required |
| ReleasedUnattempted | Proven never dispatch-started; holds released | Terminal |
| Unknown | Possible send, no conclusive durable result; holds retained | Fulfilled/FailedNoEffect only through authorized D10 resolution |

Recovery converts incomplete DispatchStarted to Unknown, even if crash may have preceded actual TX. Absence of logged bytes is not positive proof of no send. Reserved units may be released on restart because no dispatch marker exists. Fulfilled/failed/released units never return to dispatchable. All paths preserve at most one attempt per unit. Sequence bytes and sync IDs do not replace business identity.

Purchase summary includes exact requested/authorized/fulfilled/failed/unattempted/unknown counts: Reserved, InProgress, Fulfilled, Failed, Cancelled, PartiallyFulfilled or RequiresAttention. Unknown takes RequiresAttention even with partial success. Keep per-unit history.

Spring: one accepted 2500 ms pulse per unit, wait >=2500 ms after acknowledgement before next same-channel unit; no combined long pulse. Locker: accepted 7500 ms opening fulfills once, even uncollected; inhibit reuse for full cycle. Persist timing/profile/evidence and conservative reuse deadline; use monotonic time during process. On untrusted restart timing wait a fresh full interval. Timer/readback is not a door/drop sensor and never resolves Unknown.

Cancellation before durable admission has no effect. Before dispatch marker, committed release is allowed. After marker, UI cancellation/logout only detaches; worker persists terminal/unknown independently. Startup: acquire lease → validate local schema/keys → recover units/holds/reuse timing → expose safe availability → start sync → clean anonymous shell. Local-store failure stops money/stock/physical work; SQL cannot bypass it. 120-second input-only inactivity clears selection/history/overlays/session, not durable work.

## Durable record map

| Record | Keys and required fields |
|---|---|
| User/Credential/EmailIndex | UserId PK; PersonalName; UsernameDisplay + unique canonical key; unique keyed canonical EmailIndex + protected email fields/key version; Role/status/created UTC; per-user random salt/verifier/algorithm/version/parameters. No raw password, verifier/email in SQL feed |
| Wallet/CreditEntry/CreditHold | User wallet; EntryId PK, unique EffectKey, signed amount/type/actor/reason/operation/unit/original charge/time; HoldId PK, unit unique, amount/active/released-or-consumed time |
| Product/Variant/Revision | ProductId; unique provider+ruleset+collection+index; source URL/hash/locale/field fallback; separately activated catalog revision and verified media hash/provenance |
| Approval/PriceRevision | terminal+product; approved actor/time; price revision ID/positive credits/time. Purchase keeps original price |
| Slot/Allocation/Exemplar | unique terminal+board+address; kind/capacity/onHand/enabled/pending-disable/revision/busy-until; allocation/product/revision; unique exemplar identity and active slot/exemplar placement claim |
| Purchase/Unit/Attempt | unique terminal+operation + request hash; user/slot/quote/price/revisions/counts; unique purchase+unit index; state/holds; one AttemptId per unit with profile/address/duration/marker/evidence/result |
| StockHold/Movement | unit hold unique quantity=1; movement ID + effect key unique, signed delta/product/exemplar/slot/actor/reason/reference/time |
| Resolution/Audit | one terminal resolution per attempt; immutable outcome/actor role/reason/evidence/time/operation; safe before/after audit. Original attempt/evidence retained |
| Outbox/Lease/Cursor | EventId/terminal/stream/version/transaction group, immutable UTF-8 payload bytes + hash, state/attempts/retry/lease/ack UTC |
| SQL Receipt/Conflict | unique terminal+event ID; original hash/stream/version/outcome/time; projection/version transactionally committed; conflict retains expected/actual/original event |

If ACE lacks conditional uniqueness use a separate active-claim keyed row in the same transaction. OleDb parameters follow placeholder occurrence, including repeated placeholders; test asymmetric values. No shared live DbSession across workers.

## Effect and event identity

Unique ordinal keys: `welcome:{UserId}`, `charge:{PurchaseId}:{UnitIndex}`, `dispense:{PurchaseId}:{UnitIndex}`, `hold:{PurchaseId}:{UnitIndex}:{credit|stock}`, `replenish:{OperationId}`, `adjust:{OperationId}`, `refund:{OperationId}`, `resolve:{AttemptId}`. Refund additionally checks sum(refunds) <= original charge atomically. Resolution never creates another attempt or changes price. Different payload under same operation rejects.

Envelope v1 fields: schemaVersion=1, eventId, terminalId, transactionId, streamId, streamVersion (contiguous starting 1), eventType, occurredUtc, operationId, causationId?, subjectId, actorId?, payload, payloadHash. Hash = lowercase SHA-256 over exact immutable persisted UTF-8 payload bytes. Preserve bytes on replay, never reserialize. Receipt comparison includes event/hash/stream/version. No secrets, raw email or arbitrary request bodies.

Event families: AccountRegistered, WelcomeCreditGranted, PurchaseReserved, UnitDispatchStarted, UnitFulfilled, UnitFailedNoEffect, UnitReleasedUnattempted, UnitUnknown, UnitResolved, StockReplenished, AllocationChanged, ProductApproved, PriceChanged, CreditAdjusted, CreditRefunded, SlotStateChanged. Payload carries only safe IDs/counts/integral amounts/state/revision/effect keys/evidence digest. A local transaction emits one immutable transaction group with ordered events; SQL applies the entire group with receipts/projections in one transaction. Freeze this grouping before physical schema creation; do not acknowledge a partial group.

## Replication

Normal tick 120 seconds; one sender, bounded batch/high-water mark and per-stream order. New events wait beyond watermark; leases expire/reacquire after crash. SQL receipt+projection/version commit atomically, then ACK. Same ID/hash/group returns original outcome without effect; changed hash/version/gap quarantines original and blocks dependent stream, independent streams progress. Lost ACK leaves local pending; replay reads matching receipt and acknowledges locally. Transient remote failures retry whole transaction with bounded backoff/jitter. Catalog SQL→Access is separately versioned/read-only/atomic activation and never overwrites wallet/stock authority. Sync/recovery never dispatches hardware.
