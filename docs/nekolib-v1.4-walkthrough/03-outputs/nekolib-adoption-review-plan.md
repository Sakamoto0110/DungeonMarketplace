# Plan for reviewing NekoLib adoption in DungeonMarketplace

**Status:** Proposed. Start only after the coordinator finishes the implementation, the owner checks the delivered application, and the owner explicitly requests the review. Completion of the build or the owner's hands-on check alone does not start it.

**Purpose:** Give the NekoLib maintainer an evidence-based account of how the final Marketplace used the library, whether those integrations followed their public contracts, where the library helped, where integration created friction, and which capabilities were deliberately passed over. The report should distinguish what this project demonstrates from what remains uncertain.

## Who does what

- The coordinator identifies the exact build the owner checked, the matching consumer source, the dependency versions and the existing evidence. Historical builds may explain a decision if clearly identified.
- An independent reviewer owns the analysis and writes the report. The reviewer may ask the implementer about a specific decision after checking the available records. Attribute retrospective explanations to their author.
- The owner receives the findings and decides which, if any, warrant changes to the consumer, the library or its documentation.

## Review sequence

1. **Establish the baseline.** Identify the release, source snapshot, target framework and deployed packages. List the NekoLib modules intended for this version and why each was expected to appear in the demo. Track the separate Watchdog Host as a runtime component. Use the consumer source and the version-matched public NekoLib documentation, package metadata and release artifacts. Respect the project's restriction on reading upstream source.
2. **Map the actual integrations.** For each module, trace one or more normal application entry points to a concrete library API and its observable effect. Cover complete workflows such as importing an item, making an offline sale and synchronizing it, operating a controller, signing out and recovering from a failure. Record direct calls, declarative WPF use and indirect use through another module. Identify dependencies that are only shipped and code used only by qualification tools.
3. **Assess correctness against the contract.** For each relevant integration, record the documented obligation, how the consumer meets it, and the evidence for the success and failure paths that matter to that workflow. Depending on the API, check ownership and disposal, thread affinity, cancellation, retries, duplicate effects, error propagation or recovery. Use evidence tied to the accepted build first. Mark evidence from an older build, emulator or substitute explicitly and explain its applicability. If the evidence cannot settle a question, describe the smallest future check that could.
4. **Trace benefits and friction.** Start from a concrete development or runtime episode. Identify the library capability involved, the observed effect and the evidence. Benefits may include custom logic the project actually avoided, a failure it recovered from, or a diagnosis its telemetry made possible. For friction, examine workarounds, duplicated state, integration mistakes and revisions. Attribute each issue to the consumer, public API, documentation, tooling, environment, an interaction between them, or an undetermined cause. Record time or rework counts only when supported by records. A justified trade-off can appear on both sides.
5. **Investigate non-use without inventing intent.** Examine places where the consumer implements a responsibility for which the pinned NekoLib version offered a plausible capability. Name the candidate API, check whether it fit the real requirement, trace the chosen alternative, and look for a decision record or attributable explanation. Classify each case as a documented deliberate choice, a retrospective explanation, an unused capability with unknown rationale, or an inapplicable capability. If there are no evidenced deliberate bypasses, say so. Application-owned business rules are not automatically missed library opportunities.
6. **Quantify adoption and review the conclusions.** Report the number of planned modules, the number present in the build, the number traceable to production flows and the number with runtime evidence. Give the denominator and module names for each count. For each used module, name the capability families exercised and meaningful applicable gaps. Separate observed runtime behavior, static evidence, test-only use and unverified claims. If reporting API breadth, define the unit, platform, version and denominator; do not equate a public-type or method count with correctness or value. Cross-check substantive findings against their sources and retain conflicting evidence.

## Shape of the eventual report

| Section | What the owner should be able to see |
|---|---|
| Executive summary | How broadly and deeply the app adopted NekoLib, the strongest contributions, the most consequential friction and the main uncertainties. |
| Module-by-module matrix | Module and version, expected use, actual production flow and API, evidence, correctness finding, limitations and confidence. |
| Benefits and friction | A small set of concrete cases with the decision or symptom, effect on the project, evidence, plausible cause and any counterevidence. |
| Non-use and alternatives | Where an applicable capability was passed over, what replaced it, why, and whether the rationale is documented, recalled or unknown. |
| Maintainer conclusions | Which findings point to a consumer change, a library change, a documentation example, or no change. Prioritize by observed impact and confidence. |
| Evidence index | Paths to consumer call sites, versioned public contracts, exact-build artifacts and relevant test or incident records. Identify prior evidence and unresolved questions. |

The report is complete when the owner can trace each consequential conclusion back to a concrete workflow and its evidence, and can see where the reviewer could not establish intent, causality or correct use.
