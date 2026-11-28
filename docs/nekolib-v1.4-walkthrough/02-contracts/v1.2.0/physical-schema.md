# Physical business schema v1

Contract: dmp-contracts/1.2.0; sole Core/Data ownership. All fields are NOT NULL. GUIDs are lowercase D text; absent optional IDs/text use an empty string. UTC is round-trip ISO text. Credits/revisions are exact integral DECIMAL(19,0) on ACE and BIGINT on SQL; checked Int64 conversions reject fractions/overflow. No financial snapshot blob is used.

## SchemaRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| SchemaId | INTEGER | int |
| Version | INTEGER | int |
| IdentityKeyVersion | INTEGER | int |
| TerminalId | TEXT(64) | nvarchar(64) |
| SchemaHash | TEXT(64) | nvarchar(64) |

Primary key: SchemaId. Unique keys: [].

## SyncStateRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| SyncId | INTEGER | int |
| LastSuccessUtc | TEXT(40) | nvarchar(40) |
| LastTickUtc | TEXT(40) | nvarchar(40) |

Primary key: SyncId. Unique keys: [].

## AccountRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| UserId | TEXT(36) | nvarchar(36) |
| PersonalName | TEXT(100) | nvarchar(100) |
| Username | TEXT(64) | nvarchar(64) |
| UsernameKey | TEXT(64) | nvarchar(64) |
| EmailIndex | TEXT(64) | nvarchar(64) |
| EmailCiphertext | LONGTEXT | nvarchar(max) |
| KeyVersion | INTEGER | int |
| Salt | TEXT(128) | nvarchar(128) |
| Verifier | TEXT(128) | nvarchar(128) |
| Iterations | INTEGER | int |
| Algorithm | TEXT(32) | nvarchar(32) |
| CredentialVersion | INTEGER | int |
| Role | INTEGER | int |
| Enabled | INTEGER | int |
| CreatedUtc | TEXT(40) | nvarchar(40) |

Primary key: UserId. Unique keys: [('UsernameKey',), ('EmailIndex',)].

## ProductRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| ProductId | TEXT(36) | nvarchar(36) |
| SourceKey | TEXT(200) | nvarchar(200) |
| Provider | TEXT(40) | nvarchar(40) |
| Ruleset | TEXT(20) | nvarchar(20) |
| Collection | TEXT(40) | nvarchar(40) |
| ResourceIndex | TEXT(100) | nvarchar(100) |
| Name | TEXT(150) | nvarchar(150) |
| Description | LONGTEXT | nvarchar(max) |
| RequestedLanguage | TEXT(20) | nvarchar(20) |
| ServedLanguage | TEXT(20) | nvarchar(20) |
| Approved | INTEGER | int |
| Price | DECIMAL(19,0) | bigint |
| Revision | DECIMAL(19,0) | bigint |
| MasterRevision | DECIMAL(19,0) | bigint |

Primary key: ProductId. Unique keys: [('SourceKey',)].

## PriceRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| PriceId | TEXT(36) | nvarchar(36) |
| ProductId | TEXT(36) | nvarchar(36) |
| Price | DECIMAL(19,0) | bigint |
| ActorId | TEXT(36) | nvarchar(36) |
| EffectiveUtc | TEXT(40) | nvarchar(40) |

Primary key: PriceId. Unique keys: [].

## SlotRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| SlotId | TEXT(36) | nvarchar(36) |
| Kind | INTEGER | int |
| BoardId | TEXT(40) | nvarchar(40) |
| Address | INTEGER | int |
| Label | TEXT(40) | nvarchar(40) |
| ProductId | TEXT(36) | nvarchar(36) |
| ExemplarId | TEXT(36) | nvarchar(36) |
| Capacity | INTEGER | int |
| OnHand | INTEGER | int |
| Enabled | INTEGER | int |
| PendingDisable | INTEGER | int |
| Revision | DECIMAL(19,0) | bigint |
| BusyUntilUtc | TEXT(40) | nvarchar(40) |
| LastDurationMs | INTEGER | int |

Primary key: SlotId. Unique keys: [('BoardId', 'Address')].

## SlotClaimRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| SlotId | TEXT(36) | nvarchar(36) |
| PurchaseId | TEXT(36) | nvarchar(36) |

Primary key: SlotId. Unique keys: [].

## ExemplarRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| ExemplarId | TEXT(36) | nvarchar(36) |
| ProductId | TEXT(36) | nvarchar(36) |
| Name | TEXT(100) | nvarchar(100) |
| Category | TEXT(100) | nvarchar(100) |
| HitPoints | INTEGER | int |
| AttributesJson | LONGTEXT | nvarchar(max) |
| Trait | LONGTEXT | nvarchar(max) |

Primary key: ExemplarId. Unique keys: [].

## PlacementRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| SlotId | TEXT(36) | nvarchar(36) |
| ExemplarId | TEXT(36) | nvarchar(36) |

Primary key: SlotId. Unique keys: [('ExemplarId',)].

## LedgerRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| EntryId | TEXT(36) | nvarchar(36) |
| UserId | TEXT(36) | nvarchar(36) |
| Amount | DECIMAL(19,0) | bigint |
| Kind | TEXT(32) | nvarchar(32) |
| EffectKey | TEXT(150) | nvarchar(150) |
| OriginalChargeId | TEXT(36) | nvarchar(36) |
| ActorId | TEXT(36) | nvarchar(36) |
| Reason | LONGTEXT | nvarchar(max) |
| OperationId | TEXT(36) | nvarchar(36) |
| UnitId | TEXT(36) | nvarchar(36) |
| PostedUtc | TEXT(40) | nvarchar(40) |

Primary key: EntryId. Unique keys: [('EffectKey',)].

## HoldRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| UnitId | TEXT(36) | nvarchar(36) |
| UserId | TEXT(36) | nvarchar(36) |
| SlotId | TEXT(36) | nvarchar(36) |
| Credits | DECIMAL(19,0) | bigint |
| Quantity | INTEGER | int |
| Status | INTEGER | int |

Primary key: UnitId. Unique keys: [].

## PurchaseRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| PurchaseId | TEXT(36) | nvarchar(36) |
| UserId | TEXT(36) | nvarchar(36) |
| SlotId | TEXT(36) | nvarchar(36) |
| OperationId | TEXT(36) | nvarchar(36) |
| RequestHash | TEXT(64) | nvarchar(64) |
| RequestedQuantity | INTEGER | int |
| UnitPrice | DECIMAL(19,0) | bigint |
| ProductId | TEXT(36) | nvarchar(36) |
| ExemplarId | TEXT(36) | nvarchar(36) |
| QuoteId | TEXT(36) | nvarchar(36) |
| SlotRevision | DECIMAL(19,0) | bigint |
| ProductRevision | DECIMAL(19,0) | bigint |
| CreatedUtc | TEXT(40) | nvarchar(40) |
| UpdatedUtc | TEXT(40) | nvarchar(40) |
| State | INTEGER | int |

Primary key: PurchaseId. Unique keys: [('OperationId',)].

## UnitRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| UnitId | TEXT(36) | nvarchar(36) |
| PurchaseId | TEXT(36) | nvarchar(36) |
| UnitIndex | INTEGER | int |
| AttemptId | TEXT(36) | nvarchar(36) |
| State | INTEGER | int |
| UnitPrice | DECIMAL(19,0) | bigint |

Primary key: UnitId. Unique keys: [('PurchaseId', 'UnitIndex')].

## AttemptRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| AttemptId | TEXT(36) | nvarchar(36) |
| UnitId | TEXT(36) | nvarchar(36) |
| BoardId | TEXT(40) | nvarchar(40) |
| Address | INTEGER | int |
| DurationMs | INTEGER | int |
| ProfileVersion | TEXT(40) | nvarchar(40) |
| StartedUtc | TEXT(40) | nvarchar(40) |
| EvidenceDigest | TEXT(64) | nvarchar(64) |
| Outcome | INTEGER | int |
| ReasonCode | TEXT(64) | nvarchar(64) |
| ObservedUtc | TEXT(40) | nvarchar(40) |

Primary key: AttemptId. Unique keys: [('UnitId',)].

## ResolutionRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| ResolutionId | TEXT(36) | nvarchar(36) |
| AttemptId | TEXT(36) | nvarchar(36) |
| Outcome | INTEGER | int |
| ActorId | TEXT(36) | nvarchar(36) |
| ActorRole | INTEGER | int |
| Reason | LONGTEXT | nvarchar(max) |
| EvidenceDigest | TEXT(64) | nvarchar(64) |
| RequestHash | TEXT(64) | nvarchar(64) |
| OperationId | TEXT(36) | nvarchar(36) |
| ResolvedUtc | TEXT(40) | nvarchar(40) |

Primary key: ResolutionId. Unique keys: [('AttemptId',)].

## MovementRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| MovementId | TEXT(36) | nvarchar(36) |
| SlotId | TEXT(36) | nvarchar(36) |
| ProductId | TEXT(36) | nvarchar(36) |
| ExemplarId | TEXT(36) | nvarchar(36) |
| Delta | INTEGER | int |
| EffectKey | TEXT(150) | nvarchar(150) |
| ActorId | TEXT(36) | nvarchar(36) |
| Reason | LONGTEXT | nvarchar(max) |
| OperationId | TEXT(36) | nvarchar(36) |
| UnitId | TEXT(36) | nvarchar(36) |
| OccurredUtc | TEXT(40) | nvarchar(40) |

Primary key: MovementId. Unique keys: [('EffectKey',)].

## OperationRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| OperationKey | TEXT(80) | nvarchar(80) |
| RequestHash | TEXT(64) | nvarchar(64) |
| ResultId | TEXT(36) | nvarchar(36) |
| Kind | TEXT(32) | nvarchar(32) |

Primary key: OperationKey. Unique keys: [].

## AuditRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| AuditId | TEXT(36) | nvarchar(36) |
| Kind | TEXT(40) | nvarchar(40) |
| ActorId | TEXT(36) | nvarchar(36) |
| ActorRole | INTEGER | int |
| OperationId | TEXT(36) | nvarchar(36) |
| Reason | LONGTEXT | nvarchar(max) |
| SubjectId | TEXT(36) | nvarchar(36) |
| OccurredUtc | TEXT(40) | nvarchar(40) |

Primary key: AuditId. Unique keys: [].

## EvidenceRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| EvidenceId | TEXT(36) | nvarchar(36) |
| AttemptId | TEXT(36) | nvarchar(36) |
| EventKind | TEXT(40) | nvarchar(40) |
| WitnessId | TEXT(36) | nvarchar(36) |
| WitnessRole | INTEGER | int |
| ObservedUtc | TEXT(40) | nvarchar(40) |
| Summary | LONGTEXT | nvarchar(max) |
| Reference | TEXT(80) | nvarchar(80) |
| Hash | TEXT(64) | nvarchar(64) |

Primary key: EvidenceId. Unique keys: [].

## StreamRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| StreamId | TEXT(100) | nvarchar(100) |
| Version | DECIMAL(19,0) | bigint |

Primary key: StreamId. Unique keys: [].

## OutboxRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| EventSeq | COUNTER | int |
| EventId | TEXT(36) | nvarchar(36) |
| TransactionId | TEXT(36) | nvarchar(36) |
| TerminalId | TEXT(64) | nvarchar(64) |
| StreamId | TEXT(100) | nvarchar(100) |
| StreamVersion | DECIMAL(19,0) | bigint |
| EventType | TEXT(64) | nvarchar(64) |
| OccurredUtc | TEXT(40) | nvarchar(40) |
| OperationId | TEXT(36) | nvarchar(36) |
| PayloadB64 | LONGTEXT | nvarchar(max) |
| PayloadHash | TEXT(64) | nvarchar(64) |
| State | INTEGER | int |
| LeaseId | TEXT(36) | nvarchar(36) |
| LeaseUntilUtc | TEXT(40) | nvarchar(40) |
| Attempts | INTEGER | int |
| NextAttemptUtc | TEXT(40) | nvarchar(40) |
| ConflictReason | TEXT(64) | nvarchar(64) |

Primary key: EventSeq. Unique keys: [('EventId',), ('StreamId', 'StreamVersion')].

## ConflictRow

| Column | ACE | SQL projection equivalent |
|---|---|---|
| ConflictId | TEXT(36) | nvarchar(36) |
| TransactionId | TEXT(36) | nvarchar(36) |
| StreamId | TEXT(100) | nvarchar(100) |
| Reason | LONGTEXT | nvarchar(max) |
| OccurredUtc | TEXT(40) | nvarchar(40) |
| Resolved | INTEGER | int |

Primary key: ConflictId. Unique keys: [].

SQL inbox, streams, safe account projection and catalog master are declared exactly in src/DungeonMarketplace.Persistence/Schema/SqlV1.sql. TerminalId scopes every reporting projection; SQL account projections exclude email, index, cipher, salt and verifier.
