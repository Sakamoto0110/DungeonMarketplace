# Candidate 17-01 — runnable handoff before any provider execution

Status: source/build/publication only. The normal 16b app, Host and emulator have not been controlled. All provider and app execution below remains gated on the coordinator's explicit exclusive runtime transfer.

## Publications

- App: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-17-candidate01\DungeonMarketplace.Desktop.exe`.
- SDK client/server: `work/desktop-publish/fresh-demo-tools-20261128-17-candidate01/{client,server}`. The source now registers 25 tools: the former Stock allocation combo is replaced by Allocation combo, with API query/select and actual public purchase added. Real tools/list evidence is pending.
- Current feature preparation CLI: `work/desktop-publish/fresh-demo-feature-tools-20261128-17-candidate01/current/DungeonMarketplace.FreshFeatureTool.exe`.
- Frozen16b public API harness: `work/desktop-publish/fresh-demo-feature-tools-20261128-17-candidate01/legacy/DungeonMarketplace.PositionOfferLegacyProbe.exe`. Its published Core/Persistence must match accepted16b hashes; it does not run an old desktop app or upgrade API.

Whole-solution build02 passed with zero warnings/errors. Publication bindings are recorded separately. Build success is not provider or UI acceptance.

## One new retained QA fixture

Use only `C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-position-offer17-20261128-01`. It must not already contain data for the initial one-time setup. Normal prepared installation, e313 and f5 are never opened or activated in this wave's QA. Reports/runs are under `qualification/desktop/catalog-allocation-20261128-01/owner17`.

Existing authorized local SQL credential injection is used only for the two CLI preparation processes, never printed or passed to MCP/normal application children. Shared SQL remains running.

```powershell
# ONLY after coordinator runtime handback; each report must be new.
& 'C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-feature-tools-20261128-17-candidate01\legacy\DungeonMarketplace.PositionOfferLegacyProbe.exe' setup-once 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-position-offer17-20261128-01' 'C:\Users\Nekovih\dev\DungeonMarketplace\qualification\desktop\catalog-allocation-20261128-01\owner17\legacy-setup01.json'
& 'C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-feature-tools-20261128-17-candidate01\current\DungeonMarketplace.FreshFeatureTool.exe' prepare-position-offers 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-position-offer17-20261128-01' 'C:\Users\Nekovih\dev\DungeonMarketplace\qualification\desktop\catalog-allocation-20261128-01\owner17\activation01.json'
& 'C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-feature-tools-20261128-17-candidate01\legacy\DungeonMarketplace.PositionOfferLegacyProbe.exe' fence-readonly 'C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\functional-position-offer17-20261128-01' 'C:\Users\Nekovih\dev\DungeonMarketplace\qualification\desktop\catalog-allocation-20261128-01\owner17\old-consumer-fence01.json'
```

If an intermediate setup stage fails, retain that fixture/report/operation plan and inspect its actual state. Never rerun `setup-once`, initialize, grant again under a new operation ID, or reset its database. Preparation can be repeated only under its documented idempotent known-feature protocol; a failed metadata/layout test is not permission to repair base tables.

## Declared setup and activation effects

Frozen16b setup is a clearly labeled public-consumer-API supplement. It uses a substituted catalog record and a scripted board that returns Unknown once, with real ACE and SQL catalog/event storage. It creates exactly one new base-v2 Access/SQL development installation, 41 empty physical positions, the original three zero-credit staff seeds, one common customer with welcome1000 once, one explicitly synthetic product, its approval, product price50, zero-stock S1 allocation and one S1 replenishment of one unit. A single customer quote/admission dispatches once to the scripted board: one purchase/unit/attempt/hold, Unknown, original price50, held50, posted0. Then one authorized old product price edit50→75 occurs. Final pre-activation business expectations: four accounts, one product, two price-history rows, one stock movement(+1), one purchase/unit/attempt/active hold, zero charges, S1 on-hand1/held1 and current global product price75. All base outbox transactions converge to exact real SQL receipts once. Actual audit/event counts and operation IDs are captured rather than inferred.

Feature activation with N=1 allocated slot creates two local feature tables and two SQL feature tables/markers/grants, plus the protected paired-file backup. In the one local feature transaction it creates exactly one SlotOfferRow(price75), increments S1 revision once, changes the known schema hash to the extended digest, inserts one marker/initialization operation/audit and produces two events: one slot-price initialization and one feature-audit event. Sync yields two new exact receipts and corresponding offer/slot/audit projections. Original purchase/unit/hold50, all balances, stock, exemplar and movement rows stay unchanged by activation. Valid reopen and repeated ensure create no additional feature audit/operation/offer/event. Normal recovery deadline effects, if any, are separately measured.

The frozen16b public store and sink must then reject the activated fixture's extended hashes. The remote check reuses an already receipted base event batch, so it introduces no new event or business row even if a test assertion fails. Final17 must reopen the same fixture. One existing authorized D10 Fulfilled resolution then consumes the original Unknown hold50: exactly one original-price debit50 and one stock consumption despite the current offer75. Repeating that SAME resolution operation must not create another effect. This is isolated service/provider proof, not emulator evidence; a final current17 qualification harness will record it separately.

## Actual MCP UI phase and bounded business effects

After the setup/activation supplements, use the same new17 fixture with one maximized main window at the monitor containing (2700, -200). MCP performs functional actions; Computer Use only captures visual states. Reopen is retained, never initialization. First short session should check the actual Allocation/API navigation, permissions, zero-unit forms and dark combo composition before broad scenarios.

The planned actual UI writes are bounded and explicit: two selected live API imports plus existing per-item approval; zero-stock S2/S3/A1 position allocations with explicit prices, including the same product at different positions; one empty S3 removal retaining its physical price and one explicit replacement; one Spring S2 replenishment(+3) and one Locker A1 exemplar entry(+1) through existing Stock. Cancel/missing-field/unsupported/stale/unauthorized attempts must add nothing. The 50×3 quote is displayed as150 and canceled before admission. A supplementary authorized current17 service test changes the stocked S2 price50→55 and rejects the old quote without actuation, leaving future UI price55. Exact successful commands/IDs/deltas are recorded once; no repeated stock save is used to recover a client assertion.

One actual public S2 offline purchase of one unit at55 is allowed through the verified release emulator, not real hardware, after the existing Superuser+development qualification action substitutes unavailable client synchronization. This produces one debit55 and one stock consumption; no other purchase is planned. Reopen proves persistence and zero mandatory remote feature-ready checks; the shared SQL server stays online. Reconnect uses the same existing client switch and real SQL sink, with exact receipts/no duplicate movements/debits. This is a labeled client-unavailability substitution, not a claim that SQL was physically stopped or the network disconnected.

New CLI `create-current-fresh` is available for a future genuinely new installation, but is not used for the above pre-feature interaction fixture because that setup intentionally needs the exact frozen16b base first. Normal release activation of the prepared installation remains a later separate coordinator-controlled operation after independent acceptance, using the tested `prepare-position-offers` command and protected backup/preflight. No normal user database is changed during owner/judge QA.
