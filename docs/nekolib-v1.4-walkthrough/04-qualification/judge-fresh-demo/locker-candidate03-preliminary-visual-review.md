# Candidate 03 preliminary Locker visual review

Date: 25 November 2026. Scope: independent read-only comparison of existing capture and consumer evidence/source files. No application, build, provider, media playback or native UI action was started. The implementation owner was still finishing its observation/closure. This is not final artifact acceptance or an independently executed native replay.

Subsequent owner clarification: mocks are composition references, not mechanical pixel/aspect/blank-space requirements. The lower-gap percentage below is retained as an interim observation, not a pass/fail threshold. Do not create large spacers to reproduce it. The candidate 05 review supersedes this preliminary direction assessment; natural surplus below a cohesive compact content block is allowed.

## Inputs

- Actual capture: `qualification/desktop/locker-responsive-milestone-03/locker-native.jpg`, 1080 x 1872 captured pixels. Its capture metadata identifies HWND 2626308 and the candidate `work/desktop-publish/fresh-demo-locker-responsive-candidate-03/DungeonMarketplace.Desktop.exe`.
- Reference: the unchanged `Screenshot_41.png` in the originating handoff's `visual-references` directory, approximately 423 x 773 pixels.
- Owner-generated `locker-selection.json`: PID 31908, client 1080 x 1849, DPI 96, IsZoomed true, target monitor/work area and restore point (2700,-200); grid 1032 x 389, selected sheet 1024 x 201, action 200 x 57. These element measurements are supplied runtime evidence, not independently rerun measurements.
- Current read-only consumer `LockerPage.cs` and `MainWindow.xaml` explain the composition: real-DIP typography/controls, five-by-five UniformGrid, grid height based on approximately 0.38 of usable width with a 430 cap, a naturally sized selected sheet, top-aligned content in the remaining page height, and anchored navigation/footer. Current source remains a live input until exact handoff.

## What matches visibly

The candidate has the correct sequence and context: compact header, mode tabs, left-aligned eyebrow/serif heading, five-by-five grid, occupancy/selection row, immediately adjacent selected Grik sheet, six ability columns, HP/trait/status, integral price and withdrawal action, then anchored lower chrome. A1 is selected and the verified goblin image is visible. No clipping is apparent in this capture.

Visible data agree with the supplied selection evidence: Grik, HP 7, abilities 8/14/10/10/8/8, 25 credits, one occupied and zero disabled compartments. These differences from the mock's sample values/occupancy are correct to preserve. The owner's public-state before/after fingerprint reports unchanged; it is inherited scoped evidence, not an independent database audit.

## Material proportional differences

Reference component bounds below are approximate pixel readings from the supplied reference, not instrumented element measurements. Compare aspect and normalized space rather than absolute pixel sizes across differently sized captures.

| Component | Reference, approximate | Candidate evidence | Implication |
|---|---:|---:|---|
| Grid | 394 x 196; W/H 2.01 | 1032 x 389; W/H 2.65 | About 24% less height per unit width; cells read as wider, flatter strips. |
| Selected sheet | 394 x 129; W/H 3.05 | 1024 x 201; W/H 5.09 | About 40% less height per unit width; strongest remaining shape mismatch. |
| Action button | 135 x 36; W/H 3.75 | 200 x 57; W/H 3.51 | Button shape itself is close; its approximately 20% share of sheet width is smaller than the mock's approximately 34%. This is secondary to grid/sheet balance. |
| Action bottom to upper edge of bottom navigation | About 89 / 773 = 11.5% of reference height | About 748 / 1849 = 40.5% of actual client height | Lower empty region is materially larger than the reference's intentional breathing room. |

The candidate improves real control sizing and information sequence but does not yet establish faithful composition merely because labels fit. Global zoom/Viewbox magnification remains rejected; candidate 02 is superseded and supplies no final direction acceptance.

## Suggested local refinement

Keep the actual data, real-DIP type sizes, verified image and bounded touch targets. Adjust local responsive geometry instead of scaling the whole page: a grid width/height relationship near 2:1 and a selected-sheet relationship near 3.1:1 are useful reference targets, subject to actual available height and minimum-size behavior. At the current widths, those imply roughly 510-520 grid height and 325-335 selected-sheet height, rather than 389 and 201. Update local height caps accordingly; retain an accessible overflow route for a genuinely short viewport.

For the selected sheet, distribute space deliberately among portrait/identity, six abilities and status, using bounded inner rows/padding; an empty MinHeight expansion alone would just move unused space inside the card. Keep a compact gap from grid through occupancy into the sheet. A somewhat larger portrait can support the hierarchy without enlarging every font.

Restoring those two aspect relationships alone would consume approximately 258 additional vertical pixels, leaving roughly 490 pixels of the present lower gap. Reassess the complete local vertical budget in a new actual capture rather than assuming that first adjustment is sufficient. Keep navigation anchored to the viewport, preserve intentional lower breathing room, and avoid a large unconstrained residual region dominating the screen. Do not move or zoom the entire terminal composition to manufacture agreement.

## Preliminary disposition and remaining gate

Composition is improved but the flatter grid/sheet and oversized normalized lower gap remain material visual deviations for the owner's requested mock-faithful direction. Address or explicitly present them for owner direction before propagating the design to the remaining four screens. This review does not authorize additional implementation areas or prepared-data mutations.

Exact final source/publication hashes, stopped-writer/process closure, minimum-size outcome, native first-presentation replay and owner direction disposition remain pending the coordinator's exact handoff. A still capture cannot prove animation smoothness, input behavior or full-demo business acceptance.
