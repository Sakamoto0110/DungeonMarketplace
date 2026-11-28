# Migration journal

## 1. Establish authority and isolate the change

The consumer checkout was clean. Created `migration/nekolib-2.0` from `38612cbd68276ee0bff02f0ce176a9826b8c0a0f`. Existing source is physically organized; the old 1.4 walkthrough is an archive and is not a live edit target.

**Convenience:** exact 1.4 package pins, committed lock files and a pinned SDK make the starting point identifiable.

**Difficulty:** the old walkthrough contains many nested historical source/evidence copies. A recursive documentation listing was noisy; all subsequent searches are bounded to live source/projects and named upstream documentation files. No upstream implementation source was opened.

## 2. Verify public release availability

The official NuGet flat-container indices confirm 2.0.0 for Core, Data, Navigation and Watchdog.Host. Gallery access/search results did not reliably reflect the new release. Local release notes still say unreleased; this discrepancy is retained in the package/API map.

**Convenience:** existing source mapping already restricts packages to nuget.org.

**Difficulty:** release availability and documentation status differ. Do not substitute a local candidate or claim earlier candidate qualification as this consumer's acceptance.

## 3. Baseline, restore and migration

The 1.4 baseline solution built cleanly. The five selected fresh-only cases all failed before any package reference changed: two SQL convergence assertions and three import-authorization assertions. The run is preserved as `neko2-baseline-20261128-01`; no deferred old-installation maintenance case was selected. The owner then requested a pause, which was honored before dependency edits.

## 4. Resume with an explicit stable-version gate

The owner resumed with a precise instruction: stable NuGet.org 2.0.0 for every live NekoLib reference; ignore the outdated embedded README example; restore and inspect direct/transitive resolved versions before tests. The corrected repository README and release notes now identify2.0.0 as released. This resolves the earlier documentation-status ambiguity without rewriting that earlier observation.

Centralized the exact family version and updated23 direct references in7 live projects. The initial plan to retain a1.4 legacy-helper reference was superseded by this explicit all 2.0 instruction; immutable historical publications are unaffected. Official restore passed. The requested package listing and restored assets passed the 45-row gate (22 transitive). The entire solution then compiled without any API call change: the existing QueryBuilder experiment had already adopted the structured API.

**Convenience:** coordinated package IDs and the existing structured calls made the source-compatible upgrade straightforward. A central exact version makes drift visible and avoids a mixed family.

**Difficulty:** the 1.4 baseline is not green. The same five selected cases also fail on 2.0 with the same reported assertions. These are retained as pre-existing test limitations, not relabeled as2.0 regressions or passing tests. Separate package-bound consumer checks are still required.

## 5. Validate the real package consumer

Published the application, SDK tools and read-only probes into new 2.0-only directories. All 15 package cache metadata records name NuGet.org. App/Sidecar dependency graphs and18 actual mapped NekoLib module rows agree on 2.0. The isolated old 16b publications were not republished or overwritten.

HTTP/telemetry regression and real ACE/SQL QueryBuilder probes passed with exact consumer DLL hash bindings. Codecs passed. Existing no-dump configuration already supplies a crash directory and DumpLevel.None, so the new opt-in default does not require adding dump collection. The existing InputOnly observer includes the shell/footer, and the consumer already awaits navigation shutdown; no unrelated session-lifetime option was added.

**Convenience:** public XML/module contracts, exact package hashes and the existing narrow probes allowed validation without upstream source inspection.

**Difficulty:** new qualification directories must be allowed on both sides of the disposable MCP. An initial attachment rejected safely before commands because the client-side allowlist lagged the app-side one. Added only the specific migration directory on the client; retained all fixture/path/process/hash/MVID restrictions. No normal-data automation endpoint was enabled.

## 6. Exercise WPF and close normally

One real maximized WPF/Sidecar2 session reopened the retained synthetic b86e fixture. Actual SDK actions covered login, Allocation/API, live discovery, Back, dialog open/cancel, synchronization, customer restrictions and signout. A scripted sync on Supervision was correctly refused; the script then navigated to the Sync page and performed one successful sync. The failed precondition is preserved rather than converted into a product defect or hidden.

Fourteen explicit runtime checks passed;27 complete selected business row sets and three protected files were preserved. The app/Host/owned emulator exited normally with no workers, providers, scroll registrations, lease or ACE sidecar. Raw provider exports remain in ignored private work, not in this walkthrough. Source/published package gates, runtime proof and the limitations are kept separate from the five pre-existing baseline failures.

**Convenience:** the full existing WPF composition, actual role guards, Back and modal APIs worked against the new packages without a business-code rewrite.

**Difficulty:** earlier test helpers encode old product policies. Reusing a harness is useful only when its current preconditions are checked; the walkthrough identifies both the stale import role and the invalid sync route rather than claiming a green broad suite.

## 7. Close the migration branch

The migration branch's launcher selects new publication19, while historical launchers continue pinning their own original publications. Final validation/reporting and the read-only independent review are recorded separately. No merge or push is authorized or performed.

A mechanical staging check initially used an autocrlf override that retained CRLF in the index. The repository uses input normalization. Restaging only this migration's changed files with the repository filters corrected the index without editing source/runtime bytes or rewriting historical resources. This was a Git staging issue, not a package or application failure.
