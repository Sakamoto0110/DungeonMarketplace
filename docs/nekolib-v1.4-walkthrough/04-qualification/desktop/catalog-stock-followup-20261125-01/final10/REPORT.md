# New API item to stock — immutable delivery10

The owner reported being unable to register new API items for stock. Inspection of accepted09 found a concrete target-reset mechanism: import rebuilt the entire staff page; discovered members disappeared and the local product selector and price returned to the first product/default10. Approval/pricing could therefore address a different cached product. Missing targets returned silently. The stock filter itself correctly required approval, a positive whole-credit price and physical compatibility. No wrong-target historical write is inferred beyond the confirmed source mechanism and reported symptom.

Live public preflight returned200 for equipment237 members and potion category40. The actual application subsequently performed nine real HTTP requests successfully on the tested routes/resources, so no API-source fault was established in this run. Provider outcomes remain time/resource scoped. No backend/provider code change was needed.

## Delivered behavior and normal route

`Sistema` → `Catálogo • cadastrar e preparar itens` now keeps a persistent catalog state/control group. It retains route, preferred locale, selected external resource and local ProductId; price drafts belong to ProductId. Import selects that exact product, showing its name, approval, actual saved price and missing prerequisites. It does not approve, guess a price, allocate or add units. Approval returns a fresh product revision used by the next price action. Reimport/server refresh retain the product identity and local retail preparation. API errors keep a truthful previous-result label for the same query; no selected item/product and invalid prices receive actionable feedback.

`Cadastrar novo item no Catálogo` is available from stock for Administrator/Superuser. Operator instead sees explicit guidance to request catalog preparation from those profiles. `Usar produto no Estoque • escolher posição` preserves the selected physical location and offers the prepared product for an eligible empty location. It never replaces occupied contents. Allocation and adding units remain separate explicit actions. Monsters require Locker; spells remain catalog-only. Existing stock role/revision/lease/capacity/unknown guards and automatic stock refresh remain intact.

All asynchronous discovery uses the captured query and locale. Results are fenced by current session, panel instance and request/selection epoch. The previous panel is invalidated before a parent refresh awaits; only the latest parent read may rebuild controls. The stock shortcut is also busy/version fenced and rechecks its originating panel/product after its awaited stock read. Background service work remains off dispatcher. These changes do not alter native InputOnly300000ms, session/signout, media, supervision, financial fulfillment or diagnostic transports.

The normal launcher now defaults to `work/desktop-publish/fresh-demo-delivery-20261125-10` and reopens the same protected prepared installation without Initialize, reset, expansion or key replacement. Qualification used a distinct newly created fixture only. The earlier accepted09/05/02 publications, verdicts, fixtures and historical36/32/49/19 counts are preserved and are not combined into a new result count.

## Artifact identity and reuse

- Desktop EXE SHA256: `05D0ED9FC26EDE382F502D49C0268AB1056FD920916C8241E5F14F882189D322`.
- Desktop DLL SHA256: `2507DB2F0B1A8E3DF3A156F056C783DBD600AE95E2F0768DC823065760E17B9B`.
- 154 source/configuration/tool/test/contract inputs;76 published outputs; eight changed/added inputs versus accepted09. `source-manifest.json`, `output-manifest.json`, `delta-from-final09.json`, `freeze.json` and `reviewed-source.zip` bind the exact revision. Build/publish completed with zero warnings/errors. Archive verification checks all154 live/copied inputs with zero mismatches.
- `unchanged-input-binding.json` proves all three backend DLLs and MainWindow.xaml/.cs, IdlePage, MarketplaceViewModel, App.xaml.cs, EmulatorDiagnosticPanel and customer MarketplacePages source are exact09 matches. No41-diagnostic,300s Idle, purchase or broad regression campaign was repeated for this catalog-only change.
- New source files: StaffCatalogPanel and FunctionalCampaign.CatalogPreparation. StaffPage/StaffStockPanel supply the bounded catalog/stock wiring. Functional routing, README/launcher and an opt-in SELECT-only catalog mode in FunctionalProbe complete the delta. The probe's previous default12-table mode remains unchanged; optional `catalog` exports14 local tables including safe product/exemplar facts and corresponding SQL catalog identities, without credentials/email/verifiers.

## New retained fixture and exact product chain

`work/fresh-demo/functional-catalog-20261125-01` was initialized once, with no prior data reset. Terminal `DMP-FRESH-5b726092ef854519`; dedicated SQL `DungeonMarketplace_FreshDemo_5b726092ef854519`. Initial catalog was empty; all41 modeled stock positions had no product/units. No emulator or serial adapter was created for this workflow. No physical loading/hardware observation is claimed: the recorded replenishments are explicitly synthetic qualification stock actions.

| Resource key | Local/SQL ProductId | Intended retained result |
|---|---|---|
| `dnd5eapi/2014/magic-items/oil-of-etherealness` | `d94c66b1-bd5d-48f8-b635-21ea217e56a2` |First cached sentinel, approved19credits; unsent21draft never applied or transferred to another product. No stock assignment. |
| `dnd5eapi/2014/equipment/rope-hempen-50-feet` | `752aecf7-21a9-4292-9f32-cec66beecccf` |Genuinely new resource, imported unapproved/price0, then approved37credits; S4 explicitly allocated at0/capacity5, then separately replenished+3. |
| `dnd5eapi/2014/monsters/giant-rat` | `049a5fe2-d0dd-4769-b453-28abc56d24dc` |Distinct real live Locker route, approved23credits; A4 allocated at0, then one explicitly named exemplar. Category/HP/six attributes/individual note intentionally empty. Actual returned name is Rato Gigante. |

Requested/served locale, public source URLs and content hashes are retained in the product identity observations; no translation is invented. Names are display text; full external keys and ProductId are the oracle. Master catalog identity and terminal retail price/approval are separate authorities and are reconciled accordingly.

## Validation and execution basis

`normal01/scenario-results.json`: PASS28 saved observations in108310ms on `fresh-demo-catalog-candidate-01`, PID30148, actual normal WPF services, development tools OFF, real HTTP/ACE/dedicated SQL. Actions/confirmations are programmatic WPF, not native input. Principal observations:

- Empty baseline; sentinel prepared first; a distinct new Rope import remained selected/unapproved/price0 with blank price draft and all stock still zero/unassigned.
- Missing API member and empty/zero/negative/fractional/text price inputs produced feedback with zero product-price effects. Approval then price37 used the same ProductId/fresh revision; the sentinel stayed approved19 and retained its own unsent21draft.
- Reimport did not duplicate identity or change either product's preparation. Server refresh preserved target/draft. Local/SQL master IDs matched.
- Actual interleavings of a query with changed route/locale, old-panel completion after parent refresh, concurrent parent reads and an old stock shortcut with changed product kept the current target. These are explicit programmatic interleavings; no human-speed race is inferred.
- Same S4 physical position retained the prepared Rope; allocation added zero stock; only its separate+3 action created units. A distinct live giant-rat product then completed the Locker route with name alone and all optional fields blank.
- Operator price mutation was Forbidden; admin wallet unchanged; no serial/emulator/hardware traffic existed; bounded SQL convergence passed.

`final10-captures/scenario-results.json`: PASS8 saved observations in101682ms, exact final10/PID24428, normal DevOFF, SAME retained fixture reopened. Product identities/prices/stock survived. It adds explicit no-local-product and combined missing-product/price feedback, an explicitly synthetic VIEW-ONLY spell negative (never imported/persisted), and read-only final native views. Whole product/slot snapshots before/after match. No import, preparation, allocation, replenishment or hardware operation was repeated for captures.

Candidate01→final10 changes after the positive lane add only read-only qualification/capture logic, docs/launcher and SELECT-only probe mode; the StaffCatalogPanel/StaffPage/StaffStockPanel product source is unchanged from the tested positive composition. The final independent judge will replay the delivered normal native flow and retains acceptance authority.

## Native originals and safe closure

Final10 original native Screenshot.url JPEG files with companion metadata/hashes:

- `catalog-ready-selected-rope.jpg`: same Rope in API/local selectors, approved37 and eligible stock action; no first-cached substitution.
- `new-rope-stock-current-scrolled.jpg`: actual S4 three/capacity5, unsent+2 preview3→5 and Add action visible.
- `new-Locker-current-optional-empty.jpg`: actual A4 Rato Gigante and the single named exemplar with optional fields empty, occupied/add-disabled state.

These are unretouched native captures at1080×1872window/1080×1849client,96DPI, maximized on the target monitor with restore2700,-200. Programmatic ScrollToEnd placement is labeled; no native wheel/touch claim. Earlier candidate01 originals show the unapproved newly imported target and zero-stock+3 preview. Authentication and domain actions were programmatic and are not claimed as native transactions. No fake screenshot/background or alternative capture API was used.

`retained-state-selectonly.json` and `reconciliation.json` prove16 local events/16 distinct SQL receipts with matching IDs/transaction/stream/version/type/payload hashes and zero mismatches. All three local/source-master/replica product identities match; retail approval/prices match the terminal replica. There are exactly two movements (+3,+1), one exemplar and zero ledger/purchase/unit/hold/attempt rows. Import/approval/price/allocation created no unit movement. Reopen/captures added none.

`runtime-handoff.json` records complete initialization/normal/final family closure, workers/providers0 before supervisor shutdown and zero Marketplace/actualHost/emulator/probe at transfer. Final PID24428/Host42004 closed21:48:22UTC, no emulator existed. Product/tools/tests/contracts are frozen; the independent targeted judge owns the sole runtime after explicit handoff. No shared SQL/container shutdown, protected-owner fixture change, dependency-source read, migration work or external publication occurred.

Remaining limits: implementation observations complement rather than replace the independent own native C01–C08 replay. Public API outages outside tested outcomes are not ruled out; its error paths were inspected and existing exact backend/provider evidence remains scoped. Preventive isolation/complete read auditing and physical PCB/native touch remain unverified; unrelated policy and old-installation maintenance deferrals are unchanged.

Post-freeze read-only audit identified a narrower import-helper publication gap awaiting coordinator disposition: StaffPage.ImportCatalogResourceAsync checks editor identity/SelectionVersion, but does not capture the parent catalog-view epoch. During the interval after a parent refresh invalidates that epoch and before it replaces the editor, a completed import could still invoke SelectImported on the old editor and mutate shared selection state. No wrong persisted target/write was demonstrated. The tested old-panel case used discovery; it does not qualify this helper interval. The coordinator was notified before evidence sealing; product/runtime remain frozen and owned by the independent judge until an explicit boundary is released. This report does not declare that remaining stale-import interval resolved.

## Short operating guide

1. Administrator/Superuser: `Sistema` → `Catálogo`, or `Estoque` → `Cadastrar novo item no Catálogo`.
2. Choose type/language, press `Buscar itens na API`, select the desired `Item da API`, then `Importar item selecionado • zero unidades`.
3. Confirm that same name in `Produto cadastrado`; approve it, enter a positive whole-credit price and save. Read its eligibility explanation.
4. Press `Usar produto no Estoque • escolher posição`, choose a compatible empty channel/door and explicitly allocate. Then enter the units actually placed and press `Adicionar unidades ao estoque`. Locker name is required only for its unit. Optional fields/observations remain optional.
