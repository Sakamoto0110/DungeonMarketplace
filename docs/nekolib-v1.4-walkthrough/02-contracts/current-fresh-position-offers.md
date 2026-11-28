# Current fresh demo position offers

Delivery17 stores the sale price on the physical Spring channel or Locker door, independently of the product-wide legacy price. Spring prices are per unit; Locker prices apply to one exemplar. Allocation saves no stock. Replenishment remains in Stock. Product import and its existing explicit approval are Superuser operations; approval does not imply compatibility with every physical profile.

`SaveAllocationAsync` authorizes the persisted Administrator/Superuser session and accepts only the configured PCB-A Spring0..15 or PCB-B Locker0..24 positions. It atomically compares the expected slot identity/revision, saves the matching offer/product/capacity, and publishes the offer on the same slot stream. Product replacement/removal requires an empty, unheld, available position and cannot discard an exemplar. Removing a product retains the physical price; a contradictory removal amount is refused. Pure price edits may retain stock when the existing busy/Unknown/hold/diagnostic guards permit them. New empty configurations and missing product/price/capacity are refused. No inventory movement is created by allocation or price edits.

Quotes and admission read the matching positive position offer in the same local store transaction. A slot revision change invalidates an unadmitted quote. There is no runtime fallback to `Product.PriceCredits`. Already admitted purchase/unit/hold terms remain unchanged; D10 resolves the original reserved amount.

## Explicit current-fresh preparation

This feature does not alter the immutable AccessV2/SqlV2 resources or the legacy version/upgrade paths. It applies only to the known current DMP-FRESH configuration and its paired protected identity/database binding. Do not use it to investigate or upgrade earlier schema versions.

The tools-only command is:

```powershell
<sealed-feature-tools>/current/DungeonMarketplace.FreshFeatureTool.exe prepare-position-offers <data-directory> <new-report.json>
```

The coordinator must first close the owning app/providers, preserve a coherent paired configuration/key/Access backup, and use the existing protected local SQL preparation route. The normal launcher never obtains elevated credentials or prepares SQL. For the original retained demo, preparation remains a separate coordinator-controlled handoff after independent acceptance. Delivery17 refuses an unprepared normal open rather than use old product-wide prices.

Preparation validates known base/extended schema digests, the configured database's fresh-demo ownership, and the exact columns/types/lengths/precision/scale/nullability/primary keys of the two feature tables for each provider. It creates a bounded protected Access/config backup. SQL feature DDL, marker, grants and extended digest are prepared before local activation. The app credential cannot perform DDL. Local DDL may resume only when both expected feature tables have the exact known layout and are empty under the base digest. Unexpected/nonempty partial state fails closed; no generic repair or automatic restore exists.

The local activation transaction backfills each allocated slot once from its existing positive product price (otherwise an explicitly unpriced0 offer), bumps that slot revision, adds the feature marker and known extended digest, and records the declared audit/operation/slot events plus the activation event. Existing stock, accounts, ledger, purchases, holds and original admitted terms are preserved. Backfill of an already admitted hold does not reprice that hold. Existing product-wide price, legacy allocation and Stock allocation entrypoints cannot bypass the active position-offer policy.

The known extended digest makes frozen16b's public store open and SQL sink reject the activated feature rather than silently consume it. The isolated qualification verifies those public consumer boundaries; it does not run the old application or a legacy maintenance campaign.

Repeated/concurrent activated readiness checks validate locally and do not manufacture another audit, marker, operation or event. Activated local startup requires no remote readiness query, preserving existing offline sale/recovery policy. Before online projection/replay, the sink validates the remote extended marker/digest/layout. Slot/offer projection and its exact receipt are atomic; old packets without an offer do not erase a newer offer. Feature identity/config binding must remain unchanged during offline operation.

## Qualification boundary

Only the new marked `functional-position-offer17-20261128-01` fixture was activated for delivery17. The original prepared installation and retained f5/e313 fixtures were not opened or activated. Its prefeature Unknown setup uses frozen16b public consumer APIs and an explicitly substituted board/catalog. Current WPF actions use the real disposable SDK MCP bridge, ACE and SQL Server; API import uses the live API. The one offline3×50 purchase uses the verified release emulator and the existing development client-unavailability control, with the shared SQL server/endpoint unchanged. TX/ACK timing is not a native LED On/Off observation.

Source/publication/evidence manifests distinguish those setup, service, MCP and native layers. Physical touch remains unqualified. The History projection's existing demo full-table materialization limit is unchanged. No new global financial permissions or old-installation maintenance work is included.
