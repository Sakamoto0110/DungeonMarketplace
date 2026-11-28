# Controller connection configuration

## Behavior

In Supervision, Configure controllers replaces the previous immediate connection-check action. It opens StaffControllerConfigurationPage, a transient NekoLib PageView with RequireRole("Operator"). Back and Cancel return through normal navigation history to Supervision. The shell keeps the Supervision menu item highlighted.

Spring (PCB-A) and Locker (PCB-B) each have an independent transport selector: TCP (host and port), named pipe (local pipe name), or serial (COM port, fixed 115200/8N1). The existing dark control theme and hidden-scrollbar layout are reused. Serial defaults remain COM6/COM3; TCP defaults are 127.0.0.1:5001/5002; named pipes default to pcb-a/pcb-b.

Save validates required fields, port bounds, endpoint uniqueness and the live session/persisted account at Operator or higher. Only then does it atomically write controller-connections.json in this installation's existing data directory. Cancel and Back do not write. Saved settings are applied when Marketplace is reopened; live connections are not swapped underneath an admitted withdrawal. The emulator remains manually opened and must use matching endpoints/transport. The existing verified-release PID/path binding remains required; Start.cmd supplies it.

The adapter now constructs the public NuGet NekoLib.Devices TcpCommTransport, NamedPipeCommTransport or SerialCommTransport. Frame codecs, per-board ordering, uncertain-operation handling, cooldowns, stock, credit and original reservations were not changed. Existing default serial journals retain their paths. Other endpoints retain separate hashed journal paths; no previous journal is deleted or overwritten to clear uncertainty.

## Focused validation

- Release build: zero warnings/errors. Compact publication succeeded with the two previously documented qualification-only IL3000 warnings.
- Actual WPF via the existing disposable MCP: operator entry; required COM rejection; TCP port 0 rejection; valid save with Spring TCP/Locker named pipe; draft change followed by Cancel; reopening retained the saved port 5001 rather than discarded 5019; Back to Supervision; guest NekoLib route guard refusal. Twenty-one calls passed across initial and functional scripts, plus graceful close. One earlier script used the nonexistent tool name market_field and received McpProtocolException before any edit; its evidence is retained. The corrected script used market_set_field with the same correlations.
- Native visual capture: controllers-native.jpg, 1080 x 1872, monitor containing (2700,-200), both controller cards, centered form and Save/Cancel visible. This capture is from the loose candidate with the same page implementation; it does not claim single-file MCP qualification.
- Public transport identity requests, both PCB protocols, passed over real loopback TCP and named pipes against isolated official release-emulator processes. Configuration save/load round-trip passed for both. Only SYS ID / GET_INFO were sent; zero light/motor/lock commands, stock or credit writes.
- Serial identity did not succeed against the owner's already open emulator. That process was started without --serial or --power; no mode/power change or restart was imposed on it. This is a failed current serial attempt, not new serial success evidence. Previous serial qualification remains historical with its own scope.
- Existing owner data, protected keys and the manually opened emulator were preserved. No shared SQL stop or old-installation maintenance work was performed. The 1.4 baseline is unchanged.

Evidence: qualification/desktop/nekolib-2-migration-20261128-01/controllers01. TCP and named-pipe checks use the official v1.2.1 emulator binary; only public docs, XML, metadata and release binaries were consulted for external projects.