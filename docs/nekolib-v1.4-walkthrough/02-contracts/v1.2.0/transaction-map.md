# Transaction and adapter mapping v1.2.0

The immutable intent fields are in commit-records.cs.txt and compiled from Core/CommitContracts.cs. The sole Core/Data implementation maps them to normalized provider rows. The internal asynchronous database-only callback cannot be called by Desktop; it owns one short DbSession/transaction. A Windows terminal-specific mutex and an exclusive database-path file lease precede admission; one serialized executor prevents cross-session writes in this process. Real unique constraints and conditional affected-row checks provide the durable claims.

| Intent | Complete local atomic row set / event streams | External work |
|---|---|---|
| RegistrationCommit | Account with DB-unique canonical username/email HMAC, salted adaptive credential and protected email; operation binding; one welcome ledger effect; audit and account+wallet event group | Hash/key crypto uses loaded memory; no SQL/HTTP in transaction |
| Demo provisioning | Same account primitive without public welcome; existing account left unchanged, including role/verifier | Explicit bootstrap/qualification entry, no public signup elevation |
| CreditCommit | Persisted Administrator+ role; original payload; signed append-only ledger/counter-entry; remaining-refund/hold bounds; wallet event/audit | No device/remote dependency |
| CatalogCommit | SQL master identity/revision fetched before local transaction; Access activation preserves local approval/price and adds zero stock; product event/audit | Source and SQL master import/download outside Access transaction |
| InventoryCommit | Persisted role/revision; allocation/capacity/exclusion; exemplar and unique placement; movement/effect; slot revision/audit/outbox | No actuation; stocked reassignment denied |
| AdmissionCommit | Persisted account, quote/price/stock/credit, operation receipt, purchase/units, unit credit+stock holds, unique slot claim, slot revision and event group | No transport on rejected/failed commit |
| DispatchCommit | Unique attempt per unit; conditional Reserved transition; original profile/address/duration; busy deadline and durable marker | Board handoff only after this commit |
| DispositionCommit | Matching attempt; accepted consumes hold and creates original-price charge/movement; no-effect releases; Unknown retains; all unit/purchase/slot/exemplar/audit/group effects atomic | No retry; timeout/exception/mismatch remains Unknown |
| ResolutionCommit | Persisted Operator+ role; stored witness type/ref/hash/attempt/time/role, content rehash and contradictory-observation check; one resolution; original holds/price/effects only | No board call; original attempt evidence retained; separate resolution digest/time/role projected |
| RecoveryCommit | Startup-only before admission; validates durable relationships/balances/stock; Started -> Unknown; only Reserved releases; conservative restart timing and events | No board dependency or resend |
| OutboxLeaseCommit | Bounded complete group/watermark, stream dependencies, durable lease/expiry/attempt count | Remote transfer follows local commit |
| OutboxAcknowledgementCommit | Matching receipt set/hash/version/group; whole group sent and durable success cursor | Only after remote commit confirmation |
| OutboxConflictCommit | Original bytes retained; permanent journal and dependent-stream inhibition | Independent streams progress |
| Authorized sync retry | Administrator+ reason/operation; original identity/hash/bytes/version unchanged; metadata reset and append-only audit event | External repair separate; wrong repair conflicts again without rewriting history |

## Provider constraints and integrity

ACE has real unique keys for username, email index, effects, operations, purchase/unit ordinal, attempt/unit, resolution/attempt, slot claim, physical board/address, exemplar placement and stream/version/event ID. SQL has terminal-scoped receipt/stream/projection keys, including physical terminal/board/address. Immutable ledger/movement/resolution/audit/exemplar/receipt tables also deny runtime UPDATE/DELETE. SQL compares existing immutable contents before returning a duplicate.

Credit/revision fields use integral DECIMAL(19,0) in ACE and BIGINT in SQL. OleDb parameters explicitly bind Decimal precision19/scale0 through documented @pN occurrence markers, avoiding unsupported implicit Int64 binding. Checked input overflow returns Validation without degrading a healthy store. Capacity and conditional affected-row checks run under the transaction. Startup validates normalized ledger/hold/unit/attempt/claim/stock/movement/placement relationships before admission.

The initial migration creates version1. Its exact DDL digest is checked on open; unknown versions/fingerprints reject without resetting data. No upgrade from a previously accepted production business schema exists yet. Draft fixtures retain their own fingerprints and are not silently migrated. Final freeze amendments are separate from the original candidate.

## Event/projection boundary

Envelope and payload explicitly carry schema version1. Core copies lists/bytes; SQL snapshots again before async waits. Exact UTF-8 bytes, SHA-256, IDs, stream versions and transaction identity persist immutably. Required non-null collections/row shape and supported schema are checked before apply. Wallet ledger/hold changes and movements are typed deltas, not a serialized financial database. Purchase/unit snapshots are bounded by admitted quantities. Receipt, version and normalized projections commit together.

One group is bounded to 1024 events, 4MiB per payload and 32MiB total. A normal tick claims at most 64 complete groups/1024 events from one watermark. Bounded scans/dependency checks never split groups; events beyond the watermark wait. SQL transient retry repeats the whole transaction within a fixed attempt bound. Backoff/lease/cursor metadata changes no financial authority. Catalog master/cache versions are separate from retail/stock/wallet versions.

## Identity and lifetime

Email AES-GCM/HMAC keys are versioned and DPAPI-protected outside source. Candidate keys persist before atomic DB reindex; the DB-selected version remains authoritative after failed commit. Missing required versions inhibit identity mutations. Synthetic paired restore/collision/rotation/candidate-failure recovery passed; production retirement/disaster policy remains pending.

New credentials use PBKDF2-SHA256 with 600000 iterations, a random per-user 24-byte salt, a 32-byte verifier and persisted algorithm/version/parameters, with constant-time verification. This follows the current [OWASP PBKDF2-HMAC-SHA256 work-factor guidance](https://cheatsheetseries.owasp.org/cheatsheets/Password_Storage_Cheat_Sheet.html#pbkdf2). Actual unaccelerated timings were 61/60/61 ms (median 61 ms) on this qualification host. This is the profiled interactive demo default; deployment-specific load and policy review remain future work. Persisted supported version-1 credentials retain their own work factor (120000 through 2000000), password and role; verification does not reset or silently overwrite them. The former 120000 profile remains in password-profile-120000-superseded.json; the canonical profile is qualification/core-data/password-profile.json. Only cycle/lease/timer tests accelerate time.

The writer mutex is named Global\\DungeonMarketplace.TerminalWriter.<SHA256(TerminalId)> and uses Windows default object security without ACL/policy changes. It spans Windows sessions on this host when the caller has access; access denial fails closed. A dedicated synchronous thread acquires and releases ownership on that same thread; bounded teardown signals and joins it. A copied database path cannot bypass the terminal identity lease. Abandoned ownership is acquired and reported, and operational admission still requires startup recovery. The headless campaign proves same-user cross-process/copy refusal and reacquisition after killing the owned passive child while an observer handle preserves the abandoned object. Different-user access and another host are not qualified. This is business writer exclusion, not a security sandbox.

GetSession is a nonblocking display snapshot; every protected transaction rechecks persisted role. RefreshSessionAsync offers an async UI refresh. Protected list reads throw public ServiceRejectedException; command methods return typed results.

Post-admission UI cancellation detaches. Application shutdown is separate: stop admission, cancel/drain workers, release only proven unstarted units, retain marker/Unknown/busy state. Command waiting and managed drain are bounded; drain failure is explicit and retains the live lease instead of claiming cleanup. Actual native/provider hang and supervision integration remain T09. This wave qualifies managed headless lifetime with a substitute controller, including late ACK isolation.
