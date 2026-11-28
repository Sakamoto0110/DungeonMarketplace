# Interim independent split review

Static-only disposition: no material split defect found in the three inspected groups. This is not final artifact acceptance. The implementation owner is still editing semantic changes, and final manifests/Compile evaluation/build/runtime evidence remain pending.

The comparison reads frozen delivery11 consumer source and the current 13 split outputs. It compares complete column-aligned declaration or Marketplace member blocks, including attributes and member bodies, with only newline normalization and outer whitespace trimming. Captured source hashes and full results are in `initial-split-review.json`; the reusable read-only script is `Compare-InitialSplits.ps1`.

| Frozen input | New files | Result |
|---|---:|---|
| Core/Contracts.cs | 8 | All 41 top-level declarations appear exactly once, with identical declaration/member text. Namespace remains DungeonMarketplace.Core. |
| Desktop/MarketplacePages.cs | 3 | Ui, WalletPage and ConfirmDialog are text-identical, including authentication metadata, lifecycle guards, handlers, chrome lease and disposal. Namespace remains DungeonMarketplace.Desktop. |
| Persistence/Marketplace.Inventory.cs | 2 | All 19 class member blocks are text-identical across catalog and inventory files. The partial class declaration and interfaces remain unchanged. Namespace remains DungeonMarketplace.Persistence. |

No declaration/member additions, omissions or duplicates were found in those groups. Using-directive sets are unchanged in all 13 outputs. Type and method ordering across files changes, but these inspected declarations contain no newly ordered static initializer chain. No source behavior changed in the compared blocks.

The initial ledger has 100 rows: 87 PureMove rows and 13 MechanicalSplit output rows. Every recorded OldSha256 matches the corresponding frozen11 input. At this interim read, three current files differ from their INITIAL PureMove hashes: LockerPage, OperationsRuntime and DndCatalogSource. These are the announced active typed-command/telemetry/HTTP changes and are not classified as a failure of the initial move. They require final semantic review and updated final identities.

This helper uses bounded text extraction for the known source layout, not Roslyn or evaluated Compile proof. It does not establish project inclusion, generated XAML/resource identity, final byte identity or runtime correctness. No build, provider, app, emulator, COM or UI was executed. Maintenance files outside these split groups were only hash-compared as ledger entries; their behavior was not inspected.
