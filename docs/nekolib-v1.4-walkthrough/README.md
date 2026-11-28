# DungeonMarketplace v1 walkthrough

Start with [the final UI delivery (18)](03-outputs/ui-tweaks-18/README.md) and [the underlying catalog and allocation delivery (17)](03-outputs/catalog-allocation-17/README.md). For the implementation history, open the [chronological timeline](TIMELINE.md) or [browse all written documents](DOCUMENTS.md).

| Section | What it contains | Suggested starting point |
|---|---|---|
| Planning | Owner brief, architecture and handoff, original design images and owner feedback. | [Architecture and handoff](01-planning/DungeonMarketplace-architecture-and-handoff.md) · [Original brief](01-planning/original-brief.txt) |
| Contracts | Versions, domain events, role decisions, fixtures and the position-offer amendment. | [Contract revisions](02-contracts/CURRENT.md) · [Position offers](02-contracts/current-fresh-position-offers.md) |
| Deliveries | Original package names, guides, independent reviews, native galleries, published checks and the NekoLib adoption audit. | [Timeline](TIMELINE.md) · [NekoLib audit](03-outputs/nekolib-adoption-audit-11/report.md) |
| Qualification | Coordination decisions, developer and judge reports, partial or rejected results, supporting checks and screenshots. | [Acceptance ledger](04-qualification/coordination/fresh-demo-acceptance-ledger.md) · [Final UI coordination record](04-qualification/coordination/ui-tweaks-20261128.md) |
| Project notes | Project README snapshot, tool and readiness notes and coordinator working documents, including earlier drafts. | [Historical project README](05-project-notes/project-README.md) · [Document directory](DOCUMENTS.md) |
| Dependency references | Supplied NekoLib reference docs, NuGet package documentation/metadata and verified emulator protocol documents. | [NekoLib references](06-dependency-references/NekoLib/1.4.0/docs/README.md) · [PCB-A protocol](06-dependency-references/NekoPcbEmulator/v1.2.1/docs/protocol-a.md) · [PCB-B protocol](06-dependency-references/NekoPcbEmulator/v1.2.1/docs/protocol-b.md) |

## Archive inventory

The [file inventory](inventory.csv) records 2,725 copied files. Each row contains the archive path, original Windows path, size, original creation and modification times in UTC, and SHA-256. Byte identities were checked against the originals. The three Markdown indexes and the inventory describe this archive.

Historical documents retain their original language, contents, paths and signatures. Locally generated index links resolve within this archive. Original links to running software, source, databases, raw evidence or a previous workstation path may require the original location. The published launcher companions target the original installation on the owner’s machine.

The archive contains written documentation, design references, available captures, public delivery records and supporting machine-readable checks. The original qualification tree retains raw runtime logs and exports, databases, protected key files, executable builds and source ZIPs. Those artifacts are outside the documentation copy. The original project README describes delivery 12; use the delivery guides for later changes.
