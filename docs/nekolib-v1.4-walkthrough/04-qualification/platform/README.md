# Platform preflight packet

Run: `platform-preflight-20261124`. Owner: `/root/coordenadora/platform_preflight`.

This packet prepares the new DungeonMarketplace consumer. It creates no solution, consumer source, database, visible window, serial exchange or Watchdog session. All external files read were public documentation or NuGet metadata. The coordinated NekoLib 1.4.0 baseline is the handoff/coordinator technical choice.

## Ready inputs

- [Environment manifest](environment-manifest.json): SDK 9.0.319 is installed; the default SDK is 10.0.403. x64 Windows Desktop Runtime 9.0.22 and ACE 12.0/16.0 ProgIDs are present. Registration is not a provider transaction proof.
- [Display manifest](display-manifest.json): `(2700,-200)` lies on portrait DISPLAY2. Both monitors reported 96 DPI and 100% scaling. No window was created. Assert the actual native rect by PID from first appearance and after every restart.
- [Package manifest](packages-manifest.json) and [signature result](nuget-signature-result.json): 15 exact 1.4.0 main packages downloaded; all NuGet repository signatures verified with exit code 0. Fourteen modules plus the additional Host package are included. Navigation.WinForms is excluded.
- [Public documentation manifest](docs-manifest.json): 17 tagged Markdown documents mirrored beneath `../../dependencies/NekoLib/1.4.0/docs/`.
- [Metadata extraction](package-metadata-extraction.json): only nuspec, managed XML, README and license entries extracted. Host has no public library/XML API. PDB/source-like entries were listed but not opened or extracted.
- [Dependency metadata](package-dependency-metadata.json): declared nuspec groups only. This is not a restored consumer graph or lock file.
- [Provider candidates](provider-candidates.json): coordinator accepted exact `System.Data.OleDb` 9.0.23 and `Microsoft.Data.SqlClient` 7.1.2 for the future qualified build. Both expose net9.0 metadata. Runtime behavior remains unqualified.

## Safe dependency paths

The NekoLib signed main packages are in `../../dependencies/NuGet/packages/`; XML and nuspec are in `../../dependencies/NuGet/metadata/`. Restore the consumer through exact PackageReference entries from NuGet. Do not manually copy library DLLs, add upstream project references, use a source feed or remove the required Watchdog analyzer.

The emulator is reused from the already prepared absolute path:

`C:\Users\Nekovih\.codex\visualizations\2026\11\24\01a20f2b-4f8e-73c0-99e8-c6c6c42916ba\dependencies\NekoPcbEmulator\v1.2.1\`

The inherited verification record reports ZIP SHA-256 `0A50E2F11C5014AA49D5859F8E6FF0023796BD9191BA8DFCF4CC7E6BA39CDB39`. This lane did not rehash, extract or execute it. Use its versioned README and `docs/protocol-a.md` / `docs/protocol-b.md`; runtime and COM qualification remain open.

## Observation and limits

[Canary results](canaries/results.json) show allowed synthetic documentation and synthetic forbidden/sibling-worktree reads succeeding through shell, .NET file I/O and subprocess. No deny or independent audit collector was available. Prevention and complete independent coverage are **UNKNOWN**. No real forbidden source was used to test this. No ACL, SACL, server policy or system-wide permission was changed.

SQL container metadata reports `nekolib-sqlserver` running, image `mcr.microsoft.com/mssql/server:2022-CU26-ubuntu-22.04`, endpoint `127.0.0.1:1433`. No authenticated query ran in this lane because no authorized secret route was used. Future tests must use a dedicated Marketplace development database and scoped credentials; do not stop the shared server to simulate outages.

Registry metadata identifies candidate pairs COM4–COM3 and COM5–COM6. Pair existence, port availability and real byte exchange have not been qualified. No GUI or serial endpoint was opened. No process remains owned by this packet.

## Next execution gate

Wait for the coordinator's frozen contracts and exclusive code assignment. The next owner must create the net9.0-windows/x64 consumer, restore exact packages, run real Access write/rollback and SQL transactions, verify deployed Host handshake/Pipes/clean shutdown, and assert test placement. A compile or upstream qualification cannot close these rows. The idle video remains external and pending.
