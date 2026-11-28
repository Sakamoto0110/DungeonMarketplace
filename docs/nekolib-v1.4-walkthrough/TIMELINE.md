# V1 timeline

Times are local to São Paulo (UTC−03:00). Each row identifies its time source. A completion notification dates the report sent to the owner. A file timestamp is approximate evidence of when that document was edited. The entries include every top-level item in the original outputs directory and the separate partial reviews for 13 and 14.

| Local date and time | Document or delivery | Record type | Time source |
|---|---|---|---|
| 2026-11-25 08:49:14 | [SQL catalog warm-up](03-outputs/sql-catalog-warmup-20261125.json) | Catalog preparation record | Source file last write |
| 2026-11-25 09:34:53 | [Locker layout review](03-outputs/locker-review-01/locker-build-responsive-05.jpg) | Visual comparison | Source file last write |
| 2026-11-25 10:16:27 | [Five-screen visual review](03-outputs/visual-review-01/comparison.html) | Native comparison | Source file last write |
| 2026-11-25 10:51:45 | [Empty and stocked Spring](03-outputs/spring-stock-review-01/capture-manifest.json) | Capture set | Source file last write |
| 2026-11-25 12:26:17 | [PCB light behavior, first review](03-outputs/pcb-light-review-01/protocol-constraint.md) | Protocol review | Source file last write |
| 2026-11-25 13:31:29 | [PCB light behavior, follow-up](03-outputs/pcb-light-review-02/independent-review.md) | Follow-up review | Source file last write |
| 2026-11-25 14:17:32 | [02 · Fresh installation](03-outputs/fresh-demo-final-02/index.html) | Delivery report sent | [Recorded report time](03-outputs/fresh-demo-final-02/origin-notification.json) |
| 2026-11-25 16:17:22 | [Terminal cache and reset proposal](03-outputs/terminal-cache-and-reset-update.md) | Planning document | Source file last write |
| 2026-11-25 16:23:27 | [NekoLib adoption audit plan](03-outputs/nekolib-adoption-review-plan.md) | Audit plan | Source file last write |
| 2026-11-25 18:11:09 | [09 · Operator workflows](03-outputs/operator-followup-01/index.html) | Delivery report sent | [Recorded report time](03-outputs/operator-followup-01/origin-notification.json) |
| 2026-11-25 19:35:19 | [11 · Catalog to stock](03-outputs/catalog-stock-01/index.html) | Delivery report sent | [Recorded report time](03-outputs/catalog-stock-01/origin-notification.json) |
| 2026-11-25 20:47:07 | [11 · NekoLib adoption audit](03-outputs/nekolib-adoption-audit-11/report.md) | Audit report | Source file last write |
| 2026-11-26 04:01:47 | [12 · Source organization and NekoLib adoption](03-outputs/source-organization-adoption-12/index.html) | Delivery report sent | [Recorded report time](03-outputs/source-organization-adoption-12/origin-notification.json) |
| 2026-11-27 23:42:11 | [13 · Original System menu](04-qualification/judge-fresh-demo/system-navigation-followup/final13-own/partial-review.md) | Superseded after partial review | Source report last write |
| 2026-11-27 23:55:37 | [14 · System dropdown and accounts preview](03-outputs/system-popup-accounts-14/preview01/administrator-system-dropdown.jpg) | Preview capture record | [Recorded preview time](03-outputs/system-popup-accounts-14/preview01/dropdown-preview.json) |
| 2026-11-28 01:51:47 | [14 · Final review of the dropdown and accounts](04-qualification/judge-fresh-demo/system-popup-accounts-followup/final14-own/independent-partial-review.md) | Superseded after partial review | Source report last write |
| 2026-11-28 04:19:54 | [15b · System navigation, maintenance and history](03-outputs/mcp-navigation-history-15b/README.md) | Delivery report sent | [Recorded report time](03-outputs/mcp-navigation-history-15b/origin-notification.json) |
| 2026-11-28 07:09:09 | [16b · Inline restocking and Supervision](03-outputs/stock-inline-restock-16b/README.md) | Delivery report sent | [Recorded report time](03-outputs/stock-inline-restock-16b/origin-notification.json) |
| 2026-11-28 08:28:52 | [17 · Catalog and allocation preview](03-outputs/catalog-allocation-17-preview/README.md) | Design preview | Source file last write |
| 2026-11-28 10:36:16 | [17 · Catalog and allocation](03-outputs/catalog-allocation-17/README.md) | Delivery report sent | [Recorded report time](03-outputs/catalog-allocation-17/origin-notification.json) |
| 2026-11-28 11:48:02 | [18 · Final v1 UI adjustments](03-outputs/ui-tweaks-18/README.md) | Focused UI report sent | [Recorded report time](03-outputs/ui-tweaks-18/origin-notification.json) |

## Before the delivery packages

The [architecture handoff](01-planning/DungeonMarketplace-architecture-and-handoff.md), [consumer contracts](02-contracts/README.md) and [initial qualification report](04-qualification/contracts/final-report.md) cover planning and the first integration stages. The [acceptance ledger](04-qualification/coordination/fresh-demo-acceptance-ledger.md) records intermediate freezes, corrections and their outcomes.

## Interpreting folder dates

For example, the original NekoLib audit directory shows a last write of 2026-11-25 19:52:00. The [report inside it](03-outputs/nekolib-adoption-audit-11/report.md) shows 2026-11-25 20:47:07. Editing a file can leave its parent directory timestamp unchanged. Copying a folder also gives its creation time a different meaning.

The numeric suffix is local to a workstream. For example, the package named `catalog-stock-01` documents delivery 11. Use the verdict to determine whether a build was accepted, superseded or reviewed only in part. Delivery 18 records a focused UI check, with delivery 17 as its backend baseline.
