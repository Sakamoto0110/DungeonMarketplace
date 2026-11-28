# Delivery 16 — Inline stock preparation and contextual Save/Cancel

Status: **owner qualification complete; frozen for independent final-artifact review**. Root has transferred exclusive runtime ownership to the judge. This owner report is not the independent acceptance verdict. Accepted delivery 15b and all older rejected/intermediate publications remain preserved.

## Resulting behavior

The latest user instruction supersedes the initial all-position restock list. The Spring replenishment view now contains only positions with an allocated product, including allocated positions at zero stock. Empty/unallocated physical positions remain available through the compact **Alocar Spring** path for Administrator/Superuser, bounded to the same 16 physical channels and existing eligibility rules. Operator has no hidden selection path to unallocated restock rows. Locker retains its A1–E5 grid and individual exemplar fields.

Spring rows form one vertical touch-scroll composition. Each row has equal 44px round controls: muted dark red minus, muted dark green plus, cream symbols centered inside, with local hover/pressed/focus/disabled styling. Quantity begins at 0. Minus only reduces that row's preparation and never removes stored stock; plus stops at actual free capacity and respects existing enabled/allocation/held/busy/Unknown rules. The numeric replenishment textbox, large Add-units section, numbered Catalog tutorial and Stock-to-Catalog shortcut were removed. The reverse shortcut has no hidden MCP alias. Catalog-to-Stock preserves the selected product and physical position through the existing navigation callback.

**Salvar** performs one explicit replenishment for the row. **Cancelar** discards only that physical-position/product pending quantity, optional note and Locker-entry fields, without a movement or loss of other-position drafts. It cannot undo a committed entry or erase an uncertain admitted operation. During admission the controls are blocked; a lost write reply retains the operation/draft for review, with no blind retry. An acknowledged success followed by readback failure remains an acknowledged commit rather than being relabeled as an unknown write.

**Adicionar observação** opens an actual NekoLib prompt, prefilled for review. Its positive action is **Usar observação**; using/canceling a note or refreshing stock never records a movement. The editor and card are bounded to the current viewport with hidden vertical scrolling and reachable actions. The optional note allowance is 128 characters, leaving room for the automatically generated position/product/count audit context within the existing total 256-character service reason limit. An over-limit typed test is rejected without truncating the existing text. Individual Locker traits remain separate from movement notes.

Drafts remain session-owned DTOs keyed by physical position and product. Real callbacks capture the clicked row, current session and render/lifetime generation. Before Save, the controller re-reads the authoritative revision; the existing service still enforces persisted actor authorization, idempotency, capacity and expected revision atomically. A genuine refresh defect found during qualification was corrected: an unchanged empty position keeps the current eligible product choice and latest capacity field instead of resetting them to stored null/default values. Actual assignment changes and occupied/operator positions continue to use authoritative assignment rules.

The existing account registration was already `DialogViewBase` opened by `NavigationService.ShowDialogAsync<StaffAccountDialog>` and was reused without visual redesign. Only guarded nonblocking MCP open/cancel/redacted field reads were added; the pending dialog task remains observed, without holding the serialized bridge gate while awaiting a human result. Default/editable 1000 credits, role ceilings, identity rules and service authority are unchanged. No account was created by this delivery's qualification.

Supervision uses a page-local responsive action column. Operator, Administrator and Superuser showed respectively 4/5/8 allowed buttons, all 708×64 in the actual maximized terminal, with horizontally/vertically centered readable labels; help and conditional actions share those dimensions. The shared app-local ComboBox/ComboBoxItem theme covers collapsed/open/selected/hover/focus/disabled colors without native white/blue content. Popups keep vertical scrolling with hidden bars and a Disabled horizontal axis, and close on stock rerender/deactivation. The template retains the documented WPF parts and normal selection behavior. [Microsoft's ComboBox template contract](https://learn.microsoft.com/en-us/dotnet/desktop/wpf/controls/combobox-styles-and-templates).

## Actual verification and limits

All functional actions used the real official SDK MCP tools/list and tools/call path, actual WPF dispatcher/controllers/navigation and real ACE/SQL services. Computer Use was limited to original visual captures and one foreground visual placement; it did not click/type/scroll through functional workflows. No UIA/eval/SQL/role-assignment tool was added.

| Evidence group | Observed result |
|---|---|
| Release solution build after filter/theme | PASS, 0 warnings/errors, 6.70 s; final09 publication also compiled and ran |
| Complete final09 f5 read-only context/profile/modal/protocol/query/close lane | PASS 40/40 MCP calls |
| Exact final16 application and final tools on retained e313 overflow data | PASS 12/12 MCP calls; all 16 allocated rows; actual S16 selected, scrolled into viewport, local quantity canceled with no write |
| Candidate06 original stock lane | Actual S1+1 Save and A1 one-exemplar Save succeeded once; subsequent same-correlation replays returned redacted completion markers; new Save with no draft/occupied Locker and Cancel-after-commit were unavailable |
| Deliberate stale-view admission regression | The same live panel/session's genuine pre-Save S1 snapshot was installed once through the fixed qualification action. Actual Save returned QuoteChanged before a second service submission; refresh restored the real view, and Cancel removed only the pending draft |
| Note/cancel/refresh/position/mode/limits | Actual 128-character multiline note and 129-character rejection; prefill/edit/cancel, cross-position drafts, zero/capacity/busy/held/Unknown guards, missing name/product/capacity feedback and real refresh with no movement |
| Existing account modal | Administrator 3/Superuser 4 allowed role choices,44px targets, default 1000, actual NekoLib surface, modal chrome blocking, normal cancel, account total unchanged |
| Supervision geometry | PASS for all three staff profiles on final09; actual708×64 equal dimensions and centered labels, with final09 Administrator native original |
| Provider/data reconciliation | PASS 88 file-only assertions over preserved SELECT-only ACE/SQL exports; exact declared effects, operator/reasons/exemplar, preserved business records and exact receipts |
| Read-only answer key |10/10 answers reconciled from three actual complete MCP query replies, 22 discovered tools; independent stationary questions over the sealed snapshot, not a blind external LLM benchmark |

Across all preserved intermediate/final runs there are 27 MCP transcripts, 239 calls, 236 passing calls and 3 retained failures. These totals count actual tool calls, not unique business cases or a blanket demo acceptance gate. The final09/final16 required read-only lanes pass completely. `evidence/qualification-summary.json` records every run, exact failed IDs and native originals.

The three retained failures are separated honestly:

- `functional01/08-...`: the harness assumed an Operator session still existed after actual five-minute Idle cleanup. RouteDenied on IdlePage was correct; normal reauthentication preceded the next run, without token/role spoofing.
- `functional01/08b-...`: real empty-position product/capacity draft loss on refresh, corrected and verified on08 and final09 without an allocation submission.
- `functional02/01b-...`: allocation was observed closed/address0 after the initial occluded visual/foreground sequence, with unchanged PID/session generation/navigation. The cause is unestablished. The first image did not visibly show an open list and receives no native-open pass. Explicit foreground placement plus actual MCP restore/reopen produced the real related popup originals; the product popup also passed visually.

An invalid solution-level RID command failed before compilation, and an intermediate local-name compiler error was corrected; both logs are retained. Prior previews with older captions or unallocated rows are explicitly superseded by the later user steering and do not stand in for the latest visual requirements.

The stale-view test is an explicitly labeled substitution of a genuinely captured old UI view, not a real concurrent external actor. No lost-write or commit-ack/readback-failure fault was injected; those distinctions received bounded source review. Physical touch/PCB behavior, new hardware actuation, a full historical campaign and old-installation migration maintenance were not run. The allocated-zero Spring rule is implemented by the non-null product predicate; the two reused live fixtures did not provide a zero-stock Spring visual case, so no synthetic authoritative row was fabricated for it. Existing timings remain Spring/error5000 ms, Locker7500 ms, Idle 300 s InputOnly and normal sync 120 s.

## Declared data effects and retained fixtures

No setup, initialization, grant, purchase, refund, price change or hardware command was replayed. Core, Persistence and Integrations remain byte-identical to accepted15b. The two owner business writes occurred on candidate06; subsequent changes were consumer presentation/navigation qualification work. Later08/09 and exact-final16 reopens were read-only apart from the application's existing declared startup deadline recovery and ordinary synchronization.

| Retained fixture, closed owner baseline | Accounts | Ledger entries/sum | Stock movements | Local events/exact SQL receipts |
|---|---:|---:|---:|---:|
| f5b8 history fixture |6 |7 /966 |9 (exactly2 new owner replenishments) |102 /102 |
| e313 full Spring/Accounts fixture |213 |4 /3037 |16 (unchanged) |342 /342 (unchanged) |

The f5 before-Save converged baseline was 96 events/receipts and 7 movements. S1 changed 1→2 of 5; A1 changed 0→1 with one new exemplar. After the two saves the exact receipt count was 98 and movements 9. Later two read-only application reopens produced only four existing `ConservativeReuseDeadline` events and two system Recover audits for S2/S3, reaching 102. Including the earlier preview/reopen, the complete owner task moves f5 from 92→102 events: eight normal conservative deadline events and the two intended stock events. No ledger, hold, purchase, unit, attempt, resolution or product record changed.

Both new movement rows use the persisted Operator `neko-op`, Delta 1, the actual product of the selected position, a unique durable operation/effect key and the exact optional note plus automatic context; SQL movement rows and audit actors/reasons match:

| Position | Movement ID | Operation ID |
|---|---|---|
| S1 |`6b029036-2ab0-4f0f-970f-da42b88a324c` |`14a53aca-a00e-46ad-8aa2-49fd444ad813` |
| A1 |`c8312110-2d10-4a5f-84dd-6b64496f495a` |`82aa5fef-1862-44ca-93b6-046c111ec92f` |

A1's new exemplar is `7f6df81c-b303-482d-aa05-5e8f9cca4e86`, named `Grik • reposição16`, with its distinct individual identity trait preserved. Other empty Locker positions were left untouched by the owner.

These are selected exported columns/records, not whole-database byte identity or a claim about unrelated installations. All six protected DPAPI files across the two fixtures match accepted15b. After normal close, both Access files and writer locks were exclusively readable, no `.laccdb` sidecar or bridge capability lease remained, and application workers/provider sessions/ScrollChrome registrations were 0. The shared SQL Server was not stopped. The original prepared installation was not opened by the owner.

## Exact reviewable artifact

- Application: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-16\DungeonMarketplace.Desktop.exe`.
- Frozen tools: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-tools-20261128-16-final`.
- Source: 220 files, 156 authored C# files, five added files and sixteen changed files relative to accepted15b; no removed consumer input. The stock control is physically split into selection, Spring rows, allocation and commit responsibilities; the note prompt and shared combo style have their own files. Catalog's only change is a guarded wrapper around its existing local combo callback for the preserved navigation regression.
- Publication: 76 files; only Desktop DLL differs from15b. Tools: 66 files, SDK 2.4 kept tools-only. NekoLib 1.4 and .NET 9 Windows x64 are unchanged. No global Codex configuration, HTTP endpoint or production Inspection surface was installed.

| Binding | SHA256 |
|---|---|
| Desktop DLL |`0599E770E3FFBD98AAD8C21DEA28915A975A5BF408B558CEA869DD7589826EDC` |
| Source manifest |`09A6F3E7E8EF8F21D2EDDFB2A58C43B155AD30A19E24134E3007C2C982325D2D` |
| Application manifest |`95A2A860FF7037C7F3210B5969E5A1586116B72C42C1D01126978EEA41D6BB94` |
| Tools manifest |`530885C1FD7DC054FBC022A62BA0E110A95351181A56D67BDCDD2A239D22C6FE` |
| Source ZIP |`A37DC6CD37D23884C9E3D9EDD1414B73FD4F2AC5F81B36B2625EF93C784CBAEA` |

`tested-publication-binding.json` ties final09 and exact final16 actual MCP execution to the same four loaded consumer SHA256/MVID identities. `runtime-handoff.json` records the closed baselines, keys, cleanup and product-scoped CIM0 before transfer. Evidence was copied/sealed only after that freeze. Native originals are unmodified and retain metadata:1080×1872 capture on the monitor containing physical restore anchor(2700,-200), normally maximized.

The final16 S16 original is `evidence/e313-readonly01/native/operator-s16-visible-final16.jpg` (SHA256 `56BDADB86D8BDDF57CA5760283ECF4801F492D62259E07292318430C22E01E65`). Final09 Administrator Supervision is `evidence/functional03/native/administrator-supervision-final09.jpg` (SHA256 `81AB9B4D49428F3354EE6CE424F03AF9A00E0268C8E5BD0E81C39BD5E0C0BD87`). Actual open dark position/product popup originals and earlier superseded previews are indexed separately in the summary.

## Independent handoff

All product/source/build/provider/app/Host/MCP client/server/emulator ownership has been released. Only owner report/evaluation/evidence sealing continues. Root controls the judge's runtime; any additional judge setup or minimal stock action must be declared separately and must never replay the two owner Save operations. The judge should use the exact frozen app/tools, actual MCP for functional state arrangement, Computer Use for visual checks, and the retained fixtures without initialization. Final acceptance, any further native limitations and the eventual user publication belong to that independent report and coordinator disposition.
