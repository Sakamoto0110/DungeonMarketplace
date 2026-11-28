# Stock-tab freshness correction — immutable delivery09

The independent judge found a real delivery05 usability defect: after emulator diagnostics updated safety revisions, the direct `Testes do emulador` → `Estoque` tab path displayed cached stock facts. Its first valid replenishment safely returned QuoteChanged with zero effects; leaving/reentering System refreshed the facts and allowed the reviewed action. The backend guard worked, but the cached form was confusing. Delivery05 and the judge's exact failed/recovered evidence remain immutable.

This correction is limited to Desktop stock-refresh plumbing, its focused qualification, launcher default and documentation. Backend, MainWindow/Idle, Model/session/signout, customer-page bodies, schema and policies are unchanged. There is no DDL, provisioning, reseed, old-installation maintenance or financial-effect replay.

## Resulting behavior

- The actual `Estoque` tab handler asynchronously reads authoritative slots/products off dispatcher before enabling stock actions. It refreshes only the existing stock editor, preserving the diagnostic panel/result and the latest location/product/quantity/optional observation, including edits made while the read awaited. Locker name/category/HP/six attributes/individual observation and capacity drafts are also retained. Stale generations/obsolete reads cannot publish over a newer read/page/session.
- Diagnostic completion updates visible stock facts and schedules one bounded refresh after its latest known finite BusyUntil. A second safely denied diagnostic cannot erase the first admitted pulse's expiry refresh. Changing tabs reads current facts again; leaving/disposal stops the timer. This is passive UI refresh, not native input, a hardware query/rearm or a new idle activity source.
- A genuine QuoteChanged or Busy stock result refreshes facts/preview, preserves drafts and displays: `Estoque atualizado. Confira os dados e a prévia antes de confirmar novamente. Nenhuma alteração foi realizada.` It does not retry or modify the expected-revision/role/lease guards. A read failure keeps stale commands blocked with a visible recovery instruction; the separate `Atualizar estoque` action stays available.
- Quantity previews and button eligibility use the refreshed authoritative on-hand/capacity/reserved/busy facts. A successful stock action refreshes the stock editor without discarding diagnostic history. No additional virtual lamps or redesign of customer screens was introduced.

## Exact publication and unchanged inputs

Publication: `work/desktop-publish/fresh-demo-delivery-20261125-09`.

- EXE SHA256 `05D0ED9FC26EDE382F502D49C0268AB1056FD920916C8241E5F14F882189D322`.
- Desktop DLL SHA256 `D4C2A64E56A9C03C4D436E0290BC2AF2EB802932B3DFA1A4EFB065CF9936ABCA`.
- `source-manifest.json`:152 files, no bin/obj; `output-manifest.json`:76 files. Release build/publish completed with zero warnings/errors. `delta-from-final05.json` has eight changes: StaffPage, StaffStockPanel, EmulatorDiagnosticPanel, functional routing, one existing qualification counter assertion, the new focused qualifier, README and launcher.
- `unchanged-input-binding.json` proves exact equality with final05 of all three Core/Persistence/Integrations release DLLs and MainWindow.xaml/.cs, IdlePage.cs, MarketplaceViewModel.cs and App.xaml.cs. MainWindow still contains the exact native InputOnly300000 setup; SQL sync remains120000. The previous actual300s/native41 evidence retains its original artifact scope, supported by this exact unchanged-input map; neither was unnecessarily repeated.
- `reviewed-source/` and `reviewed-source.zip` are bound by the source manifest. `archive-verification.json` rechecks all152 live/copied files with zero mismatches. The normal `start-fresh-demo.ps1` default is09 and still reopens the protected prepared installation without reset/expansion. Delivery02/05/06/07/08 remain preserved.

## Focused validation and retained attempts

All four implementer attempts use the same retained marked operator fixture, terminal `DMP-FRESH-049fa1e884c84193`, SQL `DungeonMarketplace_FreshDemo_049fa1e884c84193`. Its S1 remains7/10, S16 four units, Grik A1/Vink A2 unchanged, A3 assigned at zero stock, customer990/0held. The independent judge's fixture has its separately legitimate S1=8 and was never reused or changed here. The protected prepared installation was untouched.

| Attempt/publication | Disposition |
|---|---|
| `stock-freshness06` /06 |FAIL before focused positive checks: qualifier requested S1 immediately on reopen. The existing retained transport journal conservatively applies the last accepted per-address interval; DiagnosticCycleBusy refused it before send.0LED,0financial/stock effects. Corrected only the qualifier to wait real7500ms+250 margin. No guard/clock reset or denied-command retry. |
| `stock-freshness07` /07 |PASS8 checks: actual normal DevOFF WPF/ACE/SQL/COM single Spring diagnostic, current direct-tab facts/latest drafts, finite expiry enabling, real expected-revision denial/refresh/no retry, unchanged business facts and original native frame. This positive milestone predates the retained-deadline edge refinement. |
| `stock-freshness08` /08 |Preserved FAIL caused by an overly strict qualifier expecting Busy for a second request during an active phase. The unchanged adapter capability correctly denied it earlier as SlotUnavailable. Only the first diagnostic frame was sent;0withdrawal/status/finance. The final qualifier accepts precisely those two legitimate safe denials and still demands total diagnostic count1. |
| `stock-freshness09` /09 |PASS9 saved checks, exact final publication, PID31952. Same real dependencies and DevOFF. One actual5000ms Spring diagnostic plus one safely denied request, dedicated diagnostic count1, withdrawal/status0. Direct tab fetch preserved edits made after read admission; action stayed disabled during Busy, then reenabled automatically after the actual finite phase even following that denial. Diagnostic summary/control instance remained intact. |

The QuoteChanged check deliberately reapplies the genuine pre-diagnostic snapshot to the VIEW ONLY after the finite phase, then uses the normal stock action. This simulates another writer's revision change without changing any store row or backend/transport behavior. The real service returns QuoteChanged; exactly one rejected submission is observed, latest authoritative facts/preview replace the stale revision, optional note/quantity remain and no automatic retry occurs. Actual before/after business columns and wallet are equal. This is programmatic WPF qualification, not a native replenishment or a fabricated stock change.

The successful09 actual diagnostic is one explicit additional LED write, not zero hardware traffic: startup also sends typed read-only probes. Across preserved07/08/09 there are three diagnostic pulses total, each with its own finite phase/cleanup;06 sent none. No withdrawal, status recolor, stock movement, debit/refund or new allocation was caused by this correction. No41-batch, purchase, replenishment or300s wait was replayed.

## Native evidence and closure

`stock-freshness09/stock-current-after-diagnostics.jpg` and its `-recheck.jpg` are original documented native Screenshot.url JPEG bytes with metadata/hashes, PID/HWND/maximized1080×1849client/96DPI/restore2700,-200 from `stock-freshness-current.ready.json`. The reduced inline helper preview looked largely dark, but root independently opened the ORIGINAL JPEG and confirmed the complete/readable System/stock grid, facts7/10, preview7→9, retained optional note, review-required message and Add action. No rendering defect is inferred from that reduced preview. Both originals are preserved, unretouched; no activation, input workaround or replacement capture API was used.

The normal tab/diagnostic/stock actions and draft changes in the qualifier are programmatic and explicitly labeled. Only the final image is a native capture; the independent judge will retest its native all41→direct-stock path on the final revision and complete remaining scoped gaps.

`run-closure.json` retains all four application/Host/emulator closures. Workers/providers are0 before Watchdog shutdown; each launcher waits for its whole exact family then closes its owned emulator. `freeze-and-runtime-handoff.json` at20:39:52UTC records0 Marketplace/actualHost/emulator and transfers the sole runtime to the judge. Product/tools/tests/contracts are frozen; only additive evidence was written afterwards. The independent targeted judge retains final verdict authority. Earlier physical hardware/touch/isolation/policy/maintenance limitations remain unchanged.
