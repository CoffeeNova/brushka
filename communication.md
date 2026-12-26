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

## M3 designer answers 2026-12-26T20:16Z

### Q1
Decision: neither A nor B. Keep the agent as committed in f6c8804a and let the service recognize the status that Windows gives the process.

1. Discard your uncommitted change of the agent. `Environment.Exit` outside `.Infrastructure` matches `DirectInfrastructureCallViolations` (`CodeRules.InfrastructureCalls.cs`, `Environment\s*\.\s*(...|Exit)`), also as a method group. The architecture test must not be weakened for this. Ending the process inside the handler also skips the removal of the tray icon, which matters after a cancelled sign-out.
2. `WindowsAgentProcess.WaitForExit` returns `AgentExitCodes.SessionEnding` for two more statuses, as named private constants of the adapter:
   - `0x40010004` (DBG_TERMINATE_PROCESS): your sign-out runs, Windows ended the agent.
   - `0xC000026B` (STATUS_DLL_INIT_FAILED_LOGOFF): a start in a session that is closing.
   Compare them as `unchecked((int)...)`. Source: https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-erref/596a1078-e883-4972-9bbc-49e60bebca55
   `SessionAgent` stays as it is. The agent still exits with code 3 by itself when Windows gives it the time.
3. Tests, integration (`WindowsAgentProcessTests`): `WaitForExit_ReturnsSessionEnding_WhenWindowsEndsProcessAtSignOut` with both statuses; exit code 1 stays 1.
4. Result: after a sign-out one 30 s pause. While an application holds the sign-out for longer, one attempt every 30 s instead of the fast series; it fails at once and shows nothing. After a cancelled sign-out the agent is back within about 30 s.
5. ADR-0005: correct the sentences on code 3 (now lines 102 and 114) to this behavior, with the measured statuses and the build number. A child can produce these statuses as well as code 3, so the accepted limit stays the same.
6. Spec: we share this worktree and you have unpushed commits, so I do not commit here. Please change it with your fix: section "Sign-out", items 1, 5, and 6, and the row "No restart at sign-out" of the test table.

Then repeat on the VM: Start menu sign-out, `logoff`, restart, a held sign-out that is confirmed after more than 30 s, a cancelled sign-out, and two children with one signing out. Blocking question only if a start is logged after a sign-out that nothing holds, or if a cancelled sign-out does not bring the agent back.
