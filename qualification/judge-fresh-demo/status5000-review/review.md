# Scoped review: five-second indication and receive failures

## Disposition and identity

**PASS within the assigned saved-evidence scope, with capture corrections and final gates below.** The records support Spring green at 5000 ms with ACK-based pacing, a separate automatic red status phase after a proven zero-byte failure, observer-independent behavior, and distinct warning/error presentation without releasing uncertain-outcome holds. This is not final demo acceptance or a judge runtime replay.

The latest owner decision authorizes Spring normal and error indication at five seconds; Locker normal remains 7.5 seconds. Error indication may replace the prior LED timer with a new five-second phase. The earlier green 2500/7500 packet retains its historical scope; its earlier pending-red decision is superseded by that explicit direction, not silently rewritten. This review does not claim preservation of the old absolute expiry.

Reviewed only the four assigned `functional06-status5000-native-attempt02`, `functional06-status5000-observers-absent01`, `functional06-receive-no-reply01`, `functional06-receive-io-error01` packets and `qualification/core-data/status-five-focused-20261125-01/results.json`. All four identify `fresh-demo-status-phase-candidate-03/DungeonMarketplace.Desktop.exe`. No moving source, build, live UI, provider or runtime was accessed. Exact final source/publication binding and own replay remain pending.

`evidence-review.json` binds 182 packet files, 17 native images and the focused results by SHA-256. I inspected all 17 images and independently decoded the 42 lifecycle rows, reconciled every reported board counter with raw frame purposes/lengths, and validated all 20 B frames' headers, lengths and CRCs. These are saved worker native captures plus my independent image/hash/byte analysis. The WPF application stage logs are not independent native first-SHOW evidence.

## Spring normal and pacing

The three normal S1 TXs independently decode to `LIGHT[0] 0x00FF00FF true 5000;`, each followed by its matching `OK;` ACK. The next TX follows the preceding ACK by 5064.7166 ms and 5060.2596 ms in UTC. Recorded monotonic deltas 50647166 and 50602595 correspond to the reported 5064.7166/5060.2595 ms values; the UTC difference is only 0.0001 ms for the second interval. Both exceed the five-second budget.

The three fulfilled units cost 99 each: wallet 821 to 524, posted purchase total 297, held 0. S1 was OnHand 6 before this purchase; the next packet reopens it at 3 with the same user/slot identity. No status TX is attributed to this three-unit purchase.

## Automatic red, separate physical writes and finance

After an explicitly admitted ZERO-BYTE failure before withdrawal transport, normal Spring actions record first-unit `RejectedBeforeSend`, release the other two units, and post/hold zero credits. In the main packet the wallet stays 821 and S1 OnHand stays 6; in the observers-absent packet the wallet stays 524 and OnHand stays 3. Both create the expected failed purchase history and reservation/release revisions; this is not a claim that no durable event or row changed.

Each failure produces **zero withdrawal TXs and one real status LED TX**, `LIGHT[0] 0xFF0000FF true 5000;`, correlated to the original attempt and a separate signal ID. Native A frames show off, red, then off. A status write uses the existing physical LIGHT command; its separate domain counter does not turn it into a non-physical operation. This capability is evidenced on the verified emulator composition, not qualified physical PCB hardware.

The complete main lifecycle reconciles as follows:

| Board | Withdrawal TX | Status TX | Probe TX | TX bytes: withdrawal/status/probe | RX bytes |
|---|---:|---:|---:|---:|---:|
| A | 3 | 1 | 1 | 90 / 30 / 7 | 76 |
| B | 0 | 2 | 5 | 0 / 28 / 35 | 759 |

Thus six LED writes occurred across the complete main scenario, three withdrawal and three status writes. Probes are separate. The main scenario also contains a real three-unit purchase; its total finance is not zero. The zero-finance finding applies to the failure/status phases. Saved consumer wallet/stock/history observations support this scope; these packets do not contain an independent full Access/SQL ledger/event-set before/after export.

The admitted signal delayed 5.5 seconds past its dispatch deadline returns `SignalExpired` and adds no status TX. This supports refusal of a stale queued signal at the actual wire gate.

## B amber and new red expiry

B address 2 receives two existing LED_SET frames: amber `FFB84DFF`/5000, then red `FF0000FF`/5000. They are genuine additional physical LED writes, tagged `StatusSignal`, not new wire opcodes or purchase withdrawals. GET_STATE independently decodes amber/4937 ms, then red/4954 ms. After the prior amber expiry, another read still shows red/688 ms, and the final read shows off/0.

This is direct evidence that the new red phase **replaces and extends past the prior expiry**, as now authorized. It is not evidence of an unchanged absolute expiry. Native frames agree with amber to red to off. This explicit clean-link diagnostic also does not mean an uncertain/dirty link may be recolored.

## Receive-boundary faults, held funds and D10

Both receive cases contain one green 5000 ms withdrawal TX and a genuine raw `OK;` RX. The saved scenario explicitly injects loss/I/O after those bytes are recorded, before the normal decoder accepts them. This is not an emulator-silence experiment.

| Case | Presentation and physical outcome | Wallet during uncertainty | Original-hold reconciliation |
|---|---|---|---|
| NoReply | CommunicationWarning, amber; result stays Unknown | Posted 524, held 99, available 425 | Retained ACK resolves the original attempt; posted 425, held 0, S1 3 to 2 |
| I/O | ConfirmedError, red connection failure; result still Unknown | Posted 425, held 99, available 326 | Retained ACK resolves the original attempt; posted 326, held 0, S1 2 to 1 |

Each lifecycle has exactly one withdrawal TX, zero status TXs and no later TX after the failure/reconciliation. A remains quarantined. Explicit status bypass is denied; missing-evidence resolution is denied; an ordinary customer cannot use the color request as refund/evidence. Recorded raw result codes are retained in the JSON packet without substituting color for an outcome.

D10 uses original price 99 and the same original attempt. Resolution replay returns the identical resolution ID/data, without an additional frame, debit or stock decrement in the saved state. The red/amber display did not itself release the hold or establish fulfillment.

## Optional observers and focused regression

With optional observers present and absent, actual COM/release-emulator packets give the same zero-byte failure result: zero withdrawal TXs, one red status TX, zero posted/held total and unchanged OnHand. The absent packet's native off/red/off frames agree. Both actual emulator runs still have `DevelopmentToolsEnabled=true`; they do not by themselves prove a development-disabled constructor.

The separate focused results are complete and report 9/9 passed, SHA-256 `6B260B53994E791D0E07958F55CC1C0266B4E58E2888FFE27DB61DA5E5CF0260`. S01 independently records the development-disabled normal path with substitute indicator capability: zero observer callbacks versus 12 callbacks yield the same zero-withdrawal/one-status result. Its authority/idempotency/expired and queued/newer-unit cases remain substitute evidence with accelerated clocks, not native/emulator observations.

The other focused rows retain their declared scopes: real ACE/dedicated SQL with substitute board/catalog where used; actual paired COM with explicit scripted peers for receive, partial purchase/D10, ACK-local-commit gap and GET_STATE validation. Invalid state responses return null/quarantine with no LED writes; SQL is provisioned but unused in transport-only cases. These reported regressions are useful complementary evidence, not my own execution, the complete 49-case matrix, or physical hardware qualification.

## Native capture corrections

All originals remain bound and unmodified. Hash agreement does not guarantee that a named window's pixels are unobscured.

- `a-before-auto-red.jpg` contains another foreground application. Use `a-before-auto-red-reselected.jpg` for the genuine A-off baseline.
- `a-normal-green5000-expired.jpg` is still green during the third unit. It is not expiry proof.
- `a-normal-green5000-off-confirmed.jpg` has A LIGHT[0] fully covered by B. Despite the original erratum's pointer, it does not establish A-off.
- `a-normal-green5000-off-visible.jpg` is the unoccluded later A-off observation. Its SHA-256 is `09BAD4714B1C711C104617BCC86D1406C1614474C7A6187DD6E1058F223A4E29`.
- NoReply's 933 by 893 Account image is restored/cropped and supports its visible amber warning and hold only. I/O's full 1080 by 1872 maximized Account image shows the red message while explicitly retaining physical uncertainty and the hold. The NoReply frame is not whole-layout/maximized proof.

A has no LED state readback. Its images bound visible phases, not the exact off instant. B state queries and images are consistent with the new phase timing without measuring exact physical expiry.

## Saved closure and remaining gates

Saved launcher families are A/main 30712 / Host 4104 / emulator 38844; observers absent 41860 / 1744 / 33740; NoReply 26808 / 42140 / 38972; I/O 39500 / 25392 / 8492. Each initial application exits 0, has no saved remaining exact family, and its emulator is stopped after application/Host family closure. Application cleanup records zero workers/provider sessions before shutdown. Detailed operations-cleanup exists for main/NoReply/I/O; the absent packet supplies application/launcher closure without that separate file.

These are saved closure records for those four families, not a fresh live process inventory or a statement that the owner's later capture family is closed. Final source/output freeze, final applicable matrix, own replay and final acceptance remain pending. No opacity cause or physical hardware safety claim is made. Earlier evidence was preserved; older-installation maintenance remains deferred and excluded.
