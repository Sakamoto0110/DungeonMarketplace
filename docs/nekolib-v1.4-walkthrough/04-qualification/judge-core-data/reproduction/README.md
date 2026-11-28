# Reproduce CORE-SYNC-001

Use the project root C:\Users\Nekovih\dev\DungeonMarketplace. The separate judge harness references the exact canonical consumer Core/Persistence DLLs; NekoLib.Data and providers use exact NuGet PackageReferences. It changes only its own synthetic ACE fixtures. Its sink is a substitute; no SQL, hardware or GUI is used by this extra test.

The normal two-argument run creates two fresh fixtures. Each child has an earlier State3/version1 parent of the same stream, State0/version2, a different transaction, and no lease/backoff. The independent group follows all children. 4096 children exclude it from TOP4096; 4095 permit it. The existing fixtures and JSON reports must not be overwritten.

```powershell
dotnet build work\judge-core-data\sync-backlog-harness\SyncBacklogReview.csproj -c Release --configfile NuGet.Config
.\work\judge-core-data\sync-backlog-harness\bin\Release\net9.0-windows\win-x64\SyncBacklogReview.exe C:\Users\Nekovih\dev\DungeonMarketplace\work\judge-core-data\backlog-repro-FRESH C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-core-data\backlog-repro-FRESH.json
.\work\judge-core-data\sync-backlog-harness\bin\Release\net9.0-windows\win-x64\SyncBacklogReview.exe preconditions C:\Users\Nekovih\dev\DungeonMarketplace\work\judge-core-data\backlog-repro-FRESH C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-core-data\backlog-preconditions-FRESH.json
.\work\judge-core-data\sync-backlog-harness\bin\Release\net9.0-windows\win-x64\SyncBacklogReview.exe gate C:\Users\Nekovih\dev\DungeonMarketplace\work\judge-core-data\backlog-repro-FRESH\blocked-4096\local.accdb C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-core-data\backlog-gate-FRESH.json
```

Program.cs and the project are archived beside this README. Change FRESH to a new name. The gate mode reopens the existing judge fixture, starts one further tick, queues GetStatusAsync after 1 second, and records the observed active transaction, queue wait and tick time. It does not add business effects. The original attempt01 source/inspection remains separately retained; attempt02 is the confirming isolated fixture.
