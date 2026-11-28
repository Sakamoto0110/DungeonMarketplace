# Persistence transaction seam v1

Contract: dmp-persistence/1.0.0, frozen by the sole Core/Data owner before business adapter implementation. This is the consumer-owned internal port, not a NekoLib feature. Both Access and SQL adapters belong to that same owner. Desktop cannot invoke this port or run SQL directly.

## Exact operation surface

`ILocalStore` is an internal atomic-command store. Its concrete command handlers run under the terminal writer lease. The public application service resolves the runtime session and the transaction rechecks the persisted actor/role. Each call opens one short provider session/transaction; no callback can perform transport, HTTP or SQL replication inside it.

```csharp
internal interface ILocalStore
{
    Task<T> ReadAsync<T>(Func<ILocalReadTransaction, T> read, CancellationToken cancellationToken = default);
    Task<T> ExecuteAsync<T>(Func<ILocalWriteTransaction, T> command, CancellationToken cancellationToken = default);
}

internal interface ILocalReadTransaction
{
    LocalState ReadState();
}

internal interface ILocalWriteTransaction : ILocalReadTransaction
{
    void CommitRegistration(RegistrationCommit commit);
    void CommitAdmission(AdmissionCommit commit);
    void CommitDispatch(DispatchCommit commit);
    void CommitDisposition(DispositionCommit commit);
    void CommitResolution(ResolutionCommit commit);
    void CommitInventory(InventoryCommit commit);
    void CommitCatalog(CatalogCommit commit);
    void CommitCredit(CreditCommit commit);
    void CommitRecovery(RecoveryCommit commit);
    void CommitOutboxLease(OutboxLeaseCommit commit);
    void CommitOutboxAcknowledgement(OutboxAcknowledgementCommit commit);
    void CommitOutboxConflict(OutboxConflictCommit commit);
}
```

`LocalState` is an immutable transaction-local read model, copied defensively from durable records. Commit types are immutable validated records, defined in Core/Data alongside their physical schema. They are not arbitrary SQL, JSON patches or individual row setters. Defining their record fields and physical mappings is the single owner's next T03 packet; no cross-owner business adapter may begin before that record packet is accepted. The seam's signatures and atomic operation semantics are frozen now; record/DDL completion is explicitly still open, not claimed as implemented.

An Execute callback is synchronous and cannot escape its session. It may call exactly one business Commit operation, or one outbox lease/ack/conflict operation. A handler appends its required audit and complete immutable event transaction group itself. A failure/cancellation before provider commit rolls back everything. Returned read values are detached copies. The adapter throws a typed local-store failure without returning a partially committed business success. Internal code cannot expose separate debit, hold, stock or outbox writes to Desktop.

## Required atomic units

| Commit | Rows/invariants in the same transaction |
|---|---|
| Registration | Account, protected email/index uniqueness, salted credential, wallet, unique welcome effect, operation receipt, audit and grouped outbox. Provisioning existing staff does not overwrite role/credential. |
| Admission | Persisted actor, original operation/payload binding, approval/quote/revisions, purchase+units, credit/stock holds and event group; checked nonnegative availability. |
| Dispatch | Reserved-state conditional update, one unique attempt per unit, profile/address/duration/reuse state, durable dispatch marker and outbox before transport handoff. |
| Disposition | Matching attempt/state/evidence; original holds consumed/released/retained; original-price debit and stock movement unique effect keys; exemplar location, audit and outbox. |
| Resolution | Persisted Operator+ role, sufficient evidence+reason, one resolution per attempt and idempotent operation binding; only original holds/price/effect keys. No new attempt. |
| Inventory | Expected slot revision, capacity/allocation/empty/hold/busy/Unknown exclusion, immutable movement, unique placement claim, actor/reason/audit/outbox. |
| Catalog | Stable provider/ruleset/collection/index deduplication, verified revision activation, approval/price history, no stock addition, audit/outbox. |
| Credit | Persisted Administrator+ role, operation/effect uniqueness, signed ledger entry, refund original-charge/remaining-refund checks and balance >= active holds. |
| Recovery | DispatchStarted -> Unknown; only never-started Reserved releases; no transport; conservative reuse state, audit/outbox. |
| Outbox lease/ack/conflict | Nonoverlapping owner lease/high-water/order, immutable event bytes/hash/group, ACK after matching remote receipt, original retained on conflict. |

## Schema ownership and gates

Access physical types/indexes and SQL catalog/inbox/projection types are versioned together in the same Core/Data packet. Unique account keys, effects, operation binding, attempt/unit identity, active slot/exemplar claims, receipts and stream versions require actual provider constraints and affected-row assertions. If ACE cannot express conditional uniqueness, use separate keyed active-claim rows in the same transaction. OleDb parameters follow placeholder occurrence, including repeated names.

SQL `IRemoteEventSink.ApplyAsync(EventBatch)` commits the entire immutable transaction group, all receipts, projections and contiguous stream versions atomically. A duplicate compares terminal/event/hash/stream/version/group identity before ACK; a different payload or gap records a conflict. No local financial/stock authority is copied back from SQL. Versioned read-only catalog refresh has its own cursor. No sync or recovery method can call a board adapter.

T01 provider probes only qualify runtime/provider primitives. T03/T06 must implement and qualify these business units on real stores. Memory/file substitutes and metadata are classified separately. The physical actuation gate stays closed until local invariants pass.
