# Scope and baseline

The owner requested a dedicated migration branch, public NuGet packages, the same documentation-only upstream boundary, and a record of difficulties, conveniences and the final outcome. Implementation and documentation are English; the application UI remains Portuguese.

The checkout was clean on `main` before creating `migration/nekolib-2.0`. The original commit and previous accepted publications remain available. No push or merge is part of this instruction.

## Boundaries

- Preserve the existing .NET 9 / Windows x64 target and toolchain unless an actual package requirement proves a change necessary.
- Align active application and tool dependencies to exact 2.0.0 references and regenerate their lock files from NuGet.
- The owner's resumed instruction requires every live direct and transitive NekoLib dependency to resolve to 2.0.0, including `PositionOfferLegacyProbe`. Its current project reference is therefore updated too. That helper still names frozen 16b consumer DLLs: a rebuilt helper is not the original historical 1.4 qualification artifact and will not be presented or rerun as such. Prior publications/evidence are preserved.
- Keep schema resources, old-installation maintenance, prior verdicts, prepared Access/SQL stores and protected identities unchanged. Run provider-changing checks only on newly identified disposable data.
- Retain the one-shell, physical `(2700, -200)` visual-test convention. Use the disposable MCP for functional WPF work and Computer Use only for visual observation.
- Distinguish compilation, managed-package identity, provider/runtime behavior and independent review. Do not reuse the old 36-case integration result as new migration evidence.

## Starting observations

The active application references fifteen NekoLib packages at `[1.4.0]`. The current `QueryBuilder` experiment already uses structured comparisons; do not rewrite unrelated LINQ `Where` calls. `NekoLib.Watchdog.Host` must move with the family, including the deployed Sidecar.

Public release notes mention removed QueryBuilder dictionary/template overloads, Watchdog stop acceptance, navigation Idle/prompt behavior, diagnostics dump opt-in and Inspection snapshot budgets. These require actual consumer-use review rather than a blanket namespace replacement.
