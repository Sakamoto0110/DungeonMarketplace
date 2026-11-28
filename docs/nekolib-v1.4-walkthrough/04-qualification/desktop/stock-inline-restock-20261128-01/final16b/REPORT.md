# Delivery 16b — replenishment note instruction

The existing note prompt now says: “Usar observação prepara o texto; a entrada só é registrada ao Salvar na posição.” The action captions and behavior remain unchanged: **Usar observação** prepares a draft; the position's **Salvar** submits the replenishment. This is a narrow follow-up to delivery 16, whose source, publication, tools, evidence and results remain immutable and retain their original scope.

## Exact changes

Only three consumer inputs changed relative to delivery 16:

- `StockNotePrompt.cs`: replace the obsolete instruction; no callback, validation, lifetime, permission or commit change.
- `tools/start-fresh-demo.ps1`: default publication becomes `fresh-demo-delivery-20261128-16b`.
- `QualificationBridge.cs`: explicitly admit the additive 16b publication for qualification. Existing 15/15b/16 branches, opt-in flag, task-root restrictions, marked fixture, CurrentUser pipe, DPAPI capability, PID and managed SHA/MVID binding remain in place.

The source archive contains 220 inputs. The application contains 76 files, with only `DungeonMarketplace.Desktop.dll` changed. Core, Persistence and Integrations are byte-identical to delivery 16. The 66 MCP tool files are reused unchanged from `work/desktop-publish/fresh-demo-tools-20261128-16-final`; no new MCP API was added.

## Focused verification

| Check | Result | Evidence |
|---|---|---|
| Release publish, .NET 9 Windows x64 | PASS, exit 0, 8.199 s; no warnings/errors reported | `evidence/build-result.json`, `evidence/publish.log` |
| Actual SDK tools/list and tools/call | PASS, 22 discovered tools, 8/8 calls | `evidence/readonly01/01-open-transcript.json`, `02-cancel-close-transcript.json` |
| Existing WPF prompt | PASS: Operator login, Stock S1 note open, empty field, limit 128, current/loaded modal, Usar observação and Cancelar | Same transcripts; actual managed SHA/MVID binding in `tested-publication-binding.json` |
| Cancel and normal close | PASS: modal depth returns to 0, service submissions stay 0, S1 remains 3; app/Host close normally with exit 0 | Same transcripts; `evidence/readonly01/launcher-ownership.json` |
| Actual native instruction | PASS for text: complete corrected sentence and both existing buttons readable | `evidence/readonly01/native/stock-note-corrected-original-0.jpg` |
| Retained ACE/SQL data | PASS: all 26 selected sets equal, zero stock/account/ledger/audit/outbox/deadline/recovery delta | `evidence/preservation-results.json`, before/after exports |
| Keys and closure | PASS: three protected file hashes unchanged; exclusive Access read-open; no .laccdb, capability lease, product process, pending worker, provider session or scroll watcher | protected/closure JSON files in evidence |

The session used only retained `work/fresh-demo/functional-popup-accounts-20261128-01` (terminal `DMP-FRESH-e31343fff38a4271`, development SQL database `DungeonMarketplace_FreshDemo_e31343fff38a4271`). It did not initialize or reseed any fixture. Final selected counts remain 213 accounts, 4 credit entries totaling 3037, 16 stock movements, and 342 local events with 342 exact SQL receipts. No save, allocation, note-use, credit, account-registration, emulator or physical-actuation command was invoked. The e313 session and its dependency reads are real; no board substitute was used or needed.

Computer Use was limited to selecting, activating and capturing the returned application window. MCP performed all functional navigation and prompt actions. Original screenshot bytes are preserved without processing. Startup telemetry records restore coordinates (2700, -200) and a maximized 1080×1849 client at ContentRendered/SmokeRead. The later native capture is 933×893 at (2707, -200); it proves the corrected text, not final maximized capture geometry. Its geometry change has not been attributed to a cause. Independent focused native acceptance remains pending.

## Limits and preserved evidence

This packet does not replay delivery 16's stock writes or broad functional campaign. Delivery 16 supplies the separate prior evidence for save/cancel semantics, note drafts, role guards, allocated-only Spring list, dark combo controls, actual account dialog and uniform Supervision actions. The original prepared installation and f5 fixture were not opened in 16b. Shared SQL was never stopped. Catalog redesign, hardware qualification and old-installation migration maintenance remain outside this correction.

One file-only freeze helper first assumed that local Outbox rows included TerminalId. The SELECT export instead stores TerminalId at its root. The failed helper source/log are preserved as `freeze16b.attempt01.*`; the corrected helper uses that existing root identity and verifies all seven receipt fields. This failure caused no application rerun or provider/business mutation.

Source, application and reused tools were frozen before runtime release. Only report/evidence/seal work followed. `runtime-handoff.json` releases exclusive runtime ownership back to the coordinator; the independent judge owns acceptance of this exact artifact.

Executable: `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261128-16b\DungeonMarketplace.Desktop.exe`.
