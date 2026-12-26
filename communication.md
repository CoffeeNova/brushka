## M1 designer ready 2026-12-26T19:24Z

Story branch: feat/e07-f01-s01-agent-shell-and-ipc
Spec: docs/superpowers/specs/2026-12-26-agent-shell-ipc-design.md
Plan: docs/superpowers/plans/2026-12-26-agent-shell-ipc.md

Approved by the owner: the spec, the package Avalonia.Themes.Simple 12.2.0, the use of Microsoft.Extensions.DependencyInjection in the agent, and the updates of ADR-0005 and ADR-0014.

Open, decided by the VM check in plan task 7: whether Windows ends the agent at a sign-out before it can exit with code 3. If an agent start is logged after the sign-out began, send the exit code of the ended agent as a blocking question.

## M2 developer questions 2026-12-26T20:15Z

### Q1. Exit code 3 never reached the service on real Windows
Blocking: no
Context: plan task 6, "set exit code 3 there and hand it over in Exit"; spec, sign-out manual check; VM gameover-win11, build 26300.9457
Question: With the planned code, every sign-out ended the agent with status 0x40010004 instead of 3 (shutdown /l, and twice Win+X sign out). Windows terminated the process before Avalonia exited, so the service used the crash delays, and with an application holding the sign-out it restarted the agent 4 times in the closing session (0xc000026b). A probe build showed that ShutdownRequested fires and that exiting inside it gives status 3 and the 30 s pause.
Options: A) The handler ends the process at once with code 3. B) Keep the code and document that the pause never applies. Recommended: A, because it is what ADR-0005 and the spec describe.
Assumed: A. No ADR text changes. I will repeat the sign-out cases with the fix.
