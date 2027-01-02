# Manual regression before a release

What a person or an agent checks by hand before a release, because no automated test covers it. This page only links to the steps.

## What to run

| Part | Run | Where |
|---|---|---|
| Whole path: panel, server, and PC | The M1 scenario. Not written yet: [E01-F03-S05](../../backlog/epics/E01-platform.md) | [Windows test VM](../windows-test-vm.md) |
| Windows sessions, agent, and time accounting | All cases of the [Windows sessions checklist](windows-sessions.md) that need no sleep | Windows test VM |
| Sleep and wake | Cases 10, 29, and 41 of the [Windows sessions checklist](windows-sessions.md) | A real PC: the VM has no sleep states |
| Start, stop, and restart of the Windows service | All cases of the [service host checklist](windows-service-host.md) | Windows test VM |
| Time-is-up overlay | All cases of the [overlay checklist](windows-overlay.md) | Windows test VM; a real PC with a game and two monitors for cases 6 and 7 |
| Pairing window and reset on the PC | All cases of the [pairing checklist](windows-pairing.md) | Windows test VM, a phone for case 3 |
| Web panel | Every scenario in [e2e/web](e2e/web/) whose status is not `Automated` or `Retired`. [E15-F03](../../backlog/epics/E15-e2e-scenarios.md) automates them. The automated ones run in the job `Web e2e` of the [nightly e2e run](../server-development.md#nightly-e2e-run), which is green for the released commit | Browser, with the [panel host](../server-development.md#run-the-panel-host) |
| Look of the web panel | Every screen changed since the last release: layout and texts, in every language and theme the panel offers | Browser |
| Web panel in Safari | On an iPhone against `dev`: sign in, open each section, reload, and sign out. By hand, because real Safari runs only on Apple devices, and WebKit on `http://localhost` [may not keep `Secure` cookies](https://bugs.webkit.org/show_bug.cgi?id=281149). Not checked yet: it waits for the deployment to `dev` ([E09-F01-S01](../../backlog/epics/E09-web-panel.md)) | Safari on an iPhone |
| Server | Nothing by hand. The last [nightly e2e run](../server-development.md#nightly-e2e-run) of the released commit is green; if there is none, start the workflow by hand | GitHub Actions |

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
