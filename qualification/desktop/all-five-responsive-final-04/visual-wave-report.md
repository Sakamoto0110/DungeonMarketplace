# Combined five-screen visual wave

Date: 25 November 2026. Implementer: `fresh_demo_owner`. This is a scoped implementation/observation report for the coordinator and independent reviewer, not full Marketplace acceptance or owner approval.

## Exact frozen artifact

- Publication: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-all-five-responsive-final-04`.
- Desktop DLL SHA256: `8D702029255546179BEF658E156D5A4001FA1CD25D8F3CEECECB8E642F10E845`.
- Desktop EXE SHA256: `05D0ED9FC26EDE382F502D49C0268AB1056FD920916C8241E5F14F882189D322`.
- Release publish succeeded with zero warnings/errors. `publication-manifest.json` lists all 76 files. `source-manifest.json` lists 66 build/source/README files. `reviewed-source` contains 65 exact files; the large video is retained and verified in the exact publication instead of copied into that archive again.
- `manifest-verification.json` independently rereads live source, publication and archive after runtime closure: zero mismatches. Product source and publication are frozen for the independent review. Only this evidence packet was subsequently completed.
- WPF `net9.0-windows`, x64/win-x64; SDK 9.0.319; NekoLib 1.4.0 and matching automatic Sidecar remain unchanged. There is one primary WPF shell. No global Viewbox, ScaleTransform or whole-screen zoom is used.

## Reopen the existing new installation

Use the publication executable with `--data-dir C:\Users\Nekovih\dev\DungeonMarketplace\work\fresh-demo\installation-20261125-01`. Do not use an initialization switch. Normal startup opens Idle and its supplied video. The read-only visual-review routes additionally require `--qualification-run <new evidence directory>` and `--qualification-page home|spring|locker|login|signup`; authentication review routes supply synthetic drafts and suppress their submission.

The existing installation remains terminal `DMP-FRESH-71aba2f594d34a9f`, Access `marketplace.accdb`, CurrentUser-DPAPI files `identity.dpapi`/`fresh-demo.dpapi`, and SQL database `DungeonMarketplace_FreshDemo_71aba2f594d34a9f` on the shared `127.0.0.1:1433` instance. No provisioning, reset, seed, import, allocation, registration, credit grant, purchase or stock command was invoked in this wave. No server was stopped. All 13 final observation sessions reopened these same data.

Public-state fingerprint before/after every session is `59FE4160BBB303449D3F7BC398F0E3C863ED8F9717F1154A7600A380E5191196`. It covers stable slot stock/holds/enabled/allocation/exemplar and product identity/price, not every database table or the Access binary file. All 13 match. Review harnesses use public service reads and UI-only state changes.

## Resulting screens

Home follows reference 37 with a left-aligned hero, two vertically stacked mode cards, short closing line and anchored navigation. Spring follows reference 38 with one column of actual channels; only its channel list scrolls, while selected product, quantity, integer total and buy action remain fixed. Login/registration follow references 39/40 with responsive real-DIP modal controls, the whole underlying shell dimmed/inert, username login and four registration fields. There is no operator bypass or simulated-auth UI. `Minha conta` remains the visible account label.

Locker retains the reviewed 05 composition and adds the owner's requested small cell-height increase (30 DIP over five rows, approximately 6 DIP per row). The actual portrait, category, Grik name, exemplar/compartment identity, contextual HP/availability, six labeled Portuguese attribute cells and honest persisted demonstration trait replace the loose-number appearance. Grid, sheet and action remain adjacent within a coherent content group, with natural surplus below.

Actual Locker A1 is slot `671aadd0-6a40-49e1-b449-ad774b5abf90`, product Goblin `79f84243-481c-4061-9633-4f96391b5a1b`, exemplar Grik `fd4a92aa-5d28-4f56-a08c-e4cd53a13e90`, price 25 credits, HP 7, attributes 8/14/10/10/8/8. Its verified cache image SHA256 is `C30D9DF8BA2E78EA0196090CABA73F91CF54BC6E10F41923823239BBE6334B31`. No identity or trait was fabricated to match a mock.

Actual Spring S1 is slot `05ca7ac9-4c4d-4438-8d36-8e239a9e11d7`, Oil of Etherealness, price 10 credits, observed six available. S2/S3 are actually unallocated and are rendered as such; no extra products were created. Spring, login and registration captures retain S1 with quantity 2 and total 20 credits. Authentication drafts are synthetic, masked and unsent.

## Native evidence

The five authoritative captures are `home-max/native.jpg`, `spring-max/native.jpg`, `locker-max/native.jpg`, `login-max/native.jpg`, and `signup-max/native.jpg`. Each is exported from the documented `sky.get_window_state` Screenshot.url as original, unretouched JPEG bytes. Sidecars record screenshot geometry/API window identity/hash; accessibility text is separate. No RenderTargetBitmap, mock background, compositing, cropping or retouching substitutes for the running-build image. `capture-manifest.json` hashes every native capture and sidecar.

Each maximum capture is 1080×1872 visible native pixels. Recorded client size is 1080×1849 at 96 DPI; native outer rect is (2552,-356)–(3648,1532). Target monitor is (2560,-348)–(3640,1572), work area bottom 1524. `scene-matrix.json` includes PID/HWND/native measurements and selected data. All first `WM_SHOWWINDOW` observations are maximized. WPF RestoreBounds values remain the raw DIP coordinates (2700,-200); at this observed 96 DPI they coincide numerically with the requested physical anchor. The initial anchor is set through native SetWindowPos, without fighting maximization.

The Locker maximum capture includes a real small B3 hover tooltip from the parked pointer while A1 remains selected; the portrait/sheet and selection are unobstructed. Passive re-observation retained this tooltip, so the extra `locker-max-clean` directory name describes its attempted purpose, not a claim that a tooltip was removed. No screenshot was edited. Earlier scaled previews looked incomplete; subsequent decoded-pixel comparison by the coordinator did not establish missing header text. Original bytes remain preserved.

## Classified checks

| Check | Disposition | Evidence and limit |
| --- | --- | --- |
| Five requested screens from one exact combined Release | PASS, observed natively | Five maximum captures above, same publication EXE/DLL and per-scene PID/native metadata. Independent visual disposition remains external to this report. |
| Native maximized first appearance/target monitor/restore anchor | PASS | All 13 first SHOW observations are maximized; maximum native geometry matches the target monitor. Minimum tests intentionally resize only after first appearance. |
| Practical labels/buttons without global enlargement | PASS, measured and observed | Every visible string-content button fits its measured available width in all 13 initial snapshots; zero `LabelFailures`. Complex card text additionally inspected in native images. |
| Spring normal 820×700 list-only overflow and fixed summary/action | PASS with native mouse wheel | `spring-min/pinned-wheel-result.json`: one routed wheel delta -420, settled offset 0→357, unchanged window/list/summary/buy geometry, same slot/product, quantity 2 and total 20. Buy/quantity/summary remain fully in page. Native before/after JPEGs preserved. |
| Wheel animation completion | PASS for the observed native wheel | Settled target/offset 357; Animating=false and HasAnimatedProperties=false. No return to the initial offset after clock removal. Rapid opposite-wheel and scrollbar-drag continuity were not natively exercised in this wave. |
| Physical touch | PENDING | Reported digitizer capabilities=0 and maximum touch contacts=0; no native touch events. Vertical panning is configured but is not claimed as a physical-touch test. |
| Spring invalid visible quantity before authentication/quote | PASS, controlled UI-only check | Empty, 0 and alphabetic drafts disable Buy, show invalid total and return before authentication. `spring-max/spring-draft-state.json`; no quote or purchase was submitted. |
| Latest quantity while a read-only refresh completes | PASS, controlled completion | Quantity changed to 3 during a held actual refresh remains 3 after completion; restored to 2 for capture. Selection retained. Same evidence file. |
| Locker late completion across different and same slots | PASS, controlled completion | `locker-max/locker-late-completion.json`: actual read-only exemplar/image loads held at completion; older requests rejected for A→B and A→A. Final actual A1 restored. |
| Login and nested signup dimming/authorization of input surface | PASS for native appearance and measured state | Full shell darkened; depth=2, Login Z1003 < scrim Z1005 < Registration Z1006; header/modes/nav/footer disabled; prior modal disabled in native accessibility. Current modal remains active. |
| Native click behind a nested modal | NOT QUALIFIED | Earlier candidate01's single click produced an unexpected restored window/draft change. Cause not established; not counted as inertness proof. No submission occurred. No further foreground authentication input was attempted. |
| Minimum 820×700 Locker reachability | PASS, programmatic scroll plus native observation | `locker-min/native.jpg`: full selected sheet, six attributes, credits and action visible after explicitly recorded programmatic body scroll. This is not native touch/wheel proof. |
| Minimum Home/login/signup visual bounds | OBSERVED; traversal partly pending | Native minimum captures preserve anchored shell and visible modal actions. Home body and auth field areas scroll when needed; minimum auth captures show only top fields. Native keyboard/touch traversal of the remaining fields was not exercised under the passive-auth direction. |
| Idle asset preservation | PASS by hash; prior runtime evidence carried separately | `media-asset.json`: source/project/publication all 155966270 bytes, SHA256 6BD37F24391D953C8703F47A7EDA693CD2DA81C0F327BC39F0FEE1C136EFD9CC. IdlePage lifecycle code unchanged by this wave. Prior actual opened/progress/loop/leave/reentry results are under `qualification/desktop/visual-media-20261125`; no new 60-second media campaign claimed here. |
| Optional short transitions/reduced motion | IMPLEMENTED; limited observed review | Short eased wheel/reveal/hover feedback respects SystemParameters.ClientAreaAnimation. Native wheel evidence covers the enabled-animation path; reduced-motion mode was not changed or tested. |
| Recoverable feedback visibility | IMPLEMENTED; not fault-qualified here | Compact shell now has an accessible, bounded-duration status notice; diagnostic-heavy footer remains hidden. No fault campaign was run to generate failures for screenshots. |
| Real dependencies | REAL for scoped reads/rendering | WPF, Access provider/local persistent services, verified catalog cache, package Navigation/Sidecar/Pipes. SQL server reachability and zero scoped sessions verified at closure. No emulator/hardware dependency was replaced to claim physical fulfillment. |
| Financial, offline/sync, import and supervision-fault acceptance | PENDING outside this visual wave | No registration/purchase/stock mutation, live import, offline sale, reconciliation or fatal/hang campaign was run. Earlier evidence retains its own scope and hashes. The broader 49-row acceptance must not be inferred from this visual wave. |
| Previous-installation maintenance/migration | DEFERRED and excluded | No investigation, reproduction, repair, requalification or upgrade route was added. Historical 36 results/publication were not rerun wholesale or promoted. |

The inherited smoke command reports overall false for intentionally resized minimum scenes because its later `SmokeRead` expects IsZoomed=true. Those raw results remain unchanged in `smoke-summary.json`; handshake, Ping and Status succeeded. First SHOW is separately verified maximized, and supported minimum scenes are separately measured at normal 820×700. All maximum-scene smoke results pass. This is a known harness-scope mismatch, not a claim of a passing minimum-scene smoke result.

## Preserved unsuccessful observations

`all-five-responsive-01` retains the initial button width shortfall and unqualified modal-click observation. `all-five-responsive-02/spring-min` retains the real wheel clock-removal failure that animated to a nonzero offset and then returned to zero. Candidate03 verified the ordering fix; final04 preserves the intended destination while suppressing transient callbacks and settles exactly at 357. None of these attempts was overwritten or relabeled as final acceptance. A timed Home-min and one passive Locker recheck ended before a native export; their records remain, and later captures have separate scene directories.

## Closure and review boundary

`closure.json` records zero consumer/Host/emulator processes, successful exclusive reacquisition of the Access writer lease and exclusive read of the Access file, no .laccdb, and closed product writes/runtime. `sql-closure.json` records shared SQL reachable and zero sessions for scoped login `dmp_demo_71aba2f594d34a9f`, without printing secrets. All 13 sessions wrote cleanup evidence and preserved the public fingerprint. Data and keys were retained; no deletion/reset was performed.

The implementer stops here for the coordinator's independent scoped review of this exact artifact. This does not supersede historical packets, the Locker05 direction milestone or the wider pending demo qualification. The coordinator owns comparison presentation beside the original references and the final owner/source-chat report.
