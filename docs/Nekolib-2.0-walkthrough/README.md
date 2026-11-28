# NekoLib 2.0 migration walkthrough

Status: **completed scoped migration with independent read-only PASS**. The five pre-existing broad-harness failures remain FAIL; this is not a green full-suite verdict. This directory records the actual migration of DungeonMarketplace from the exact NekoLib1.4.0 family to public stable NuGet2.0.0.

- Branch: `migration/nekolib-2.0`.
- Starting commit: `38612cbd68276ee0bff02f0ce176a9826b8c0a0f` (`main`, clean checkout).
- Consumer: Windows x64 WPF, `net9.0-windows`, SDK 9.0.319.
- Evidence boundary: consumer source only. Upstream implementation source, decompilation and local project references are forbidden. Permitted material is authored public documentation, package XML, public metadata and release binaries.
- Dependency source: `https://api.nuget.org/v3/index.json`, as configured by the existing source mapping. No local substitute package feed.

## Reading order

1. [Scope and baseline](00-scope-and-baseline.md)
2. [Package and public API migration](01-package-and-api-map.md)
3. [Migration journal](02-migration-journal.md)
4. [Validation, baseline failures and limits](03-validation.md)
5. [Final report, including the required full package listing](FINAL-REPORT.md)
6. [Independent read-only review](independent-review.md)

Prepared installations, their identity keys and all earlier publications remain preserved. This is a library-consumer migration, not authorization to investigate or change the deferred old-installation database maintenance.
