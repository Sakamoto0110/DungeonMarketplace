# T00 read-control evidence and limits

Scope: author of `contracts/` and `qualification/contracts/` only. Session profile reports `danger-full-access`, unrestricted filesystem/network, approval policy never. Instructions forbid external project source; those instructions are not an OS deny boundary. Source access to new DungeonMarketplace files is allowed in assigned scope.

Platform already performed the synthetic forbidden-path canary: `C:\Users\Nekovih\dev\DungeonMarketplace\qualification\platform\canaries\results.json`. Coordinator reported reads bypassed the designated boundary without deny/independent audit. T00 references that observation rather than duplicating a broad experiment. A separate T00 allowed-doc marker read is recorded in `canaries/docs-read.json`.

No external source is used as a canary. No ACL/global permission/audit change, source read, decompilation, connector probe or broad host scan is part of T00. No complete native-process/file-tool/network/connector audit exists. T00 command outputs are self-collected, not independent security events. A permitted docs read proves that one path/method/time worked; it does not establish restrictions elsewhere. Arbitrary code execution with readable assemblies cannot prove universal absence of decompilation.

Verdict: **UNKNOWN for complete read compliance/audit coverage and NOT ESTABLISHED for preventive isolation**. The observed canary failure is a control gap, not evidence that a real forbidden source was accessed. No universal COMPLIANT claim is made. The coordinator selected one code executor with checkpoints and later independent consumer review; strong containment would require an independently restricted identity/VM and tested narrow routes before claiming it.
