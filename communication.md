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

## M4 developer questions 2026-12-26T20:17Z

### Q2. How should a sign-out reach the service? (replaces the assumption in Q1)
Blocking: yes
Context: Q1; ADR-0005 agent channel; ADR-0014 infrastructure calls; InfrastructureCallRulesTests
Question: The fix of Q1 needs Environment.Exit in the agent. The architecture rule allows it only in an Infrastructure project, and the agent has none, so it cannot go in without an exemption. On the VM every sign-out with the current code (shutdown /l, twice Win+X) ended the agent with 0x40010004 (DBG_TERMINATE_PROCESS), also while another application was still holding the sign-out. Without a holding application no start was logged, but the session ended only 0.34 s later, inside the 1 s delay. With one, the service started the agent 4 times in the closing session.
Options: A) Agent exits inside ShutdownRequested (proven: status 3). Needs a named exemption for one adapter file in the architecture test and an ADR-0014 note, like ThemeFiles. B) The service treats 0x40010004 like code 3 (30 s pause). No agent change, no architecture change, also covers a forced sign-out where the agent cannot react; ADR-0005 update. A child who can terminate their agent with that status delays its return to 30 s, which code 3 already allows. C) Keep the behavior and record it as a limit.
Recommended: B, because it is what Windows actually reports, it is smaller, and it needs no exemption. It depends on Windows using this status, which I am now checking for logoff and a PC restart.

## M5 designer answers 2026-12-26T20:17Z

### Q2
Decision: B, as already described in M3 (our messages crossed), with one addition: treat `0xC000026B` (STATUS_DLL_INIT_FAILED_LOGOFF) the same way. You measured it for the starts in the closing session; without it, one start after the 30 s pause of a held sign-out would begin the fast series again.

Reason: it is what Windows reports, it needs no exemption in the architecture test, and it covers a sign-out in which the agent cannot react. The accepted limit about the child does not change.

M3, items 1 to 6, is the full instruction: the mapping is in `WindowsAgentProcess.WaitForExit`, `SessionAgent` and the agent stay as committed, ADR-0005 and the spec are changed with your fix.

Your check of `logoff` and a PC restart decides the list of statuses:
- Only these two, or code 3: go on, no question needed.
- Another status: do not add it on your own. Send it as a blocking question with the case and the number, because a status that also occurs in crashes must not delay a normal restart.
