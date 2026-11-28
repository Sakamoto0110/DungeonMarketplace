# Early read-only review — authorized Accounts creation and browsing

Status: preliminary review while the sole implementer retains product/runtime ownership. No judge app, provider, fixture, build or business command was started. No final14 verdict is assigned; draft UI/continuous scrolling and public-origin restoration remain outside this completed source pass.

## Reviewed boundaries

The review covered current consumer `Administration/Marketplace.Accounts.cs`, Identity/Wallet contracts, the existing persisted-role authorization and operation replay helpers, transaction/event projection code and the new `Scenarios.AccountCreation.cs`. Public signup still commits Role.Common and its fixed1,000-credit Welcome. Staff provisioning behavior and previous-installation maintenance were not investigated or executed.

No material issue was found in this bounded pass:

- CreateAccount validates typed fields, defined target role and nonnegative Int64 initial credits. It authenticates the current persisted actor at Administrator minimum before expensive password hashing, then rechecks identity/role ceiling inside the atomic write. Cached navigation/session roles do not authorize creation.
- The HMAC operation fingerprint includes original actor identity, trimmed personal name, canonical username/email, exact password, target role and initial credits. The existing replay helper rejects a different fingerprint; exact replay returns the original account without touching streams, audit or outbox. This review does not treat a salted password hash alone as the idempotency fingerprint.
- Account, operation record, optional InitialCredit, audit and outbox changes use the same existing serialized Access transaction. Zero emits no ledger row; a positive amount emits the unique initial:user effect with the persisted actor. The event/audit transaction is created before the same commit and rolls back on precommit cancellation.
- Personal names may repeat; canonical username/protected email checks retain uniqueness, supplemented by the existing store constraints/gate. The input DTO excludes email/password from ordinary JSON serialization and string formatting. The service deliberately constructs a keyed in-memory fingerprint rather than serializing the request to logs/events. Account projections contain permitted identity/role fields and omit email, salted verifier and password. Audit text is constructed from non-secret typed role/amount values.
- BrowseAccounts requires persisted Administrator authority and returns AccountSnapshot rather than credential rows. It sorts by canonical unique username, reports total population and exposes bounded internal batches plus focus positioning. This is an internal retrieval contract; the later human request removes the visible pager. The14-row core example cannot by itself prove a complete continuous list above200 rows or search/lifetime fences.

## Reviewed implementer execution

`qualification/core-data/accounts14-core01/results.json` reports exactly two completed cases, B02-WELCOME and B03-ACCOUNT-CREATE, on real ACE16x64 and a real dedicated SQL database. Board/catalog/clock substitutes remain declared where those dependencies are exercised; no serial or native UI proof is claimed.

The new case source and result cover anonymous/Common/Operator denial for create/browse; Administrator target ceiling; defined-role/negative-credit rejection; allowed Administrator and Superuser target roles; zero, default1,000, custom37/42 and Int64 maximum amounts; preservation of the actor's session; four concurrent exact replays; amount/actor operation conflicts; canonical username/email duplicates and public duplicate signup; fixture-only persisted actor demotion against a stale capability; precommit rollback of account/credit/operation/audit/outbox; same-request recovery; typed audit and transaction correlation; privacy of serialized DTO/event projections; real SQL convergence and repeat synchronization; and role/wallet/login persistence after reopen.

The fixture-only persisted-role mutation is qualification setup, not a new account role-edit feature. The results retain their own two-case scope and are reviewed implementer evidence, not new judge execution or a cumulative campaign count. Final artifact binding, larger continuous-list coverage, native role/modal behavior, input validation strings and final cleanup remain required after freeze/transfer.
