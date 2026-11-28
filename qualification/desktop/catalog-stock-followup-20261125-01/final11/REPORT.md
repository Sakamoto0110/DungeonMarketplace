# Catalog import lifetime correction — immutable delivery11

Delivery11 completes the narrow stale-import seam identified during the read-only audit of held10. It retains the new persistent catalog→same-product approval/price→explicit physical allocation/replenishment workflow. Accepted09/05/02, held10, the earlier28-step positive lane and eight-step exact10 read-only lane remain distinct preserved scopes. Independent native C01–C08 acceptance is the judge's responsibility, not inferred from these implementer observations.

## Exact correction

StaffPage.ImportCatalogResourceAsync now captures the catalog-view epoch before awaiting its real import. UI publication requires that captured epoch still equal both the current parent epoch and the actually installed catalog view, in addition to the existing page/session, editor identity and selection-version checks. This closes the interval after a parent refresh invalidates the old view but before its asynchronous data read publishes a replacement. A legitimate durable import result still returns to its caller; only obsolete UI/shared-selection publication is suppressed. An already invalid old installed view also cannot satisfy the installed/current epoch equality.

Two internal qualification-only continuation gates exercise that exact interval. They require the explicit marked development fixture and an active Administrator/Superuser page, default to null, await asynchronously and time out after10s. They do not bypass authorization, alter source/transport results, run a receiver command or change financial/stock behavior. Their qualifier always releases/drains them in finally. Normal development-tools-OFF execution does not activate them.

The product change is confined to StaffPage. The other four delta inputs are functional routing, the focused catalog qualifier, README and launcher. Backend/stock/catalog-panel visuals, source adapter, Idle300000/InputOnly, Model/signout, supervision and customer pages remain unchanged. The normal launcher now points to immutable11 and continues reopening the protected prepared data without Initialize/reset/expansion. No owner or independent-judge fixture was used by these tests.

## Artifact and bindings

- Publication: `work/desktop-publish/fresh-demo-delivery-20261125-11`.
- EXE SHA256: `05D0ED9FC26EDE382F502D49C0268AB1056FD920916C8241E5F14F882189D322`.
- Desktop DLL SHA256: `DCBACC60883E53F0138815301BEB3F9E549300EF8A022196612A55B0E6475FEA`.
- 154 source inputs/76 outputs; five changed inputs versus held10. `source-manifest.json`, `output-manifest.json`, `delta-from-held10.json` and `freeze.json` identify them. Release build/publish: zero warnings/errors.
- `reviewed-source.zip` SHA256 `CEE106F1F477C1CC4FA85D797DD0755C4AC6251AA655FDBA1B6A460A6620DD34`; all154 live/copied input hashes match. `unchanged-input-binding.json` has12 exact matches: three entire backend DLLs and nine product/view files, including StaffCatalogPanel, StaffStockPanel, MainWindow/Idle/Model/App/diagnostic/customer sources.
- The 10-native originals remain correctly labeled10. No new screenshot is falsely claimed for11; its catalog/stock visual source is byte-identical, and the judge will provide the actual final11 native flow proof. No28/8,300sIdle,41LED, purchase or replenishment was repeated for this helper-only change.

## Focused exact11 observations

Both runs reopen the SAME retained `functional-catalog-20261125-01`, terminal `DMP-FRESH-5b726092ef854519`, dedicated SQL `DungeonMarketplace_FreshDemo_5b726092ef854519`. Each performs one actual HTTP reimport of the EXISTING Rope external identity. No new catalog identity/unit/assignment is created. Both have real ACE/SQL/HTTP, no emulator/serial adapter and zero hardware traffic.

| Run | Basis and disposition |
|---|---|
| `import-fence11` |PASS7 saved observations/1364ms; explicit marked DevON only for controlled UI continuations. The actual import service returned successfully, then a parent refresh completed its DB read and paused before replacement. Evidence confirms the old editor identity remains installed while current and installed view epochs differ. Releasing the import result preserved the sentinel ProductId and unsent31draft while the parent remained paused. Releasing the parent then created the new editor with the same sentinel/draft. |
| `import-valid11` |PASS6 saved observations/1335ms; normal DevOFF, no gates. A valid current import result selected the real Rope ProductId/price37. Selecting the sentinel again restored its own unsent31draft while its persisted price remained19. This validates that the new fence does not suppress legitimate completion. |

The narrow failing10 interval had not been dynamically qualified by its discovery-only old-panel case; it was reported before acceptance/sealing. Held10's report and partial seal preserve that limitation. The11 controlled case checks the formerly missing combination directly: real returned import + invalidated epoch + old editor still installed + parent replacement not completed. It distinguishes suppressed UI publication from cancelled or fabricated import results. No wrong persisted target/write in10 is invented.

The earlier positive normal01/candidate01 lane remains PASS28 saved programmatic WPF observations with real HTTP/ACE/SQL: genuinely new Rope through approval37→S4 allocation0→explicit+3; distinct live giant-rat through approval23→A4 allocation0→explicit named+1 with all optional fields empty; first cached Oil sentinel stayed approved19. Reimport identity, price-draft isolation, invalid-price feedback, stale route/panel/shortcut handling and persisted Operator denial were observed. Exact10 added eight read-only observations and original catalog/stock/Locker images. Their scopes are retained, rather than relabeling every old Desktop binary as11.

## Persistence, reconciliation and closure

`retained-state-selectonly.json` was exported with the opt-in safe catalog probe after both11 families closed, before runtime transfer. `reconciliation.json` compares frozen snapshots without opening another provider. All eleven business-table snapshots match held10 EXACTLY: three accounts, three products,41 slots, one exemplar, two movements and zero ledger/purchase/unit/hold/attempt/resolution rows. Only the original+3 and+1 stock effects exist; neither was repeated. All three ProductId/source-key/master/replica identities and terminal retail approval/prices19/37/23 match.16 local events match16 distinct SQL receipts in IDs, transaction/stream/version/type/payload hashes with zero mismatches. Reimports introduce no duplicate source identity, stock or financial effect.

`runtime-handoff.json` records both application/Host families closed, workers/providers0 and actual Marketplace/Host/emulator/probe0 at transfer. No emulator was created. Product/tools/tests/contracts were frozen22:00:05UTC; archive verification completed22:00:45UTC, then the coordinator received the sole runtime. Only additive report/hash evidence was written afterwards. The judge is now executing its own final11 native positive lane on its separate retained fixture; the implementer does not touch it.

Remaining limitations are unchanged: public provider availability is time scoped; controlled UI interleavings are programmatic, not native human races. Physical PCB/native touch, preventive isolation and complete read auditing are not claimed. Migration/old-installation maintenance and unrelated pending policies remain excluded. Shared SQL was never stopped, and no old key/store/publication was reset or promoted.

## Operating guide

Administrator/Superuser: `Sistema` → `Catálogo` (or stock's `Cadastrar novo item no Catálogo`) → choose type/language → `Buscar itens na API` → select `Item da API` → `Importar item selecionado • zero unidades`. Confirm that same `Produto cadastrado`, approve it and save an explicit positive whole-credit price. `Usar produto no Estoque • escolher posição` returns to the chosen location; select an eligible empty position, allocate, then separately add the units. Locker requires a name only for its unit; observations/HP/attributes remain optional. Operator can replenish prepared assignments and is directed to Administrator/Superuser for new catalog preparation.
