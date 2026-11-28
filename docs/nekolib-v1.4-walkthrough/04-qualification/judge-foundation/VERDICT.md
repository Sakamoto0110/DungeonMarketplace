# Independent foundation verdict

Date: 24 November 2026. Reviewer: `/root/independent_judge`. Scope: closed `dmp-contracts/1.1.0` delta and T01 foundation only.

**Verdict: PASS for the T01 foundation. The additive T00 read surfaces are accepted as Built only. No blocking defect was found within this scope. This is not application, financial, physical or release acceptance.**

## Independently verified

All 27 source/build files, 69 qualified published files, 45 final-probe files and 44 retained qualification artifacts match the implementation packet's recorded SHA-256 and sizes before and after replay. The original T00 snapshot remains 11/11 unchanged. The file list represented by the owner's source snapshot `9B6AF5F52331A9565FC657C99DAD102FDFBCF335FB2139AD96ED39C05E907018` therefore matches exactly. The reviewer also recorded an independently canonicalized source identity `534CCF833021DC5536F8DC24EE03C02B799634ADBBEBECC90F12376D5D4397E3`, using sorted exact relative path, byte length and uppercase SHA-256 joined with LF. These are different aggregation formats, not different file contents; no undocumented aggregation algorithm was assumed.

The executable project directly references fourteen applicable NekoLib modules plus Watchdog.Host at exact `[1.4.0]`; Navigation.WinForms is absent. Provider pins are `[9.0.23]` and `[7.1.2]`. The only ProjectReference is the new consumer Core. SDK 9.0.319, x64/win-x64, WPF net9.0-windows, automatic Sidecar properties, official NuGet-only configuration and lock targets were checked. The final build log records zero warnings/errors. The reviewer did not rebuild, restore or republish.

Reflection on the new consumer's own compiled Core DLL confirmed GetExemplarAsync, FindAccountsAsync and GetCreditFlowAsync, plus CreatedUtc, UpdatedUtc and authorized/posted/held purchase totals. The compiled DLL SHA-256 is `7B466F2622D1C710AC7E323528636A64861FC8125038795EC824478EDFA66003`. This confirms declarations, not role enforcement or persistence behavior.

## Replayed real dependencies

| Check | Independent result | Evidence |
|---|---|---|
| ACE | PASS: real ACE 16 x64, new disposable accdb, NekoLib.Data commit/affected-row count, reversed dictionary order, repeated positional parameters, asymmetric 19/71 values, insert/update rollback, duplicate rejection and reopen | providers-replay-01/providers.json |
| SQL | PASS: real 16.0.4265.3, existing dedicated fixture DB/login, NekoLib.Data transaction/rollback/parameters/duplicate checks; sysadmin=0, db_owner=0, CREATE TABLE=0 | providers-replay-01/providers.json |
| Published WPF | PASS: exact published consumer PID 36500, distinct Host PID 31352, .NET 9.0.22/x64, automatic attachment, genuine ping/status with matching child PID | wpf-replay-01/application-smoke.json |
| First appearance | PASS: external EVENT_OBJECT_SHOW at physical (2700,-200), DPI 96, HWND 462406, maximum one visible primary window | wpf-replay-01/external-window-and-cleanup.json |
| Unavailable Pipes | PASS: bounded failure in 272 ms | wpf-replay-01/application-smoke.json |
| Shutdown | PASS: consumer exit 0, cleanup before detach, zero consumer/Host remaining; independently checked again after replay | wpf-replay-01/application-cleanup.json; integrity-after-and-cleanup.json |
| Evidence reuse | PASS: second invocation against the already populated judge run directory refused before launch, exit 1, all previous evidence hashes unchanged | reused-directory-negative.json |

Commands ran from `C:\Users\Nekovih\dev\DungeonMarketplace` using the existing final probe:

```powershell
& .\tools\DungeonMarketplace.FoundationProbe\bin\Release\net9.0-windows\win-x64\DungeonMarketplace.FoundationProbe.exe providers C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-foundation\providers-replay-01 C:\Users\Nekovih\dev\DungeonMarketplace\work\foundation
& .\tools\DungeonMarketplace.FoundationProbe\bin\Release\net9.0-windows\win-x64\DungeonMarketplace.FoundationProbe.exe wpf C:\Users\Nekovih\dev\DungeonMarketplace\work\foundation\publish\t01-final-20261124-02\DungeonMarketplace.Desktop.exe C:\Users\Nekovih\dev\DungeonMarketplace\qualification\judge-foundation\wpf-replay-01
```

The final command was repeated once against the same populated output directory solely for the no-launch/no-overwrite negative. Only one WPF run launched a window. No serial actuation, emulator, upstream 168-scenario campaign, crash/hang campaign or other product was run. No owned process remains. Synthetic provider rows and one disposable accdb are retained for reproduction. Protected fixture credentials were reused without printing/resetting them. Shared SQL remained running.

## Contract and progression gates

The delta assigns both schemas/repositories/sync to the same Core/Data owner and prohibits a Desktop database side channel. The inherited D10 role/evidence/original-hold/original-price/no-resend rules and admin/superuser refund boundary remain intact. The candidate persistence seam clearly states that commit DTO fields and physical business DDL are still unimplemented and must be completed in the same owner's T03/T06 packet. It is not an executable persistence contract yet. The FoundationProbe table cannot satisfy that business gate.

The coordinator may advance the same owner to T03/T04/T06. Before admitting real actuation, that wave must establish actual local account/grant/hold/settlement/audit/outbox atomicity, DB uniqueness/affected-row behavior, authorization, key lifecycle, recovery without resend and SQL receipt/projection replay. No current result authorizes skipping these gates.

All full F01-F15, B01-B07, X01-X17 and ten synchronization acceptance cases remain open. Host crash/forced-exit/hang replacement and short-stall/modal negatives remain untested. No API import/cache/offline product behavior, end-to-end sale or COM acceptance is established. The external Idle video and the previously recorded policy/data/artwork decisions remain pending. No substitute was used to close a real-dependency check.

## Evidence and access limits

This review read only new DungeonMarketplace sources/contracts/evidence and allowed package metadata; binary files were hashed for integrity, not decompiled. It did not change consumer source, shared build files, prior evidence or dependencies. Prior failed attempts remain present and unchanged. The worker's bounded exact-secret scan was reviewed as retained evidence; it was not promoted into a universal redaction proof.

Preventive isolation remains NOT ESTABLISHED. Complete independent read-audit/compliance coverage remains UNKNOWN. A passing consumer review does not establish containment or absence of unobserved third-party reads. No new canary, ACL/SACL, global policy or infrastructure shutdown was introduced.

Closure: no active reviewer tool session, background writer, child agent, watcher, job, consumer, Host, emulator or serial session remains after this packet is saved.
