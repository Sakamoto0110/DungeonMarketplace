# Delivery17 — physical allocation, position pricing and separate catalog API

The additive delivery17 artifact is frozen and ready for independent acceptance. Allocation is a real Administrator/Superuser NekoLib page; API discovery/import is a separate Superuser child page. Prices belong to physical positions, Spring prices are per unit, and allocation adds zero stock. The owner completed actual SDK MCP flows, real ACE/SQL preservation and receipt checks, live API import, and one authorized offline3×50 purchase through the verified release emulator. Independent final-artifact/native acceptance remains pending; this report is not the judge's verdict.

## Frozen artifacts

All paths below are relative to `C:\Users\Nekovih\dev\DungeonMarketplace`.

| Artifact | Path | Files |
| --- | --- | ---: |
| WPF application | `work/desktop-publish/fresh-demo-delivery-20261128-17` | 76 |
| Actual SDK MCP client/server | `work/desktop-publish/fresh-demo-tools-20261128-17-final` | 66 |
| Explicit feature/setup/read-only supplements | `work/desktop-publish/fresh-demo-feature-tools-20261128-17-final` | 191 |
| Reviewed consumer source | `qualification/desktop/catalog-allocation-20261128-01/final17/reviewed-source.zip` | 241 |

`source-manifest.json`, `output-manifest.json`, `mcp-tools-manifest.json` and `feature-tools-manifest.json` bind every file. `tested-publication-binding.json` binds actual final PID42072, loaded managed-module SHA256/MVID identities and its completed MCP transcript. The final app is an exact byte copy of tested candidate02; SDK tools are an exact byte copy of tested candidate01. The feature bundle preserves separate `current`, `legacy`, `current-probe` and `snapshot` executables; the legacy supplement references the exact frozen16b public Core/Persistence DLLs, not an old running app. MCP packages remain tools-only. NekoLib1.4.0 and normal WPF net9.0-windows x64 dependencies remain pinned.

The normal launcher source now defaults to final17, as requested by the coordinator, and performs no implicit feature preparation. **The original normal installation has not been opened or activated for17.** It requires the later explicit, backed-up coordinator handoff after independent acceptance. The original prepared installation, retained f5/e313 fixtures, keys, accepted16b and all earlier publications/packets are preserved.

## Resulting application structure and behavior

`Views/Staff/Catalog/StaffAllocationPage.cs` uses `RequireRole(Administrator)`, `PageMetadata(Name="Allocation")` and transient reuse. `StaffCatalogApiPage.cs` uses `RequireRole(Superuser)`, `PageMetadata(Name="CatalogApi")` and transient reuse. Both are registered PageView routes, with supported attributes supplying their effective policy. The obsolete StaffCatalogPage was removed. Historical StaffCatalogPanel qualification compatibility code remains compiled but is not materialized or connected to a production route. It does not expose a price/allocation bypass.

Allocation contains all16 physical Spring positions in one touch-scroll column and the25-door A1–E5 Locker selector. Each selection has a local product/price/capacity draft, explicit Salvar/Cancelar and missing-field feedback. Locker capacity remains fixed1/read-only. A position stores one product, with its own fixed price. The same product was allocated to S2 at50 and S3 at65. Removing the empty S3 product preserved65, and its replacement also retained65. Saving allocation adds zero units. The preserved Stock route handles replenishment and individual Locker exemplar identity. Its retired allocation UI/service/MCP entrypoints cannot bypass the new boundary. Catalog→Stock retains the selected physical position; the old Stock→Catalog shortcut remains absent.

The service validates persisted Administrator/Superuser authorization, the configured board/kind and Spring0..15/Locker0..24 address bounds, expected slot identity/revision, compatible approved product, price/capacity and existing holds/Busy/Unknown/diagnostic eligibility. Replacement/removal cannot discard stock, exemplar or placement. Removal-price retention is enforced inside the service, including contradictory callers; the direct contradictory-price refusal is source-reviewed, while actual UI removal preserving65 is exercised. Pure price changes can retain stock under the existing eligibility guards. No new stock-removal or settlement policy was added.

Only Superuser sees the Acessar API block. The API page searches/selects live items, imports multiple selections and explicitly invokes existing approval per item, reporting separate outcomes. Imported products begin with zero stock and legacy Product.PriceCredits0. Approval is distinguished from physical profile compatibility; spells are not mapped to a new stock profile, and monster/Spring restrictions remain authoritative. Service discovery/import/download checks persisted Superuser authorization before network/write; denied Common/Operator/Administrator tests produced zero outbound requests and zero commits. Import media, provenance, pt-BR/query-language and Accept headers reuse the existing integration path. Integrations.dll is byte-identical to16b. Multi-item success is exercised; partial outbound/import failure outcomes are implemented/source-reviewed, not fault-injected in this wave.

Panels fence asynchronous publication by current route/session/lifetime; their drafts retain the original expected revision until explicit review, cancel or successful Save. Rerender/leaving closes combos and disposes the outgoing panel. No hidden preloaded area forms or global Viewbox were added. API→Back uses actual framework history and recorded `IsBackNavigation=true`. Existing Home/Spring/Locker reuse/load and Idle300-second attributes were checked in the effective final descriptors. Timings remain Spring/error5000ms, Locker7500ms and InputOnly Idle300000ms.

## Current-fresh feature protocol

The implementation is documented in `contracts/current-fresh-position-offers.md`; the initial proposal and exact corrections remain in evidence. Immutable base AccessV2/SqlV2 and existing upgrade resources match accepted16b hashes. No legacy version/migration maintenance was investigated, executed or changed.

Separate local/SQL offer and feature-marker tables use known extended schema digests, exact feature metadata validation and the existing paired configuration binding. Explicit SQL preparation happens before local activation; ordinary app credentials receive no DDL permission. Local activation atomically backfills offers, bumps slot revisions, records marker/audit/operation/events and changes the digest. Exact empty partial local DDL may resume; unknown or nonempty partial state fails closed. Repeated ready/ensure checks do not create feature writes. Already activated local opens perform zero mandatory remote readiness queries. Online projection validates remote extended digest/layout before replay, and offer/slot projection and receipt share the existing atomic stream transaction.

For the only new QA fixture, activation initialized one75-credit offer and changed S1 revision once, preserving the already admitted50-credit purchase/hold and all original business values. Frozen16b public OpenAsync rejected the extended local hash and its public sink returned Conflict/IncompatibleRemoteSchema without projecting the already-receipted batch. These are bounded public consumer boundary tests on new data, not a legacy app/migration campaign.

Known activated digests are Access `0ba28b00cde1ab949348cf419532cf2f3b0b1f41b1eefc5da980b0b97095c11e` and SQL `9f1fa457982d517a85b28342e512bbb731f7569837791b23ce7bda9fcbc8f274`.

## Executed evidence and exact effects

The sole activated QA data directory is `work/fresh-demo/functional-position-offer17-20261128-01`, Terminal `DMP-FRESH-b86e2056eaa24aa8`, SQL database `DungeonMarketplace_FreshDemo_b86e2056eaa24aa8`. Credential inputs remain CurrentUser DPAPI references and are omitted from reports/RPC. Shared SQL stayed running; its endpoint was not changed.

The prefeature setup ran once through frozen16b public consumer APIs with real ACE/SQL and explicitly substituted catalog/Unknown-board behavior. It created the existing three staff seeds at zero credits, one Common customer with one fixed1000 welcome, one synthetic product, its approval, global price50, one S1 allocation/+1 replenishment and one Unknown admission/hold50. One authorized setup price edit then changed current global product price to75. Before activation the **posted balance was1000, held50, available950, with no Charge**. The initial provider plan's shorthand “posted0” meant no debit and is superseded by this precise statement. The same initial plan's later one×55 purchase was superseded by the coordinator's explicit three×50 budget; only three×50 was executed.

The current17 service supplement passed36 checks, including bounds, persisted role guards, stale/held/Unknown refusal, retired allocation/global-price refusal and zero denied outbound/commit counts. One persisted synthetic witness and one D10 Fulfilled disposition charged the original50 despite current offer75. Replaying the same resolution did not reapply its effect or dispatch a board. The separate stale-quote supplement passed21 checks: quote150 at3×50; authorized stocked-position50→55; stale quote rejection before admission/board send; fresh165; explicit55→50 restore; unchanged wallet/stock/purchase counts.

Actual SDK MCP then performed two selected live equipment imports with two approval outcomes; five allocation saves (S2, S3, S3 removal, S3 replacement, A1); one S2+3 replenishment and one A1 exemplar entry. Missing fields/cancel/stale and stocked-removal refusal were exercised without replaying successful writes. The actual public3×50 confirmation displayed150 and was canceled before the offline phase. The S1 synthetic offer remained75; imported Bagpipes' global price stayed0 while S2's physical offer was50.

Exactly one actual public offline purchase was confirmed through MCP: purchase `c8656ca3-633b-4005-be71-9825e991f404`, operation `76d045ea-baf2-4bfa-ad52-c763ca2fefdc`, three S2 units at50, total150. It used the existing Superuser+development client-unavailability control as an explicit substitution; SQL stayed online. The verified release emulator SHA256 was `6B84A438463833AD76438AC0F63C675B8F6F2945AD9DA16C8B64E922638C5477`. Serial evidence contains exactly three distinct attempt-bound TX and three matching `OK` ACKs for `LIGHT[1] 0x00FF00FF true 5000;`, off the Dispatcher, with inter-TX gaps5.0886548 and5.077204 seconds. These establish sends/ACKs/timing, not a new native LED On/Off observation. Persisted unit indices1,2,3 each retain original price50 and Fulfilled/ContractAck disposition.

The app closed offline with local pending events; the retained activated data reopened, still requiring zero remote readiness queries, and the normal client reconnect/sync actions drained the same events to exact SQL receipts without duplicate stock/debits. A separate final service supplement passed16 checks, reusing the **persisted original purchase operation, quote, revisions, reason and quantity**. It returned the original150 purchase with zero board commands, zero new outbox events, zero ledger/stock/purchase change. No new operation was manufactured to replay that sale.

| Closed stage | Local events | SQL receipts | Purchases | Ledger rows/sum | Stock movements |
| --- | ---: | ---: | ---: | --- | ---: |
| Base before activation | 20 | 20 | 1 | 1 /1000 | 1 |
| Activation before first17 sync | 22 | 20 | 1 | 1 /1000 | 1 |
| D10 original50 resolved | 27 | 27 | 1 | 2 /950 | 2 |
| Initial native preview | 28 | 28 | 1 | 2 /950 | 2 |
| UI import/allocation/restock | 40 | 40 | 1 | 2 /950 | 4 |
| Price50→55→50 supplement | 43 | 43 | 1 | 2 /950 | 4 |
| Sole offline purchase closed | 67 | 43 | 2 | 5 /800 | 7 |
| Reopen/reconnect closed | 70 | 70 | 2 | 5 /800 | 7 |
| Same-operation replay supplement | 71 | 71 | 2 | 5 /800 | 7 |
| Final artifact read-only session | 72 | 72 | 2 | 5 /800 | 7 |

Ordinary recoveries/previous development fault controls explain lifecycle events separately from the explicit business effects. The last session adds exactly one ConservativeReuseDeadline event, with all27 selected business/schema/offer sets equal to its closed71 baseline. Final44 artifact/preservation/runtime checks passed, including all72 exact six-field event/receipt tuples bound to the terminal, three protected hashes, no leftover lease, normal exit0, zero provider/worker/scroll watchers and exclusive Access/writer-lock availability. No financial/stock effects were added in the final read-only session.

The completed final actual SDK resume contains32/32 expected checks and25 discovered tools. It proves visitor visible-disabled System, Operator guards, Admin Allocation/API restriction, SU API child/actual Back, all16 positions/S16, hidden vertical/disabled horizontal scrolling to993px, blank Save with zero service submissions, local99→Cancel50, position-aware Stock context, retired Stock allocation refusal, effective attributes and complete bounded account/history/inventory reads. Earlier visitor/auth success calls remain in preceding checkpoints. Ten read-only evaluation questions/verified gold answers are supplied against saved final tool data; this is a self-check, not a blind external LLM score.

## Failures preserved and corrected

| Evidence | Classification and outcome |
| --- | --- |
| `legacy-setup01.json` | Fixture harness supplied an email rejected by the frozen16b validator. Registration was not admitted. SELECT proved exactly3 seeds/41 empty positions and no customer/ledger/product/stock/purchase/hold before same-ID bounded resume. No reseed/grant/setup replay. |
| `activation01.json` | Genuine new validator bug: ACE INTEGER is OLE DB type3/precision10, not expected2. SQL preparation had committed; both local feature tables were exact and empty under the base hash, with no marker/offer/event. Candidate02 corrected only metadata validation; activation resumed once without repair/reset/base-DDL changes. |
| `old-consumer-fence01.json` | Harness expected the wrong sink status. Actual Conflict/IncompatibleRemoteSchema was already safe refusal. Corrected expectation passed in fence02; original evidence retained. |
| `broad01/06-s2-replenish-once-transcript.json` | After acknowledged successful replenishment, an old allocation draft was stale and blocked removal before service submission. The harness expected one submission. The writes were not repeated; explicit review/fresh session then exercised actual stocked-removal service refusal. |
| Preview/broad RouteDenied or unavailable actions after300s | Actual InputOnly Idle/session expiry, recorded by snapshot. Normal reauthentication resumed; no synthetic input/timeout weakening. |
| Current probe initial compilation log | Helper local-name collision; fixed and republished before running that supplement. No affected financial command ran on the failed build. |
| `final-readonly01/01-final-transcript.json` | Harness asserted nonexistent Shell.SystemEnabled; actual snapshot exposes Menu.FooterEnabled=false/visible=true. Corrected saved expectation; no product change. |
| `final-readonly01/02-resume-transcript.json` | Harness used nonexistent market_guard; actual discovered tool is market_route_guard. Protocol rejected before execution. Corrected from schema, same live state; final resumed32 calls passed and closed normally. |

All failed attempts, their source/publication identities, partial-state snapshots and original operation IDs remain in the packet. Original candidate01/frozen16b artifacts are not relabeled as final acceptance.

## Native evidence and remaining acceptance

Owner native originals were captured through documented Computer Use for visuals only, after MCP arranged state. They are1080×1872, with the normally maximized main on the monitor containing the requested physical restore point(2700,-200). No activation/resize or image editing was used to manufacture the frames. The coordinator reviewed/approved the visual direction of Admin Allocation, SU Allocation/API and Locker. Actual original byte copies and metadata hashes are under `evidence/owner17/preview01/native`, `broad01/native` and `offline01/native`.

Useful originals include `administrator-allocation-original-0.jpg`, `superuser-api-search-original-0.jpg` (237 real results), `api-two-selected-original-0.jpg`, `api-two-import-outcomes-original-0.jpg`, `locker-a1-priced80-zero-stock-original-0.jpg`, the canceled150 confirmation, and the account after the sole offline purchase. `spring-s2-priced50-stock3-original-0.jpg` is explicitly a stale removal draft, not a clean final selected-product state. Preview and broad originals bind the same candidate02 app bytes; final17 itself awaits the judge's native frames.

The judge's minimum planned validation adds **zero financial and zero stock writes**: own profile/routes/effective attributes/history Back; local drafts/cancel/S16/price reads; read-only live API discovery; actual A1 quote80 open/cancel with verified release anchor; final data/key/receipt checks and native Allocation/API/Locker captures. Owner one-time business/setup evidence is reused with its dependency limits. Physical touch, real-board actuation, native Spring LED state, repeated all-channel diagnostic/historical campaigns, malformed-layout fault injection and partial live API failure are not newly qualified here. Catalog artwork redesign and old-installation maintenance remain deferred/excluded.

Root received the explicit sole runtime/source freeze release. The owner is now restricted to report/evidence/seal work. Normal prepared activation, final user publication and origin-chat reporting remain the coordinator's later actions after the independent verdict.
