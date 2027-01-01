# E08 Anti-tamper

Goal: a child with a standard Windows account cannot bypass limits with common methods, and parents learn about attempts.

Architecture: [security](../../architecture/security-and-privacy.md) section 3.

| ID | Feature | Description | Release | Priority | Depends on |
|---|---|---|---|---|---|
| E08-F01 | IPC hardening | Pipe ACL, client path and signer validation, agent commands limited to requests | MVP | Must | E07-F01 |
| E08-F02 | Clock and time zone tamper detection | Detect wall clock jumps and time zone changes, ignore them for accounting, report events | MVP | Must | E06-F03 |
| E08-F03 | Service protection | Service DACL, recovery, Safe Mode registration, uninstall reporting | MVP | Must | E06-F01 |
| E08-F04 | Tamper events and alerts | Report events to the server, show in the panel, email parents | MVP | Must | E06-F06, E11-F02 |
| E08-F05 | Device silent alert | Alert parents when a paired device has not synced for a configurable period | MVP | Should | E04-F03, E11-F02 |
| E08-F07 | Bypass test suite | Checklist of bypass attempts from the security doc, scripted where possible on Windows VMs, run before each release | MVP | Must | E06-F04, E08-F01 |

Notes on E08-F01: the pipe ACL and the process ID check exist since E07-F01-S01; the path and signature of the agent and a limit for its message rate are open. The agent runs with the unfiltered environment of its user, so a child can change its behavior, for example through `DOTNET_` variables. A valid path and signature of the agent do not prove that its behavior is unmodified ([ADR-0005](../../architecture/decisions/0005-windows-client-service-agent.md)). The limit must also cover reconnects, because the agent process can connect and disconnect in a loop and make the service use CPU. An unexpected exception in one channel stops the service for all sessions, so every story that adds a message type from the agent also adds hostile-input tests for it.

Notes on E08-F05: an administrator can reset the pairing on the PC without telling the server (E07-F07-S01). Such a PC is found only because it is silent, so the alert must cover it.

Notes on E08-F06 (Binary hardening): dropped, the ID is not reused (owner decision of 2027-01-01). Obfuscation protects nothing while the source code is public. Native AOT is decided by E06-F01-S03 for other reasons, and secrets in binaries are forbidden anyway.
