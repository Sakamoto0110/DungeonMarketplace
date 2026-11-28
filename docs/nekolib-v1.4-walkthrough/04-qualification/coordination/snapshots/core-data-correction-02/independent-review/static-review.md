# CORE-SYNC-001 correction: static review only

Scope: candidate v1.2.1 while the sole implementation owner executes attempt-02. No runner, database, reproduction, GUI, serial or product build was executed by this reviewer in this phase. Runtime acceptance is explicitly pending the coordinator's closed checkpoint and execution release.

## Static observations

- Discovery advances an EventSeq keyset and retains a finite captured watermark across ticks. Pages are metadata-only and capped at 16. End-of-round resets the cursor/watermark for a later tick, so continuous appends cannot extend the old round indefinitely.
- The at-most-three-tick repair assertion is consistent with exact budget exhaustion: one subsequent tick can discover the exhausted end and the next begins a fresh round. It does not weaken stream ordering or imply one-tick repair.
- Pending multi-stream inspection can span ticks. Dependency discovery uses at most eight checks per read session; final claim reloads the complete group and compares identities/version/hash and current lease/backoff/state/watermark. It rechecks earlier unsent stream frontiers atomically in batches of 16 predicates before claiming all rows.
- Cancellation leaves durable authority in outbox/lease/receipt state. Cursor/page/inspection are in-memory scheduling hints. Reconstruction starts another finite round. Skipped or canceled candidates are revisited after wrap; no financial/hardware decision comes from a cursor.
- GetStatus uses aggregate counts/minimum timestamps, avoiding historical payload materialization. SyncScheduler starts its loop through Task.Run, separating normal timer/ADO continuation execution from the constructor caller's SynchronizationContext.
- No new static blocker was identified. The original finding is not closed by this static assessment.

## Documentation precision

maxDependencyChecks bounds discovery-frontier checks. Atomic revalidation is additional work, separately bounded by the complete group/event limit and its 16-predicate query batches. The amendment should say 'discovery frontier checks' rather than implying 128 is the combined predicate total.

## Executable review plan after release

Replay the closed 27-case runner without rebuilding product outputs, then use a separate judge harness against its exact Core/Persistence DLLs and real ACE with a substitute receipt sink. Exercise a 129-stream atomic group that spans the 128 discovery budget: no partial claim/send, cancellation while inspection is pending, exclusion of an appended tail beyond the old watermark, and completion in a later tick. Independently alter an already checked predecessor or active lease between ticks and verify the final atomic recheck prevents an invalid claim. Keep injected state changes explicitly classified as qualification seams, preserve original bytes/identities and create no hardware/GUI activity.
