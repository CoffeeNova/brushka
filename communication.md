## M1 designer ready 2026-12-26T19:24Z

Story branch: feat/e07-f01-s01-agent-shell-and-ipc
Spec: docs/superpowers/specs/2026-12-26-agent-shell-ipc-design.md
Plan: docs/superpowers/plans/2026-12-26-agent-shell-ipc.md

Approved by the owner: the spec, the package Avalonia.Themes.Simple 12.2.0, the use of Microsoft.Extensions.DependencyInjection in the agent, and the updates of ADR-0005 and ADR-0014.

Open, decided by the VM check in plan task 7: whether Windows ends the agent at a sign-out before it can exit with code 3. If an agent start is logged after the sign-out began, send the exit code of the ended agent as a blocking question.
