# Independent focused reproduction

This is a judge-only harness for the exact corrected candidate. It references its Core/Persistence DLLs and consumes NekoLib.Data/providers through exact NuGet PackageReferences. No product rebuild is necessary. The full 27-case canonical runner is separate from this focused test.

From C:\Users\Nekovih\dev\DungeonMarketplace, select fresh output/fixture names:

```powershell
dotnet build work\judge-core-data-correction\focused-harness\SyncGroupCorrectionReview.csproj -c Release --configfile NuGet.Config
.\work\judge-core-data-correction\focused-harness\bin\Release\net9.0-windows\win-x64\SyncGroupCorrectionReview.exe C:\Users\Nekovih\dev\DungeonMarketplace\work\judge-core-data-correction\focused-FRESH C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-core-data-correction\focused-FRESH.json
```

The three cases create real ACE synthetic outboxes: one 129-stream atomic group spanning the discovery budget, an active lease changed between ticks, and an already inspected predecessor changed through a direct fixture-only fault. The sink records complete committed leases and returns matching receipts. No SQL, physical hardware or GUI is exercised by this focused harness. Existing fixture directories are rejected instead of overwritten. Program.cs and the project are preserved beside this README.
