# Prepared-normal SELECT observer17

This is a separate qualification project, outside the product solution and frozen241 source inputs. It references the exact final17 Core/Persistence assemblies and existing pinned NekoLib1.4.0/ACE/SQL packages. It does not modify the product, frozen app/SDK/191 helper bundle, bound50 reader, original seals, or any fixture. Build-only preparation did **not** execute the observer or open/decrypt normal data/providers. The independent judge owns runtime until explicit release; the coordinator must validate its sealed verdict before using this observer or activating normal data.

## Final publication and commands

The final observer publication is `publish03`, beneath this directory. Earlier `publish`/`publish02` and build logs are preserved preliminary packaging outputs, not the final observer. `observer-manifest.json` binds the final file set; `source-manifest.json` binds this separate source/lockfile. No global RPC endpoint or normal-app qualification endpoint is added.

After the coordinator's explicit normal-provider handoff, from this directory:

```powershell
.\publish03\DungeonMarketplace.NormalObserver17.exe base-before before-activation01
```

The only accepted data directory is `C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\installation-20261125-01`. The expected terminal is `DMP-FRESH-71aba2f594d34a9f`, with its matching database, localhost1433 app login, existing encryption settings and protected configuration SHA256 `33A99035A8CF84C7E32E4EEBC94BE808327684EC0C3EF38EAFB7EE2D0A2BF9A4`. It rejects configuration drift, reparse paths and alternate path/SQL inputs. It does not add a fixture marker, rename data, weaken FunctionalProbe or use the excluded f5/e313 fixtures. The caller supplies only one of two modes and a new simple report basename. Reports remain private under this directory's `private-exports`; existing reports are never overwritten.

The coordinator then checks the complete base export, protected-file hashes and coherent backup/preflight before the separately authorized preparation command. The exact existing sealed command is:

```powershell
& 'C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-feature-tools-20261128-17-final\current\DungeonMarketplace.FreshFeatureTool.exe' prepare-position-offers 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\installation-20261125-01' 'C:\Users\Nekovih\dev\DungeonMarketplace\qualification\desktop\catalog-allocation-20261128-01\normal-observer17\private-exports\feature-activation01.json'
.\publish03\DungeonMarketplace.NormalObserver17.exe active-after after-activation01
```

The preparation command uses the already authorized protected local SQL route; no credential is placed in these commands or exports. This README authorizes no execution on its own. Root must own the exclusive runtime/provider slot, validate the independent verdict, and admit normal preparation separately. No implicit activation occurs in the observer or launcher.

## Sequential read and loaded-module protocol

1. The coordinator confirms normal app/Host/qualification helpers are closed and reserves the single provider lane. It preserves a coherent current Access/config/key backup and verifies the closed baseline. Existing closed backup/reference is `qualification/coordination/catalog-allocation-20261128-01/prepared-baseline-before17-qa.json`; a changed configuration is refused, never overridden.
2. On each authorized execution, the observer loads Core/Persistence by their exact local assembly names and verifies path/SHA256 **before** configuration/provider use. The successful private report records the actually loaded module MVID, version, path and SHA. Expected Core is `6C77CD9248384348C71116DC156FC1855B0B05F2D6D2B5C16AAB835146F60DE1`; Persistence is `A306E86FB85EF1CF244ADAE9480F32376D1FB7094C76895D143C82A34FC30FD5`. Metadata-only preparation is not claimed as loaded-module execution evidence.
3. It holds the existing `marketplace.accdb.writer.lock` exclusively, open-existing/read only, through the entire export. It first probes exclusive read access to Access, closes that probe, then opens ACE with `Mode=Read`. It performs the frozen fixed SELECTs/metadata queries sequentially and closes ACE before SQL fixed SELECTs. No AccessStore, recovery, scheduling, service commands, DDL, activation, arbitrary SQL, credential/email/verifier selection or shared-server control is called. SQL credentials remain the original scoped app credential in memory.
4. The export is a sequential closed-installation observation, **not** a distributed atomic SQL/Access snapshot or a lock against external arbitrary SQL writers. Root's exclusive closed-provider protocol is essential. The writer lock is disposed on success/failure. Unexpected read/schema/binding errors produce nonzero status with bounded stage/type only; no `ReadFailed` row is accepted as an empty table. An incomplete/failed export is not preservation acceptance.
5. Base mode requires known base-v2 digests and terminal. Absent feature tables produce explicit presence metadata and empty arrays rather than a query against a missing table. Existing nonempty feature rows under the base digest are refused. Active mode requires extended digests, both feature tables, exact feature marker key/version/DDL hash/remote digest and terminal binding. It records feature columns/indices for root comparison without repairing anything.

## Exact expected activation effects, calculated from the private base export

Do not guess normal row counts without its authorized base capture. Let `N` be the number of pre-activation local SlotRow records with nonempty ProductId, and `E0/I0` be the captured local outbox/exact SQL receipt sets. Root computes N and the exact eligible product-price source rows from that export before admitting preparation.

For the first activation alone, before starting the app or syncing:

- The known local/SQL base schema digests become the respective known extended digests; base schema resources and version2 stay unchanged.
- The two local feature tables receive exactly N SlotOffer rows, each matching that slot/product with OfferRevision1. Each price is the existing positive integral Int64 product price, or0 when unpriced/invalid. Every allocated SlotRow revision increases exactly1; its inventory, enabled/held/exemplar/availability fields are preserved. Unallocated SlotRow rows are unchanged. No new stock or product is created.
- Local CurrentFreshFeatureRow adds exactly one PositionOffers.v1 marker. One `feature:PositionOffers.v1` operation and the activation audit are added. Local outbox adds exactly N `PositionPriceInitialized` slot events plus one `PositionOffersActivated` feature event, all in the activation transaction. This is not a financial/stock movement.
- SQL preparation creates its two exact feature tables/one marker and changes the known SQL digest/grants. Before online projection, DmpSlotOffer may still be empty: initialization events remain local. Existing SQL receipt/business rows remain unchanged by the prepare itself.
- The protected configuration/identity keys and all existing accounts, posted ledger amounts, purchases/units/attempts/holds, movements, D10 resolutions, products, prices, evidence and exemplars remain unchanged. Previously admitted UnitPrice/held credits/charge identifiers cannot be rewritten. Existing local ledger sum/customer balances remain exactly the before values; no welcome, credit, purchase or stock command is admitted.

Root compares full keyed row sets, not only totals. Financial comparison fields include Ledger EntryId/UserId/Amount/Kind/EffectKey/OriginalChargeId/OperationId/UnitId/PostedUtc/ActorId; Purchase identity/OperationId/quantity/original UnitPrice/state/timestamps; Unit identity/index/attempt/state/original UnitPrice; Hold identity/user/slot/credits/quantity/status; original Attempt and Resolution fields. Also compare complete selected account/product/price/exemplar/movement/evidence records and protected hashes. Audit/operation/outbox/feature/slot-revision deltas are evaluated separately using the exact activation identities/types.

After a separately controlled normal17 reopen/sync, measure actual ConservativeReuseDeadline recovery events/audits/slot changes separately; do not count them as activation replays or repair them. SQL then receives the pending E0 plus N+1 activation events and any specifically observed lifecycle events exactly once. Match EventId/TransactionId/StreamId/StreamVersion/PayloadHash/EventType/TerminalId, inspect no conflicts, compare the projected offers and preserve every original financial/stock business record. Repeated feature preparation is expected to return AlreadyActive/InitializedOffers0 without another feature marker/audit/operation/event. Do not manufacture repeated app opens, financial operations or stock writes to inflate checks.

Current preparation provides compile/deployment/source evidence only. Actual normal before/after data, loaded modules and effects remain unexecuted until root's later explicit handoff.
