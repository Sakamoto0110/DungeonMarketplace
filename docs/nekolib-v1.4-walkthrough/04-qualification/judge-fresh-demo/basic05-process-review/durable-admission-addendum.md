# Addendum: persisted admission facts for the three basic faults

25 November 2026. The supplied frozen SELECT-only `basic-fault-durable-admission-facts.json` closes the original packet's **absence of persisted admission evidence** for DispatcherFatal, WorkerFatal and ForcedExit. Other rows in that export are outside this assessment. The original `review.md` is unchanged, retaining SHA-256 `E47DC05B9761178848EA3F53CA18F2AEF6629C3B9535C84BD301EB4678C54353`.

For each of the three operations, independent correlation finds one DevelopmentFault audit row and one `dev-fault:<OperationId>` consumption/result row. Operation, subject, kind, result ID and old PID agree with the existing markers. Each audit identifies the same enabled persisted Superuser actor: audit ActorRole=3, account Role=3 and Enabled=1. The reason identifies the specific synthetic fault. Audit timestamps precede consumed-marker timestamps by approximately 47.5 ms, 40.6 ms and 39.1 ms for dispatcher, worker and forced exit respectively.

The fixture metadata identifies the authorized synthetic `functional-20261125-01` installation and explicitly excludes the owner's prepared installation. These facts corroborate persisted role/audit/one-shot operation state, rather than relying solely on filesystem markers and a replacement's no-replay flag.

A post-state export does not prove every authorization-denial path or the transaction/atomicity of the implementation. Final frozen-source review and own runtime replay remain pending; no new runtime, provider or moving-source action was performed. The original basic-process, redaction, native-observer and physical-pending limitations remain unchanged.

`durable-admission-addendum.json` binds the export hash and per-operation checks to the preserved original packet.
