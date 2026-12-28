# Manual regression before a release

What a person or an agent checks by hand before a release, because no automated test covers it. This page only links to the steps.

## What to run

| Part | Run | Where |
|---|---|---|
| Whole path: panel, server, and PC | The M1 scenario. Not written yet: [E01-F03-S05](../../backlog/epics/E01-platform.md) | [Windows test VM](../windows-test-vm.md) |
| Windows sessions, agent, and time accounting | All cases of the [Windows sessions checklist](windows-sessions.md) that need no sleep | Windows test VM |
| Sleep and wake | Cases 10, 29, and 41 of the [Windows sessions checklist](windows-sessions.md) | A real PC: the VM has no sleep states |
| Start, stop, and restart of the Windows service | All cases of the [service host checklist](windows-service-host.md) | Windows test VM |
| Web panel | Every scenario in [e2e/web](e2e/web/) whose status is not `Automated` or `Retired`. [E15-F03](../../backlog/epics/E15-e2e-scenarios.md) automates them | Browser, with the [panel host](../server-development.md#run-the-panel-host) |
| Look of the web panel | Every screen changed since the last release: layout and texts, in every language and theme the panel offers | Browser |
| Server | Nothing by hand. The last [nightly e2e run](../server-development.md#nightly-run) of the released commit is green; if there is none, start the workflow by hand | GitHub Actions |

## What belongs here

- A defect found by hand gets an automated test together with its fix.
- A case is added to a manual list only when it cannot reasonably be automated. The list or the pull request states the reason.
- Add the case to the checklist of its area, not to this page. This page changes only when a new list appears or a part becomes automated.
- Do not repeat cases that unit, integration, or e2e tests cover.

Testing a new story by hand is a separate, one-time step ([manual-test](../../../.agents/skills/manual-test/SKILL.md)). Its scenarios are not kept.

## Results

The Windows checklists have their own results tables. Record the other parts here.

| Date | Commit | Part | Result |
|---|---|---|---|
