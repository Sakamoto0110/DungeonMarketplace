# Contract delta: dmp-contracts/1.1.0

Owner: consumer_owner, the sole consumer implementation executor and permanent Core/Data owner. Coordinator assignment: T00 review gates plus T01 foundation, 24 November 2026.

## Ownership correction

Core/Data exclusively owns both Access and SQL schemas, repositories, migrations, atomic local transactions, catalog persistence and synchronization. It also owns provider adapters under `src/DungeonMarketplace.Persistence/` when introduced. Desktop owns views, view models, operations and composition. Desktop consumes application read/write services; no SQL or Access side channel may supply a missing screen query. The current executor owns all these areas sequentially; this is not permission for concurrent writers. Root solution/build/package files are assigned to the same executor for T01.

## Additive API completion

- `IInventoryService.GetExemplarAsync` reads persisted, publicly browsable exemplar details by stable ID. An unavailable/unknown exemplar returns a typed result rather than fabricated attributes. This exposes no account data.
- `IWalletService.FindAccountsAsync` returns a bounded account/username/name/role/wallet projection for Administrator or Superuser only, with authorization enforced inside the service against the persisted role. It omits email and verifier fields. Query length is bounded; limit is 1–200.
- `IWalletService.GetCreditFlowAsync` returns a bounded, time-filtered immutable credit ledger for Administrator or Superuser only. `CreditFlowQuery` has optional user ID, inclusive FromUtc, exclusive ToUtc and limit 1–200; valid range is positive and at most 31 days. Own balance/history remain separate methods for Common/Operator.
- `PurchaseSnapshot` gains UTC creation/update time, frozen authorized total, posted charge total and remaining held total. Unit prices remain historical; posted/held totals are derived from that purchase's original unit effects and active holds. Refunds remain separately linked counter-entries. These fields enable history without re-reading current prices.

The new source declaration in `src/DungeonMarketplace.Core/Contracts.cs` is compiled from this revision; no application service is implemented by T01. Existing positional purchase constructor fields remain unchanged and the added fields are init properties. All remaining v1.0.0 public method semantics apply, including current persisted roles, quote revalidation, evidence sufficiency and original-price D10 resolution without new actuation.

## Persistence and evidence

The exact transaction seam is frozen separately in persistence-seam.md. No business schema is created in T01: its FoundationProbe tables are disposable provider qualification fixtures and cannot become an alternative operational schema. Business physical DDL is owned by Core/Data in T03/T06 and will version the same packet.

Serial evidence uses `ActuationCommandCount` separately from `ReadOnlyProbeCount` and `ResynchronizationByteCount`. Zero-repeat and per-unit assertions refer to actuation, with raw frame/direction/timestamp records retained separately. Read-only probes never authorize settlement.

Preventive read isolation remains NOT ESTABLISHED; complete independent read-audit coverage remains UNKNOWN. This delta and a successful build are not application acceptance or an independent judge verdict.
