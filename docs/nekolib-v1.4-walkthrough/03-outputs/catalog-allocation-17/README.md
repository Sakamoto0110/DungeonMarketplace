# DungeonMarketplace — Catalog API and Allocation

Status: **ACCEPTED_SCOPED_WITH_DECLARED_LIMITS**. Coordination verified the independent 92-file/25-binding seal and the implementer's 244-file packet. Explicit preparation and the normal retained-data opening/scheduled synchronization were completed as a separate post-acceptance readiness step. The exact application and reviewed source remain unchanged.

Catalog is separated into two real NekoLib PageViews. The default System destination is Alocação, available to Administrator and Superuser. Its Acessar API action appears only for Superuser and opens the separate API page. Administrator has no API placeholder block. Normal Back from API returns to Allocation through NekoLib navigation history.

## Use the two pages

| Page | Access | Operation |
| --- | --- | --- |
| API | Superuser only | Choose item type/language, search the live API, filter names, select multiple results and import. Per-item results distinguish import and approval. No stock units or position prices are created by import. |
| Alocação | Administrator or higher | Select Spring or Locker, select the physical position, choose one compatible product and enter that position's price. Salvar records configuration with zero added units. Cancelar discards the pending configuration. |
| Estoque | Existing Operator-or-higher rules | Replenish the already allocated product or enter the Locker exemplar through the existing Save/Cancel workflow. Allocation and replenishment are separate operations. |

Spring lists all 16 physical channels in Allocation, including unallocated ones. Locker uses the 25-door A1–E5 selector and a selected-door form. Stock continues hiding channels without an allocated product. Controls use the existing dark theme and hidden scrollbars; no global Viewbox scaling is used.

The price belongs to the physical position. For Spring it is the fixed price **per unit**: 50 credits × 3 units = 150 credits, independent of how many units are currently in stock. Different positions can hold the same product at different prices. A Locker door has its own fixed price for its single exemplar. Changing or removing a product preserves the position's configured price for review on the next assignment.

Product changes/removal require an empty position without active reservations, Busy or Unknown work. Price-only edits may preserve stocked units in the existing safe state. Missing product/price/capacity information is explained before a commit. A stale draft requires explicit review of current state; it cannot silently overwrite a replenishment or another configuration. Cancel does not undo an acknowledged or uncertain admitted operation.

The API requests pt-BR by default, while the source may return English product content. Requested/served language, provenance and verified images remain identified. Existing compatibility restrictions still apply, including unsupported spell vending and monsters being ineligible for Spring. Imported products with legacy global Price 0 can be allocated using a valid physical price; there is no runtime product-price fallback.

## Evidence and preserved behavior

The new isolated b86e fixture uses real ACE and SQL persistence. Its pre-feature setup explicitly substitutes one catalog record and a board returning Unknown. The original 50-credit purchase/hold was retained through feature activation at a current price 75, then one D10 Fulfilled disposition charged original 50 exactly once. This is a public-consumer-API supplement, separate from SDK UI execution.

Actual SDK MCP UI execution imported and approved two live products, configured positions at zero added units, removed/replaced an empty assignment, replenished S2 once with 3 units and entered one Locker exemplar. A public 3 × 50 = 150 quote was canceled without admission. A separate service test changed the stocked position 50 → 55, rejected the stale quote before dispatch, verified the new 165-credit quote and restored 50 without changing stock or wallet.

The single new public checkout used the verified release emulator: 3 units at 50 / 150 total, taking the customer 950 → 800 with no remaining hold. Client synchronization unavailability is an explicit existing qualification substitution; the shared SQL server stays running. Reopen/reconnection and the original same-operation replay are reconciled separately. This is not a claim of physical PCB or network-disconnection testing.

Historical 16b and the original 36 integration cases retain their scopes. New backend supplement assertions, actual MCP calls, native captures and independent checks are reported separately rather than summed into one score. Failed setup/metadata/assertion/Idle attempts remain preserved with their actual causes.

## Current-fresh feature preparation

Per-position prices use a bounded current-fresh feature, separate from the immutable base V2 DDL. Explicit preparation adds the known local/SQL offer tables and marker, copies existing valid prices once, advances the affected slot revisions and records the exact initialization events. It preserves accounts, balances, admitted purchase/unit/hold terms, stock and identity keys. Repeat activation adds no feature effects.

Known extended local/SQL schema digests prevent the specific frozen 16b store/sink from silently ignoring position prices. This is a narrowly tested current-fresh fence, not a general migration or rollback guarantee. Old-installation migration maintenance remains excluded. Already activated profiles reopen locally/offline; online projection validates the known remote feature and retains exact receipt/idempotency checks.

Normal prepared-data activation was a separate post-acceptance operation using the tested preparation tool, closed-file preflight and protected backups. Its 102 activation-only comparisons passed: three existing physical prices (10, 100 and 25 credits) were retained, three offers were added and four initialization events recorded. Stock quantities and original account, financial, catalog and admitted-work rows were preserved.

The accepted app then opened once normally, maximized on the terminal monitor, with no qualification MCP, development tools, authentication or business action. Existing 120-second scheduled synchronization projected the four initialization events and two measured ordinary `ConservativeReuseDeadline` events. Final state is **125 local events / 125 exact terminal-bound SQL receipts**, no pending rows, and three matching local/remote offers. No purchase or LIGHT/actuation was sent in this normal-installation session. Coordination independently passed 30 selected-data checks, including 21 complete local/remote business row sets and preservation of all original 119 event/receipt rows.

The two board journals are mutable protocol state: the normal identity probes changed only the owned-process anchor, probe timestamp and a cleared prior attempt marker. Successful clean boundaries, unchanged last-accepted/diagnostic fields and the exact probe-only trace were checked against the consumer source. Configuration and protected identity files remain byte-identical. An initial overbroad expectation that all non-database files would remain identical is retained as a failed test guard, followed by this bounded reconciliation. No journal was restored or reset.

No prepared-normal, f5 or e313 database was used for QA mutations. This normal feature activation is explicitly distinct from QA and from excluded old-installation maintenance. Raw backups, ACE/SQL exports, credentials and protected leases stay outside the user-facing package. See the [normal readiness report](C:/Users/Nekovih/Documents/Codex/2026-11-25/dungeonmarketplace-demo-coordination/outputs/catalog-allocation-17/reports/normal-readiness-17.md) for the measured lifecycle, key/configuration and runtime closure checks.

## Frozen artifact and independent result

The final artifact contains 241 reviewed source/ZIP entries, 76 application files, 66 SDK files and 191 original feature-tool files. DesktopSHA256 is `F8183F68681BA633231B03465ACBFCC6FA27B8B9355D20BED87F1776F5591292`; reviewed-sourceZIP SHA256 is `4A69F35E781CE3D96128717EFD2AA41520EEE77E77D030D34A8AC5A18E90A438`. Coordination independently verified every entry and immutable base/excluded-maintenance resources.

The judge executed 89 actual MCP calls: 88 expected assertions passed and one incorrect local price-prefill expectation is preserved. Its 153 final preservation/closure checks passed with zero business writes. All selected financial/stock/offer rows remained equal; 72 → 74 exact local/SQL receipts are only two declared ordinary deadline events across two app reopens. Thirteen transcripts and ten original images are indexed. The 21-case matrix explicitly distinguishes own execution, reviewed 73 implementer supplement assertions and unqualified edges.

An original supplemental SELECT reader carried an earlier Persistence DLL. The preflight failure and one nonbound read are retained. A separately manifested 50-file reader binds the exact final Core/Persistence and was used for the judge's canonical before/after evidence. The application, SDK and original 191-file bundle remain immutable. This resolved tool-packaging issue is not relabeled as an application defect. The protected normal observer is another separate qualification-only tool; neither exposes a normal-app MCP endpoint.

WPF remains net9.0-windows/win-x64 with NekoLib 1.4.0. Idle 300,000 ms InputOnly, synchronization 120 s, Spring/error 5 s and Locker 7.5 s are unchanged. Physical touch/real PCB/native Spring LED states, malformed-layout/concurrency/commit-loss injection, pending-base-payload injection and partial API failure remain unqualified as detailed in the report. Withdrawal-help/artwork redesign is the later user task; old-installation migration remains excluded.

- [Final independent report](C:/Users/Nekovih/Documents/Codex/2026-11-25/dungeonmarketplace-demo-coordination/outputs/catalog-allocation-17/reports/independent-review.md)
- [Implementation and exact effect report](C:/Users/Nekovih/Documents/Codex/2026-11-25/dungeonmarketplace-demo-coordination/outputs/catalog-allocation-17/reports/implementation-17.md)
- [Native comparisons and captures](C:/Users/Nekovih/Documents/Codex/2026-11-25/dungeonmarketplace-demo-coordination/outputs/catalog-allocation-17/GALLERY.md)
## Open the retained demonstration

Use [Start Demo.cmd](<C:/Users/Nekovih/Documents/Codex/2026-11-25/dungeonmarketplace-demo-coordination/outputs/catalog-allocation-17/Start Demo.cmd>). It starts the exact accepted publication with the verified release emulator and reopens the same prepared data. It does not initialize a new database. The normal app has no qualification MCP or development-tools endpoint.

The application executable is `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-17\DungeonMarketplace.Desktop.exe`. The launcher supplies the existing configuration and emulator route. Previous publications remain archived; the activated physical-price feature uses the schema fence described above.

The signed owner and judge reports are historical snapshots. Their statements that independent acceptance or normal activation was pending are retained verbatim. This guide and the separate normal-readiness report record the later coordination decisions without rewriting either signed report.
