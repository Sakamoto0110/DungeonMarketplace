# Delivery 14 — System dropdown, accounts and hidden scrollbars

Status: implementation frozen for independent review. Owner validation passed in the scopes below. **Final native WPF acceptance has not run yet.** Earlier native preview01 is evidence about that preview, not acceptance of this final artifact. Accepted delivery12 and partial, unaccepted delivery13 remain preserved separately.

## Delivered artifact and source

- Repository: `C:\Users\Nekovih\dev\DungeonMarketplace`.
- Executable: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261127-14\DungeonMarketplace.Desktop.exe`.
- Main assembly SHA256: `57A389AECB3FA141D1D0EB1C6D152A79F068002ABF01168C9E90DF2631D71F0E`.
- Core SHA256: `CE7A16C833E8022FEE9A4834A89A05966EF4BAF2B0BCCFFEB117D970378A3496`.
- Persistence SHA256: `1797250E1C28EC718D5308BCAE75BCFB7A67D9870CE64CFE9010FF959197204F`.
- Source: 196 manifest inputs, including 138 authored C# files; publication: 76 files. Delta from13: 9 added, 17 changed and 2 removed inputs. All actual paths and hashes are in the manifests and `source-delta-from13.json`.

`reviewed-source.zip` contains each selected input under its real project path. `source-tree.txt` lists authored source/project paths. The final publication is an exact byte copy of the **same 76-file test09 publication that passed the 64-step WPF campaign**, not a later recompile. `tested-publication-binding.json` binds every file. The final artifact then passed a separate, read-only, normal reopen. Source frozen after that run differs only in the normal launcher's default14 path, narrow contract documentation and the SELECT-only FunctionalProbe export extension; none is a change to the 76 published files. The probe is not included in the application publication.

The final solution build, recorded in `evidence/build-wpf-ui-finalcandidate.log`, completed with zero warnings/errors. Later SELECT-only FunctionalProbe build also completed with zero warnings/errors. WPF remains net9.0-windows/win-x64 and the existing exact NekoLib1.4.0 packages remain unchanged. No new artwork, global Viewbox or upstream library source was used.

## Behavior and implementation

### System entry and route lifecycle

`Views/Staff/Navigation/MainWindow.SystemMenu.cs` implements a 292px amber dropdown in the shell, directly above the footer Sistema button, with consistent 44px rows. Opening it leaves the current public page current; it does not instantiate an area or navigate to an empty menu page. Obsolete `StaffPage.cs` and its delivery13-only navigation campaign were removed from live source, while their frozen13 archive is intact.

| Session | Footer Sistema | Destinations |
|---|---|---|
| Visitor / Common | Visible, disabled | None |
| Operator | Enabled | Estoque, Sincronização, Retiradas incertas, Supervisão |
| Administrator / Superuser | Enabled | Those four plus Catálogo and Contas e créditos |

Each of the six areas remains a real registered `PageView`, with its own title/content and existing role guard. Help and the existing Superuser emulator diagnostic route remain reachable through the same operational destinations; development-only synthetic qualification retains its additional deployment gate. There are no hidden/preloaded area forms in the dropdown. The duplicated top signout remains removed; footer signout remains available.

Selection, outside mouse/touch, Escape, deactivation, modal entry, logout and Idle dismiss the menu. Focus cycles within the open menu. Each opening gets an epoch, so a handler captured from a retired opening cannot navigate. Session/workspace generations fence stale menu, account and area callbacks. Logout and Idle clear the origin/workspace state; page disposal cancels account requests and detaches local handlers.

Chosen Back semantics: normal Back from a staff area returns to the last public page (Home, Spring, Locker or Minha conta) and reopens the anchored dropdown. Catalog↔Stock remains a contextual navigation inside the staff flow and uses existing session-owned product/position/draft state. Returning to public Spring/Locker uses a small generation-bound scalar state captured on entry, including selection, quantity and scroll position; it explicitly restores through forward `NavigationArgs`, **not** framework `GoBack`/`IsBackNavigation`. This works when a WeakSingleton page has been collected/disposed and recreated. No credentials or navigation-history controls are retained. No phantom menu/history oscillation is introduced.

Attribute-first configuration from13 is preserved: `RequireRole` guards and transient reuse on staff routes; Idle metadata/StrongSingleton/`PageTimeout(300)`; Home StrongSingleton; Spring WeakSingleton plus LoadBeforeShow; Locker WeakSingleton plus LoadInBackground. Registration remains shell-owned. No unsupported attributes or DSL overrides that negate these attributes were added. The effective registry assertion in the final WPF campaign confirms no StaffPage/menu registration.

### Accounts and authorized registration

`Views/Staff/Accounts/StaffAccountsPanel.cs` initially browses registered accounts across all roles, showing personal name, unique username, role and status, with search. The visible list is continuous: no Anterior/Próxima UI. The service uses stable, bounded internal batches and a total count, rather than truncating to50/200. UI batches deduplicate by account ID, preserve ordering, and reject older search/load publications using a query epoch and lifetime gate. Virtualization and pixel scrolling remain enabled.

`StaffAccountDialog.cs` uses the existing dim modal style. Role choices are local amber radio tiles with 44px minimum touch height; account/credit selection avoids white native controls. Staff areas are top-aligned locally without changing public Home composition. Credit entries show localized date/type/signed credits (including Boas-vindas and Crédito inicial), while retaining the original `CreditEntrySnapshot` for refund references; raw effect keys are not the primary label.

The new `IIdentityService.CreateAccountAsync` transaction in `Persistence/Administration/Marketplace.Accounts.cs` is separate from public signup. It reauthenticates the persisted actor before hashing and again inside the write. Administrator can create Common/Operator/Administrator; Superuser can also create Superuser. Anonymous/Common/Operator and invalid target roles reject. Existing-account role edits, password resets and staff resets were not added. Existing credit adjustment/refund target policies remain unchanged.

Manual initial credits default to **1,000 for every allowed target role**, are editable including zero, and validate as a nonnegative Int64 without an arbitrary cap. Empty/invalid input receives explicit feedback before mutation. Positive values create one separate actor-audited `InitialCredit`; zero creates no ledger entry. Account, optional credit, audit and outbox commit atomically under an actor/payload HMAC-bound idempotency key; a matching replay returns the original account with no repeat grant, while conflicting payload rejects. Creating another account preserves the staff actor's session.

Public signup still creates Common with exactly one fixed Welcome1,000 effect. Existing staff seeds remain zero and are not overwritten. `DurableValidation` keeps the Welcome invariant and separately validates InitialCredit. Account passwords are salted/adaptively hashed locally, email/index material remains protected, and the new request type uses JsonIgnore/redacted ToString for email/password. SQL account/event projections contain neither verifiers nor plaintext email. The narrow contract update records this policy without authorizing existing-account maintenance.

### Hidden scrollbars

`Presentation/Controls/ScrollChrome.cs` applies the policy to actual owned WPF presentation roots, including template-generated/popup viewers. It hides Auto/Visible axes while preserving existing Disabled axes and bindings. There are no implicit style setters that enable formerly disabled axes. In particular Spring retains horizontal Disabled and only its channel list scrolls; its summary/quantity/total/button remain pinned.

Generated DataGrid viewers did not all enroll through a class Loaded handler. The final implementation coalesces scans on actual layout activity, enrolls instance lifecycle handlers, observes relevant dependency-property changes, and prunes unloaded/disconnected viewers. It does not run a perpetual polling timer. Reentrancy is guarded, bindings remain attached, and shutdown removes subscriptions/queued work. Final actual viewer evidence records owned/current/Loaded/Visible, Watching=true, both allowed axes Hidden, computed bars Collapsed, no visible ScrollBar, positive pixel scroll range/offset8888 and binding preservation. Shutdown records zero ScrollChrome registrations, providers and workers. Native wheel/touch/keyboard input and final visual reachability remain judge checks.

## Validation scopes and results

These are separate scopes; their counts must not be merged into one product acceptance number.

| Evidence | Result | Dependencies / limitation |
|---|---|---|
| `core/results.json`, B02-WELCOME | PASS, 2,459ms | Real ACE16x64/dedicated SQL; public Welcome1,000 once, unique identity, privacy, SQL receipts7 |
| Same, B03-ACCOUNT-CREATE | PASS, 4,504ms | Real ACE/SQL; persisted authority matrix, all target roles, invalid role, duplicates, concurrent/idempotent replay, conflicting payload, initial0/default1,000/37/42/Int64Max, atomic rollback, actor retention, reopen/login, privacy and SQL projection |
| `evidence/owner-ui14-run04/scenario-results.json` | PASS64/64, 6,610ms | Normal DevelopmentTools=false WPF, real ACE/dedicatedSQL; input is **programmatic WPF commands/events**, not native Computer Use |
| `evidence/owner-reopen14-final/scenario-results.json` | PASS7/7, 515ms | Exact final14 normal reopen, existing three new username logins/roles/balances, total212, internal offset200 returns12, no mutations/hardware |
| `expected-ui-effects-and-sql.json` | PASS27/27 | SELECT-only before/after business projection reconciliation; expected effects below and exact250 SQL receipts |
| Preview01 native images | Earlier preview only | Judge/root accepted dropdown direction; requested role touch/theme/top-alignment corrections were implemented afterward; final native acceptance pending |

`core-case-source-artifact-binding.json` binds the retained Core test assembly, Core/Persistence/Integrations DLLs, test result and corresponding source identities at freeze. These hashes were captured at freeze, **not retrospectively claimed to have been recorded at original test start**. Sole-writer continuity held with no Core/Persistence/test edits after the passing cases; final application Core/Persistence/Integrations hashes match those retained test dependencies exactly.

The 64-step WPF campaign covers visitor/customer disabled footer, Operator4/Admin6/Super6 dropdown/routes, each area Back→public+dropdown, retired menu handler rejection, all209 initial accounts/all roles, continuous reach beyond200, absence of pager, actual hidden viewer geometry/binding/lifecycle, delayed search publication rejection, WeakSpring recreation with S12/quantity2/offset130 preserved, Spring pinned summary and horizontal Disabled, signout clearing context, modal missing-credit feedback and actual44px role choices, three normal dialog creates, no hardware and SQL convergence. The search race uses a marked readonly publication gate around real service reads; it is a controlled ordering substitute. Other business services/providers in that run are real. No native input or motor/lock actuation is claimed.

## Fixture setup, expected changes and persistence

Own disposable fixture: `work/fresh-demo/functional-popup-accounts-20261128-01`; Terminal `DMP-FRESH-e31343fff38a4271`; SQL `DungeonMarketplace_FreshDemo_e31343fff38a4271`. It uses new ACE/SQL data, distinct from the owner's prepared installation. Existing keys/databases were not reset or migrated.

One-time setup created the three normal staff seeds, one public `popup-customer` with one Welcome1,000, and205 zero-credit manual accounts with repeated personal names/all roles for a209-row browse baseline. It imported one actual public-catalog-adapter product, approved it at23 credits, and prepared16 Spring channels with capacity5/on-hand3 (48 units/16 movements) solely to test list scrolling; no purchase/actuation occurred. Setup effects precede the converged external baseline and are not counted as navigation changes.

The full WPF run then created only these authorized, explicit fixture effects:

| Username | Target role | Initial credits | Actor | New ledger entries / outbox events |
|---|---|---:|---|---|
| popup-created-default | Operator | 1,000, untouched default | Administrator | 1 / 2 |
| popup-created-zero | Common | 0, explicit | Administrator | 0 / 1 |
| popup-created-super | Superuser | 37, explicit | Superuser | 1 / 2 |

Accounts209→212; ledger1→3 (old Welcome plus two InitialCredit entries). Each created account has one CreateAccount audit, correct persisted actor/role and a single transaction for its account/optional credit events. All prior exported account/ledger columns remain unchanged. Nine selected stock/catalog/purchase/hold/unit/attempt/movement/resolution/exemplar sets are equal. All250 local outbox events are delivered and have SQL inbox receipts with matching event IDs, transaction IDs, streams/versions, types and payload hashes. Remote account/ledger/audit selected identities agree. This is comparison of selected exported columns, **not byte equality of entire databases or ephemeral sessions**.

The original export omitted local Ledger.ActorId. Both the original before/after snapshots and the first insufficient supplement are preserved. The corrected SELECT-only **x64** supplement02 adds ActorId; the original export columns remain the baseline for the old Welcome row. The earlier reconciliation failure was a missing projection field, not evidence of a business mutation. The successful reconciliation identifies the exact snapshot hashes.

Final readonly reopen reused the same data and confirmed the three new logins/roles and balances1,000/0/37. No setup, grant or creation was replayed. Runtime handoff records exclusive readable ACE/writer lock, absent.laccdb, three protected-file hashes, normal process exit and zero project app/Host/probe/emulator processes. Shared SQL remains running. Unrelated Host outside this project was not controlled.

## Retained failed attempts and correction evidence

- First setup was cut at about18.4s because the owner mistakenly passed the generic runner's AutomaticQualificationClose flag with its18s default. It closed normally with a partial192 accounts (188 of205 browse accounts), one public Welcome, no imported stock. `owner-setup14-run01`, its launcher/cleanup and `partial-setup14-external.json` remain preserved. Resume used the same fixture, reused the188 existing accounts/one Welcome and created only17 missing zero-credit rows, then performed stock setup once. Resume PASS6steps/26,269ms; no reset/replayed financial grant.
- UI runs01/02 had loaded row coverage/positive offsets but insufficient loaded/current viewer instrumentation to establish the original Auto cause. They remain FAIL, not retrospectively relabeled.
- UI run03 and focused scroll01 established an actual current/owned/loaded visible vertical scrollbar and Watching=false on the generated viewer. HandledEventsToo alone had not fixed enrollment. This was a real UI policy defect, corrected by the bounded root enrollment/lifecycle implementation. Focus02 and exact final UI run04 then passed; the latter additionally records binding preservation and zero registrations after shutdown. No account creation from those failed runs occurred, and no setup/Core/financial test was repeated to inflate counts.
- The intermediate Core compile variable-shadowing error and later UI nullable warning were corrected before the final zero-warning builds. Their original logs remain in evidence.

## Independent review still required

Judge should launch exact final14 normally, DevelopmentTools off, one main window, physical anchor(2700,-200), maximize normally, and reuse retained data without Initialize/setup/full create-campaign replay. The protected credential route is in runtime-handoff; no plaintext secret is in this report. Required final native checks include footer/dropdown profile matrix, dismissal/focus/touch, six individual areas and Back semantics, Catalog↔Stock product/position continuity, operational help/emulator diagnostics reachability, all account roles/search/continuous list beyond200 with wheel/keyboard and hidden bars, final amber role/selection controls/top alignment, and menu/area captures. Emulator actuation is not needed for this navigation/accounts scope.

Old-install migration maintenance, physical motors/locks, old release promotion, existing-account role/password maintenance and broader historical campaigns are outside this delivery. Their prior evidence and unresolved status are preserved separately. Owner starts no further product runtime/build/provider activity after freeze; fixes require explicit runtime handback from root.
