# Direct controller connections

## Problem and correction

Release 0.1.0 constructed its controller adapter only when the launcher supplied an emulator PID. The launcher also matched an exact bundled executable path. Opening the EXE directly, or running an emulator elsewhere, therefore never attempted the configured endpoints. Separately, the PCB-A identity check accepted only the full-board layout and rejected the documented simplified layout. A fresh journal also incorrectly required the emulator to have started within the previous 60 seconds.

The runtime now always constructs the adapter from the persisted controller settings. A consumer connection session establishes readiness through the documented typed identity, without an emulator PID, process age or launcher. Emulator release verification remains separate and applies only to the emulator diagnostic panel. PCB-A accepts the two explicitly documented ASCII/1.1 capability strings; other versions and capabilities remain rejected.

`Start.cmd` is an optional convenience which selects the existing data directory. The EXE defaults to the same `demo-data` directory. Neither route resets the installation. Controller configuration includes an authorized **Testar conexões** action; saved endpoint changes still take effect after reopening.

## Uncertainty boundaries

A clean journal can be reopened under a new consumer session. TCP/pipe identification that failed while reading its identity can be attempted again on a new transport stream, so a late reply from the previous stream is not consumed. A dirty actuation, diagnostic, status-signal or unreadable journal is not rearmed by a new connection session. Its original attempt and reservation remain available for the existing authorized D10 reconciliation. No automatic withdrawal resend was added. Serial read-only uncertainty retains its stronger external-session requirement.

## Validation

- `fix-direct-codecs-1130-01`: full and simplified PCB-A identity at every split boundary; wrong version, channel count and LCD capabilities rejected; existing binary/CRC/sequence checks passed.
- `fix-direct-connections-1130-01`: official hash-verified emulator 1.2.1, real TCP and named pipes. Both boards identified with no PID/path argument or launcher proof, then reopened against the same clean journals. Failed-readiness journal recovery passed. Synthetic dirty actuation journals were preserved byte-for-byte and blocked all probe/LED/withdrawal writes. No ACE, SQL, serial driver, physical withdrawal or credit mutation was exercised by this test.

- Official emulator 1.3.0 ZIP verified against upstream SHA256 `847b1a7101386d5df0fb423e841359e247718f4062af423a3aaa624b60997d88`. Its simplified PCB-A and PCB-B both identified over real named pipes and TCP, with two clean consumer sessions per transport and zero LED commands.
- The actual WPF runtime started without `--emulator-pid`. Seven disposable-MCP calls passed, including operator login, controller navigation, the real **Testar conexões** action reporting both boards connected, refusal to test unapplied form changes, and normal close. Only a marked development fixture was used for MCP.
- The compact EXE was opened directly with **no arguments**, against the existing prepared installation and its saved TCP endpoints 5001/5002. The manually started official 1.3.0 emulator was in a different directory and already 93 seconds old. Both board journals established a new clean consumer session. Protected installation/key files were preserved; no initialization or reset was invoked. The local EXE SHA256 is `c3d5ec58d73ae78c6790e96ca6f0c159298215805d8032f0e7f5a984fd295e29`.
- The portable solution built with zero compiler warnings/errors. Compact publication retains the two existing IL3000 warnings in the disabled-by-default qualification bridge. Locked restore succeeded and every direct/transitive NekoLib package resolved to 2.0.0.
- Native visual capture is **pending**: after selecting the WPF window, the Computer Use helper failed with `encode capture bitmap failed: window crop is outside captured monitor`, including the bounded retry. No unrelated desktop screenshot is included as visual evidence. The functional WPF/MCP and delivered-EXE checks above passed independently of that capture failure.

Fault injection is not yet publicly released and is not a dependency of this fix or its validation. No emulator or NekoLib implementation source was read. Physical serial, withdrawal actuation, full business regression and old-database migration were outside this bounded connection fix.
