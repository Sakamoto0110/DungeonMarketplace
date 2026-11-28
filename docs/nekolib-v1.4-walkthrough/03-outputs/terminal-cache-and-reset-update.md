# DungeonMarketplace follow-up: terminal maintenance, sign-out, inventory and controller tests

Take this update after the current delivery. Extend the existing WPF terminal with the cache policy, maintenance action, visible sign-out, inventory workflow and controller test panel described below. Use English for code and documentation and pt-BR for the UI. Follow the existing project and source-access constraints.

## System page

Keep the existing staff functions and role checks. Operators can review synchronization, replenish stock and reconcile uncertain deliveries. Administrators also manage catalog approvals, allocation, prices, credits and synchronization conflicts. Superusers also control slot activation and empty-slot hardware tests.

Add a **Cache e manutenção** section. Show the last successful catalog refresh, availability of the SQL catalog, cached product and image counts, media cache size and the outcome of the last maintenance action. Keep catalog refresh status distinct from the existing sales synchronization status. Proposed permissions: operators can view status, administrators and superusers can refresh the catalog, and only a superuser can reset this terminal's cache. Enforce permissions when the command executes.

## Cache policy

- SQL Server owns the imported catalog. Access holds the terminal's verified copy. Local media files are shared by content hash. Use the existing provider, ruleset, collection and index for product identity and track locale variants independently.
- Serve browsing and offline sales from the last verified local revision. As a proposed default, check SQL in the background when the last successful check is over 24 hours old, including after connectivity returns. **Atualizar catálogo** triggers an immediate check. Age schedules verification and never makes a stocked product unavailable by itself. Keep the existing sales event synchronization cadence independent.
- Fetch changed data once, validate it and activate the complete catalog revision atomically. Keep the previous usable copy on a failed or interrupted refresh. Show verified local art, with a category icon when artwork is unavailable. Reuse matching files across products and locales. Reclaim unreferenced media and abandoned temporary downloads after a successful refresh or reset, accounting for active readers. Keep the installed Idle video and application assets outside this cleanup.

## System action

Add one button labeled **Redefinir cache deste terminal**. Before execution, explain that it rebuilds the local catalog copy and cleans cached media, previews reclaimable files/bytes, and ends the current staff session after success. Show **Cancelar** and **Redefinir cache**. Scope the command to the current installation.

Access also owns local identities and login data, balances, the ledger, prices and approvals, slots, stock, exemplars, purchases, holds, hardware attempts, reconciliation, audit and the outbound synchronization queue. Preserve these records, their IDs and revisions, terminal configuration, recovery journals and the SQL master. Rebuild only the catalog portion that can be restored. If a product row mixes imported fields and local business fields, update the imported fields in place, preserving local fields and references. Never delete or recreate the entire Access file for this action. A full installation wipe or Windows reboot is outside this command.

Coordinate reset with the existing writer and active operations. If a sale or physical actuation is in progress, show the reason and allow a later retry. Prepare a replacement from SQL and verify it before switching. If SQL is unavailable, cancellation occurs, or the replacement cannot be built, keep the last usable catalog and report the outcome. Recover consistently if the app closes between activation and media cleanup. The reset must issue zero hardware commands. Record the actor, terminal, time, outcome and counts. After a successful reset, close the staff session and return to anonymous Idle.

## Sign-out

Add a clearly labeled **Sair da conta** button in **Minha conta** for every signed-in role. Reuse the existing sign-out and navigation reset. The footer arrow currently calls the same flow, but its label does not communicate sign-out. Return to anonymous Idle, clear the previous session and its transient UI, and preserve any durable purchase or reconciliation in progress. Verify via the visible button that the next customer cannot navigate back to the previous account or selection.

## Inventory

In **Sistema → Estoque**, let staff first choose Spring or Locker and then select a physical location. Show every configured location, including empty ones. Show the product or named exemplar, on-hand and reserved quantities, capacity where applicable and operational status. Retain the customer-facing Spring rule that only stocked channels are shown in the shop.

Make the common replenishment task short. For an allocated Spring, show the assigned product immediately, ask how many units to add and preview the change, for example **3 de 10 → 7 de 10**. For a Locker, use the A1–E5 map, show the current occupant, and ask for exemplar details only when placing an exemplar in an available compartment. Present **Alocar produto** separately for an unallocated location and an authorized role. Invoke existing inventory commands, respect held quantities and capacity, and show why an action is unavailable. Verify a real operator replenishment and a separate administrator allocation through the UI, including the resulting stock and movement history.

## Controller tests

Add **Sistema → Teste de controladoras** for superusers. Mirror the release emulator's channel and door organization: show all 16 Spring channels and all 25 Locker positions A1–E5 regardless of merchandise availability. Use the configured board/address mapping. Offer a single-position test and a sequential **Testar todos** run with scope Spring, Locker or both. Show current position, board connection, live progress and an outcome for every position, including skips and their reasons. Provide a stop control that prevents the next pulse and retains results already observed.

Use the existing empty-slot maintenance command and permissions, rechecking eligibility at each position. Before starting, show how many positions are eligible and explain that pulsed positions stay disabled for inspection. Skip stocked, reserved, busy or unresolved positions; report any unmapped positions explicitly. On loss of reply, keep the outcome uncertain, stop issuing pulses on that uncertain connection and never replay an uncertain pulse automatically. Use the accepted Spring and Locker timings. Log the actor, board, address and outcome independently of purchases, stock movements and wallet entries.

For acceptance use a disposable empty installation with the release emulator. Check that the selected position maps to the correct light and that a full run addresses each of the 41 positions once. Use a separate mixed fixture to verify skipping ineligible positions, stopping partway, loss of connection, per-position results, unchanged stock and balances, and zero purchase events. Capture the actual panel alongside the emulator and identify the test environment in the report.

## Cache and reset acceptance

Use a disposable installation with a populated Access database and representative catalog data. Exercise online reset, offline refusal, cancellation, interrupted execution, repeated reset and role enforcement. Include a priced and stocked product, a cached picture shared by two variants, an item without artwork, an offline sale awaiting upload and an unresolved delivery. Verify balances, stock, protected records, IDs, outstanding holds and event IDs across reset and reopen. Verify that the original pending sale later syncs exactly once. Confirm online/offline rendering and actual media reclamation. Supply a native screenshot of the section and its confirmation at the established terminal position. Have the independent reviewer check the evidence before closing the update.
