# DungeonMarketplace contracts v1

Contract ID: `dmp-contracts/1.0.0`. Frozen for coordinator acceptance on 2026-11-24. This is a consumer contract, not implementation or runtime qualification.

| Document | Purpose |
|---|---|
| [decisions-and-roles.md](decisions-and-roles.md) | Confirmed rules, technical defaults, roles and remaining gates |
| [domain-and-events.md](domain-and-events.md) | State transitions, transaction/effect identities and recovery |
| [public-api.md](public-api.md) | Exact public C# surface for Core and adapters |
| [fixtures/three-traces.json](fixtures/three-traces.json) | Welcome replay, partial Spring and lost SQL ACK expectations |
| [../qualification/contracts/matrix.md](../qualification/contracts/matrix.md) | Test/evidence disposition and reproducible trace review |
| [../qualification/contracts/read-controls.md](../qualification/contracts/read-controls.md) | Actual canary scope and read-audit limitations |

## Ownership

Recommended and coordinator-selected split: `src/DungeonMarketplace.Core/` owns domain/application contracts and logic, identity/wallet/inventory/catalog/fulfillment/sync, its own project and `tests/DungeonMarketplace.Core.Tests/`. `src/DungeonMarketplace.Desktop/` owns WPF shell, operations, composition and platform adapters. The platform owner owns solution/shared build/package files and Desktop; it does not edit Core's project. One implementation executor at a time is the current safe orchestration choice. Independent review uses new consumer files and separately owned evidence.

The Core owner implements the public API in public-api.md. Consumer adapter implementations may use NekoLib.Data/Http/Devices behind these ports. Shared API changes require coordinator approval and a versioned contract delta. No cross-owner edits. Restore exclusively from NuGet; exact coordinated NekoLib 1.4.0 is the selected technical baseline from the handoff/coordinator, with direct Watchdog and Host dependencies and automatic Sidecar. This version selection is not attributed to a separate owner confirmation.

## Mandatory boundaries

- One WPF C# `net9.0-windows` x64 consumer, `win-x64`, one main window. All engineering prose/code English; terminal UI Portuguese, brand NEKO MARKETPLACE.
- Every visible test and Watchdog replacement starts at native physical top-left `(2700, -200)`; record actual PID/HWND rectangle. One Marketplace window at a time; clean up only owned PIDs.
- New DungeonMarketplace consumer source may be implemented/read/reviewed in assigned scopes. No source from any other project: no NekoLib/emulator checkout, internal test bodies, source archives, PDB/SourceLink or decompilation. Public README/docs/protocols, release binaries and package metadata/XML are allowed.
- Local Access operational authority, SQL catalog/reporting projection, durable outbox/inbox at a normal 120-second interval. No serial/HTTP/SQL inside a local transaction.
- Real Access invariants must pass before real actuation. Package restore, upstream qualification, emulator download and generic GET are not Marketplace runtime evidence.
- Unknown physical results retain holds, never automatically resend and remain blocked until an approved evidence-based reconciliation. D10 is now owner-approved for operator/admin/superuser with the restrictions in decisions-and-roles.md.

## Provenance and change gate

Input: handoff sections A–H at `C:\Users\Nekovih\.codex\visualizations\2026\11\24\01a20f2b-4f8e-73c0-99e8-c6c6c42916ba\DungeonMarketplace-architecture-and-handoff.md`, plus coordinator clarifications on 2026-11-24. Later clarification wins: D10 approved (`operator may also resolve`); D02 remains selected technical baseline. Wallet authority, physical completion, roles, event/effect identity and state changes require a new contract revision and affected-test rerun.

The external Idle video is pending. Ship the accessible static fallback; do not mark final playback validated. Read controls are instructional/observational on an unrestricted shared identity, not enforced isolation.
