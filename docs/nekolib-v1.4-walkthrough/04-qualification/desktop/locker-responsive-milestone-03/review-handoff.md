# Responsive Locker candidate03 — review gate

The owner's correction replaces the previous globally magnified direction. Candidate02 and its observations are preserved as superseded, not accepted. This candidate removes the global Viewbox, fixed423×773 canvas and global scaling. Shell and Locker use actual WPF Grid rows/columns, Auto/star sizing, practical control sizes, constrained widths and real-DIP typography. No blanket zoom or font/margin multiplier is used. The remaining four page bodies are still gated for later owner direction.

Exact Release: `work/desktop-publish/fresh-demo-locker-responsive-candidate-03`. Publication/source hashes are in the corresponding manifests. Publish completed without warnings/errors. Candidate03 is frozen after the observations below; await the coordinator's independent visual findings before further product edits or screen work.

## Actual maximized terminal

Untouched native capture: `locker-native.jpg`, original JPEG bytes from documented `sky.get_window_state` `Screenshot.url`,1080×1872 pixels including titlebar. No image transformation, retouch, mock background or RenderTargetBitmap substitute. Native metadata is in `locker-native.jpg.json`; actual app/native selection in `locker-selection.json`. PID31908, HWND2626308, DPI96; client1080×1849; maximized outer rectangle2552,-356–3648,1532. The restore anchor remains2700,-200.

Actual layout: page1080×1533, grid1032×389, sheet1024×201 immediately below, action200×57. Grid, sheet and action are fully inside the page. No page scrolling is needed at this size. Header branding is21DIP; account/button labels15DIP; slot labels17DIP; primary action17DIP; main heading32DIP; Grik30DIP; statistics22DIP. All32 visible string-button labels fit their measured content widths, including Entrar, Minha conta, Sistema and Retirar exemplar. Native screenshot inspection also confirmed readable, unclipped labels.

## Declared minimum window

`minimum-820x700-bottom/` observes the same publication and same data in one later native process, after the maximized process closed. Window outer820×700, client804×661, DPI96; PID37864/HWND1052228. Header, mode tabs and bottom navigation/footer remain anchored. Body grid reduces to220DIP high rather than shrinking the whole UI; scrolling becomes available. A review-only programmatic ScrollToEnd reveals the selected sheet and complete action in the native window. Native capture is `minimum-820x700-bottom/locker-native.jpg`; dimensions/hashes and geometry are in `minimum-summary.json`.

At the bottom, the sheet is fully inside the page (731×201) and the action is fully visible (200×57). Scrollable body height is271DIP; the grid is above the viewport and reachable by scrolling back. This is expected body scrolling at the minimum, not clipping/overlap or global scale. All string-button labels fit. The observation establishes actual resize/layout/reachability, not a native touch/gesture equivalence claim. Wider-than-terminal layouts have responsive width caps in code but have not received a separate native wider-window capture.

## Data and interaction scope

A1 remains selected, real persisted Grik shown with verified goblin cache image,25credits,7HP and8/14/10/10/8/8 ability scores. Slot671aadd0-6a40-49e1-b449-ad774b5abf90; product79f84243-481c-4061-9633-4f96391b5a1b; exemplarfd4a92aa-5d28-4f56-a08c-e4cd53a13e90. The owner-prepared data was not reseeded or replaced to match mock sample values. No provisioning, allocation, credit mutation, purchase or actuation was called. Normal reopen/recovery and passive diagnostics remain normal runtime behavior. Before/after public inventory/allocation/hold/product-price fingerprints are recorded for each run.

ModeChrome now participates in the same reference-counted modal chrome lease as header/bottom navigation/footer. The existing Idle video remains included. Full modal/input/business and overall demo qualification are not claimed by this layout-only review. Runtime closure, provider-lock status and publication rehash verification are recorded separately in `closure.json`; SQL session observation is in `sql-closure.json`.
