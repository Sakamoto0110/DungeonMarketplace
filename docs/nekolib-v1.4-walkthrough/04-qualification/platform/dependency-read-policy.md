# Dependency read allowlist and excluded material

## Allowed

- The owner's handoff/brief/visual references and newly created DungeonMarketplace consumer files within assigned ownership.
- Versioned public README and documentation paths mirrored in docs-manifest.json.
- Official NuGet version indexes, nuspec, managed XML, package README/license and normal signed main nupkg binaries for restore/build/runtime.
- Public release metadata and compiled emulator release binaries. Existing emulator README/protocol documents are the wire authority.
- Environment metadata required for the dedicated consumer qualification.

## Excluded

Do not open upstream project checkouts, implementation/test bodies, GitHub code search or source paths, source archives, repository zipball/tarball URLs, `.snupkg`, `.pdb`, Source Link content, embedded source, decompilers or disassemblers. Treat `.cs`, `.vb`, `.fs`, `.fsx`, `.csx`, source trees and internal test directories from every other project as forbidden. Do not follow documentation links into upstream `eng/`, source projects or tests. Upstream public API manifests are unnecessary because published XML and references are available.

NekoLib.Watchdog's signed package contains the normal build analyzer/target assets; executing the supported build integration is allowed. Do not inspect/decompile the analyzer. The package inventory lists build asset names without opening their implementation. Host packages may contain diagnostic PDBs; they were neither extracted nor opened. A main binary nupkg is not permission to inspect arbitrary content within it.

No universal preventive enforcement is demonstrated by this allowlist. The current unrestricted host can read the synthetic forbidden canaries. The restrictions above are task instructions; independent complete read auditing remains UNKNOWN. Retain observable command/output evidence and use sequential execution/checkpoints until stronger containment is established.
