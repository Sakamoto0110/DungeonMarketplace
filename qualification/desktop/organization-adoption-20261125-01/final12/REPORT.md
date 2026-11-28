# Revision12: physical organization and bounded NekoLib adoption

Revision12 physically organizes the authored C# tree, corrects two reproduced adapter/telemetry findings and shares the Locker cell command. The exact new Release passed the focused checks below. Independent acceptance belongs to the judge; earlier revision11 and full-demo verdicts retain their own scopes.

The publication is `C:\Users\Nekovih\dev\DungeonMarketplace\work\desktop-publish\fresh-demo-delivery-20261125-12`. Source, tools and tests are frozen; all owned runtimes/providers are closed. The normal launcher now defaults to this publication and reopens the existing prepared fresh installation without initialization, seeding or resetting. Qualification used the separate retained `functional-catalog-20261125-01` fixture, not the owner's prepared installation or a judge fixture.

## Exact identities

| Artifact | SHA256 |
|---|---|
| Desktop executable | `05D0ED9FC26EDE382F502D49C0268AB1056FD920916C8241E5F14F882189D322` |
| Desktop DLL | `3386DB1F3BE847259EFEB5D77324F3F25C71264EA91000E69F824D1FA8057552` |
| Source manifest:171 files | `CB523DD75FFC98387502B9CA51F00BAB4F9129B3EF5A7FE02D0035CD4581BD5C` |
| Publication manifest:76 files | `BA6DE8986E8426785CB63B8F90BF0A17D8193FDDA30DF472FF5E734848ADD456` |
| Reviewed source archive | `B29FB9F738E7A0B4002A0C46D92F2FFE22AA9C0395E290224CEFD0E2DCD325B6` |
| Final move ledger | `106B34F96BD46EDAC41D155EA90F0570065495AD0FF10BFDA40106F255C0597D` |

Only the four consumer DLLs differ from revision11's76 published files. No whole-consumer DLL equivalence is claimed after physical splits/type metadata ordering and recompilation. The other72 output files, including pinned dependencies, Host payload and supplied Idle video, are unchanged.

## Physical tree and behavior changes

The baseline98 authored `.cs` files are all accounted for by the ledger. There are now113 authored `.cs` files across eight projects. The ledger contains83 byte-identical moves,13 mechanical split outputs from three original aggregates, four moved files with declared edits, and eight unmoved byte-identical files. Five additional files are bounded qualification/probe source. Namespaces, public/reflection type names and the App/MainWindow XAML pairs stay unchanged. Historical reports and archives keep their original paths; the ledger resolves those paths to live code.

Desktop views are under `Views/Home`, `Spring`, `Locker`, `Account`, `Authentication`, `Idle` and `Staff/{Catalog,Inventory,Diagnostics}`. Presentation controls/view model, runtime composition/observability/supervision, and explicit qualification campaigns are separate. Core contracts are grouped by feature. Persistence is grouped into Stores, Security, Catalog, Inventory, Fulfillment, Wallet, Administration, Devices, Sync and the existing Schema directory. Integrations separates Catalog, Media, Devices and Protocols. Test scenario families and probe helpers have physical responsibility folders. All eight actual projects, including the previously omitted FunctionalProbe and new AdoptionProbe, are discoverable in the solution; Tools and Tests have coherent solution folders.

The four declared edited moved files are:

- `Runtime/Observability/OperationsRuntime.cs`: terminal unit telemetry maps Fulfilled→Succeeded, FailedNoEffect→Failed, Unknown→Unknown. The purchase processing timeline and business outcomes are unchanged.
- `Integrations/Catalog/DndCatalogSource.cs`: effective requests add `Accept: application/json` and `Accept-Language: pt-BR`. The requested `lang=pt-BR`/`lang=en` and spell-level query remain independent.
- `Views/Locker/LockerPage.cs`:25 cells use one `RelayCommand<SlotSnapshot>` with actual `CommandParameter` values. Execute independently rejects null, wrong type, inactive/current-generation mismatch and snapshots no longer owned by the current load. Its CanExecute predicate is constant non-null; no dynamic notification is required. Empty/disabled cells retain their existing selection behavior.
- `Qualification/Campaigns/DesktopCampaign.cs`: one bounded normal DevOFF, read-only qualification route invokes the real Locker command and navigation lifecycle. It does not bypass service authorization or send a purchase/device command.

The normal withdrawal `SerialControllerAdapter.cs` is byte-identical to accepted11, SHA256 recorded in the ledger. Schema SQL and resource names are preserved. No deferred old-installation scenario was investigated or executed; resource identity checks are metadata checks only.

## Scoped validation

| Check | Result and execution basis |
|---|---|
| A01 Physical coverage | PASS:113 on-disk authored files exactly equal evaluated Compile items, without duplicates or bin/obj/work/dependency snapshots. Counts:Core12, Desktop49, Integrations5, Persistence22, tests16, AdoptionProbe4, FoundationProbe4, FunctionalProbe1. |
| A02 Splits/identity | PASS:all98 original source identities bind to accepted11 hashes and final reviewed paths. Mechanical split blocks retain declarations/usings/namespaces; root/judge's early independent review separately checked41 Core declarations, three UI types and19 inventory/catalog members. |
| A03 XAML/resources/pathing | PASS:evaluated Page, ApplicationDefinition, EmbeddedResource and Content identities equal the before inventory for every existing project. Actual final consumer manifest resource names equal11; App/MainWindow pairs remain at root and the existing Schema prefix remains stable. Active launcher/project paths still resolve; historical contract paths use the ledger. |
| A04 Build/normal opening | PASS:final full solution Release x64 build, eight projects,0warnings/0errors. Exact NekoLib1.4.0 packages and net9.0-windows retained. Normal DevOFF opening used the existing separate fixture without Initialize; one passive positive first SHOW was maximized on the target monitor, restore origin2700,-200, DPI96, client1080×1849. |
| A05 Unit telemetry | PASS:actual delivered Release DLLs, synthetic commit observations with three distinct purchase/unit/attempt IDs, dispatch then disposition. Queue drain waited for all matching Disposition checkpoints. Effective snapshots yielded Succeeded/Failed/Unknown with original IDs and linked parents. This proves observer mapping, not a new sale. |
| A06 Effective HTTP | PASS:the actual delivered typed adapter's injected transport handler observed six effective HttpRequestMessages:equipment discovery/detail and level1 spell discovery in each of pt-BR/en. All six carry both headers; each locale query and the two level1 queries are retained. Deterministic response transport; no new live-API/import acceptance is inferred. |
| A07 HardwareEngine/protocol | PASS, experiment only:verified v1.2.1 release emulator over actual COM6↔COM5 and COM3↔COM4. Two concurrent identification callers per board produced four allowlisted identity TX/replies,0actuation,0database commands. Actual transport traces show configure/open/gated write/read and all four ReadAll calls use quietMs50. Exact emulator hash/PID, complete frames, logs and cleanup are retained. |
| A08 QueryBuilder | PASS, experiment only:real ACE and SQL Server through DatabaseGateway and an actual DbSession for each provider. Structured and existing parameterized reads resolve the same persisted ProductId/source key/name/price/approval. Existing SourceKey plus Guid.Empty ProductId returns0rows in both forms. Translated SQL/logical parameters and reversed raw dictionary enumeration are recorded; repeated projection unchanged,0DML/0hardware TX. |
| A09 Typed Locker command | PASS programmatic actual WPF command/lifecycle checks:25cells, one command, exact SlotSnapshot parameters; null/wrong type/cloned stale/inactive/prior-load parameters do not advance selection requests. Valid A4/exemplar loads and Home→Locker reentry pass. Original native running-build screenshot confirms the visible real fixture. A later optional native click was unperformed/unknown after automatic bounded closure; independent native input replay remains the judge's scope. |
| A10 Applicability/closure | PASS own handoff:171source/76publication/archive hashes verified, move ledger and prior bindings supplied. Full selected Local/Remote projections equal before/after. App/Host/emulator0, pending workers0, provider sessions0, no Access sidecar; shared SQL server left running. Independent review is pending handoff. |

The current fixture remains TerminalId `DMP-FRESH-5b726092ef854519`, database `DungeonMarketplace_FreshDemo_5b726092ef854519`. It was created once in the earlier catalog wave. This wave issued no import, registration, approval, price, allocation, replenishment, credit, withdrawal or D10 command. The before/after read-only snapshots compare equal for the full selected Local and Remote projections, including existing accounts/products/stock/movements/history/outbox. Credentials and connection strings are never included.

## Adoption decisions and limits

`RelayCommand<SlotSnapshot>` is adopted in the normal Locker view. The corrected typed HTTP and telemetry adapters remain normal product paths. HardwareEngine together with the consumer IHardwareProtocol is experiment-only; QueryBuilder is experiment-only. No wholesale database rewrite or withdrawal adapter migration was justified by this bounded wave.

HardwareEngine owns transport configuration/copying, opening, serialized command orchestration, protocol build/parse invocation, read quiet period and logging. The caller still owns concrete transport disposal, and the consumer still owns attempt correlation, durable admission/dispatch/disposition journals, eligibility, no-retry policy and retained Unknown holds. Successful identity queries do not prove single-TX dispense/lost/late-ACK behavior. The experiment intentionally does not migrate normal withdrawals. The fixed50ms quiet window is observed at the transport boundary; no additional delayed-fragment experiment was requested or claimed.

QueryBuilder is mutable and remains local to the bounded query construction. The experiment selects existing non-null identity facts and an absent key; it does not claim a new broad null/type/row-limit matrix. Normal parameterized application reads are unchanged.

The passive observer retained6542 global identity-resolution failures from repeated inaccessible unrelated PIDs before exact-path filtering. Positive exact-target first SHOW and maximum-one-primary observations are valid within the documented sampled/asynchronous coverage limits; this is not a claim of gapless global enumeration. The native screenshot is an original unretouched `sky Screenshot.url` JPEG,1080×1872. The helper's later `foreground window did not report a process id` occurred after the60second capture gate had closed the target; fresh selection/CIM then found no target. No successful native cell input is claimed from that attempt.

## Evidence and preserved attempts

- `evidence/final-regressions/result.json`:actual loaded Release paths/hashes, six effective HTTP requests and three unit telemetry snapshots.
- `evidence/final-query.json`:actual ACE/SQL reads, present/absent results, translated SQL and parameters.
- `evidence/identity01.json` and `identity01-closure.json`:four actual COM read-only queries and owned verified-emulator cleanup. Its earlier candidate-path bindings are explicit; the Integration/Core bytes and identity experiment source are unchanged in final12.
- `evidence/final-resources.json`, evaluated before/after JSON and `physical-tree-verification.json`:resource and complete Compile inventory evidence.
- `evidence/native12/`:normal DevOFF smoke, typed command result, native metadata/original JPEG, cleanup and launcher family closure.
- `evidence/observer-tool/run12/native-observation.json`:frozen passive first-SHOW evidence, including raw counter limits.
- `retained-state-comparison.json`, `accepted11-source-binding.json`, `move-ledger.json`, `runtime-handoff.json`:unchanged data, source applicability and closure.

Build02's new-probe compilation mistakes and the failed candidate02 build remain preserved as preparation attempts, followed by clean builds. Query01 passed the provider checks; query02 encountered a probe JSON serialization limitation when a System.Type-bearing logical parameter was serialized wholesale, and query03/final-query use an explicit safe scalar projection. No provider/business failure is hidden. Earlier publication candidates and accepted11 are retained. The historical36, full49, diagnostics41 and actual300second Idle results were not rerun or promoted by this focused wave; unchanged logical-content bindings support continued applicability only within their original scopes.
