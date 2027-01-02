# E07 Windows agent UI

Goal: what the child (and a parent at the PC) sees: clear, friendly, themeable, and without authority.

Architecture: [ADR-0006](../../architecture/decisions/0006-avalonia-agent-ui.md), [overview](../../architecture/overview.md) sections 6.5, 8.4a.

| ID | Feature | Description | Release | Priority | Depends on |
|---|---|---|---|---|---|
| E07-F01 | Agent shell and IPC | Avalonia app, named pipe client, idle reporting, heartbeat | MVP | Must | E06-F08 |
| E07-F02 | Tray and remaining time | Tray icon with time left today, popup with today's schedule | MVP | Must | E07-F01, E05-F03 |
| E07-F03 | Warnings | Notifications at 15, 5, 1 minutes | MVP | Must | E07-F01, E06-F04 |
| E07-F04 | Time-is-up overlay | Topmost full-screen overlay on all monitors, focus reassertion, confirms visibility to the service | MVP | Must | E07-F01 |
| E07-F05 | PIN prompt | Parent PIN entry on the overlay or from the tray, duration choice | MVP | Must | E07-F04, E06-F09 |
| E07-F06 | Request more time | Button on overlay and tray, status of the request | MVP | Should | E07-F04, E05-F06 |
| E07-F07 | Pairing UI | Show the code and a QR code during pairing, the family after it, and a way to connect the PC again | MVP | Must | E04-F01 |
| E07-F08 | Agent theme and language | Child chooses a theme; language follows Windows (all supported languages) or a parent setting | MVP | Must | E10-F03 |
| E07-F09 | Product design | One design for the whole UI: brand, agent, web panel, sign-in pages, emails, installer, and download page | MVP | Must | |

Notes on E07-F05: the PIN becomes a second way to reset the pairing, next to UAC. Only one of the two is needed, and the service checks the PIN (E06-F09).

## Stories

### E07-F01-S01 Agent shell and IPC
Milestone: M1 | Status: Done | Depends on: E06-F08-S01, E10-F01-S01

Acceptance criteria:
- Avalonia app without a main window, with a tray icon, using generated theme resources.
- Connects to the service's named pipe, exchanges versioned JSON messages (contract in `Brushka.Windows.Contracts`, the only client project besides `Shared.Theming` that the agent references), sends a heartbeat every 5 seconds, reconnects after a lost connection; a restarted service starts new agents.
- The service tracks the agent heartbeat per session.
- Only one agent instance per session (second start exits).
- Tray tooltip shows the time left when the service sends it, otherwise only the product name.
- Tray menu has "About" with version, license, and a link to the source at the installed commit.

Notes: behavior and rejected approaches are in [ADR-0005](../../architecture/decisions/0005-windows-client-service-agent.md), agent channel. Client path and signature validation are M2 (E08-F01). The service sends no time left yet (E06-F04-S01). The protocol must already treat agent messages as requests only. Define how pipe messages reach the UI thread (Avalonia dispatcher), how pending operations are cancelled on disconnect or shutdown, and the lifetime of view models for windows that open and close repeatedly (tray popup, overlay). The service starts the agent and restarts it on exit (E06-F08-S01): the one-instance rule must not let a copy started by the child replace or block the agent started by the service. The agent can start before the taskbar exists, so the tray icon must cope with that.

### E07-F01-S02 Use .NET events only where Avalonia needs them
Milestone: M1 | Status: Todo | Depends on: E07-F07-S01

An event connects two classes outside of DI: the constructor does not show who listens, and every subscription raises the question who ends it. In the Windows client our own classes reach each other only through interfaces from DI or through return values. The behavior does not change.

| Event today | Replacement |
|---|---|
| `IAgentState.Changed`, which `PairingPresenter`, `OverlayPresenter`, and the view models follow | Handlers of the status (for example `IAgentStatusHandler`) registered in `AgentBootstrap` and called by a publisher that gets them through its constructor |
| `IResetViewModel.Finished` | The result of `Confirm`; the window closes itself |
| `IServiceConnection.SessionChanged` | An interface that `ServiceConnectionLifetime` hands to the connection when the host starts |

Acceptance criteria:
- In `src/windows/` the only declared events are `PropertyChanged` of the view models and `IShownWindow.Closed`, which the Avalonia `Window` raises. Code subscribes only to these two and to events of Avalonia types (`Click`, `Opened`, `Deactivated`, `Exit`, `ShutdownRequested`).
- `IAgentState` only holds the current status. A new status is stored first and then given to every handler, in the order of registration, synchronously on the UI thread. No status is skipped (test).
- `PairingPresenter` and `OverlayPresenter` have no `Start` and need no call before the connection starts. `IPairingPresenter` and its status handler are the same instance (test with the real registrations).
- The open pairing window still follows the status, and a closed one gets none (test).
- All services of the agent and of the reset process resolve from the real registrations without a circular dependency (test).
- A session change that Windows reports after the host has started still refreshes the sessions, and one that arrives before or after the host runs does no harm (test).
- `windows-client.md` has the rule: between our own classes use an interface from DI or a return value, and an event only where Avalonia raises or reads it. Its sentence on view models that subscribe to the state is updated.
- Existing tests change only in how they report a status, a finished reset, or a session change, never in what they expect. `AgentStateTests` may be replaced by tests of the publisher.

Notes:
- Owner decision of 2027-01-01: no events between our own classes, because the connection is hard to see.
- Circular dependencies to avoid: handlers depend on `IAgentState`, so `AgentState` cannot get them itself. `ServiceLink` would reach `TrayViewModel` and the pairing window through the handlers, and both need `IServiceLink` for `StartPairing`, so sending that request moves to an interface and class of its own.
- `PairingViewModel` is created for each window, so it cannot be a registered handler. `PairingPresenter` passes the status on to the open window.
- Do not use `Watch` with `IAsyncEnumerable` in the agent: it may skip values, and the pairing window opens on a transition between two statuses.
- `ServiceConnection` is created before the host and its container, so it cannot get a handler through its constructor.
- Do it before E04-F01-S03, which adds more code that reacts to the status.
- Out of scope: the web panel. `ISessionState.Changed` has one subscriber, the Blazor component `SessionGate`, which the renderer creates and DI cannot inject anywhere.

### E07-F01-S03 Move the Windows adapters of the agent to their own project
Milestone: M1 | Status: Todo | Depends on: E07-F04-S01

The adapters through which the agent calls Windows move to a new project, `Brushka.Windows.Agent.Infrastructure`. Today the rule against direct infrastructure calls (`DirectInfrastructureCallViolations`) exempts them one by one by their path, and every new adapter needs another exemption and a change of ADR-0014. The behavior does not change.

| Folder | Port | Adapter |
|---|---|---|
| `Connection/` | `IPipeConnector` | `PipeConnector` |
| `Overlay/` | `IForeground` | `WindowsForeground` |
| `Overlay/` | `ISessionLock` | `WindowsSessionLock` |
| `Reset/` | `IElevation` | `WindowsElevation` |

Acceptance criteria:
- The four ports, their result types, and their adapters are in the new project. Ports and result types are `public`, adapters are `internal` and registered by `AddAgentInfrastructure()`.
- The new project references only `Brushka.Windows.Contracts` and has no Avalonia package. Only the agent references it among the production projects. The reference rules check both, with a planted violation for each (test).
- `DirectInfrastructureCallViolations` has no exemption for a file of the agent; only `ThemeFiles` stays. A direct call in any file of `Brushka.Windows.Agent` is reported (test).
- The rule also reports named pipes (`NamedPipeClientStream`, `NamedPipeServerStream`, `NamedPipeServerStreamAcl`) outside `*.Infrastructure` projects (test).
- `Brushka.Windows.Agent` no longer sets `AllowUnsafeBlocks`.
- Existing tests change only in namespaces, references, and the cases for the removed exemptions, never in what they expect of the agent.
- [ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md) (layout, Windows client, Enforcement) and `windows-client.md` describe the new project and the rejected approaches below.

Notes:
- Owner decision of 2027-01-02.
- The ports stay next to their adapters, unlike in the other layers, where they are in `Application`. ADR-0014 has to name this exception.
- `AvaloniaBrowser`, `AvaloniaUiDispatcher`, and `AvaloniaMonitors` stay in the agent, because they wrap the UI framework.
- Rejected: exempting the whole agent project, because the rule keeps direct calls out of the rest of its code.
- Rejected: `Brushka.Windows.Infrastructure`. It belongs to the service and would bring the service's `Application` and `Domain`, EF Core, and SQLite into the agent, which must not see accounting or enforcement code.
- Rejected: a folder `Infrastructure/` inside the agent, because the compiler would not keep the adapters away from the UI code, and `AllowUnsafeBlocks` would stay.
- Rejected: `Domain` and `Application` projects for the agent. It decides nothing, so `Domain` would be empty, and most of the rest is UI. Consider `Application` again when a second process needs the same logic, for example an overlay that runs outside the agent.

### E07-F09-S01 UI design brief
Milestone: M1 | Status: Done | Depends on: none

One document from which a designer (a person) can design the whole UI of the product in Figma, not only the agent: brand, web panel, agent, sign-in pages, emails, installer, and download page.

Acceptance criteria:
- [UI design brief](../../design/ui-design-brief.md) in English explains the product, the users, the technical limits, the deliverables, and the stages without needing other documents.
- It lists every existing and planned MVP screen, window, menu, dialog, and email with content, actions, and states. Undecided behavior is marked as open.
- It describes facts and situations, not the look. Logo, mascot, and visual style are the designer's.

Notes (owner decisions of 2026-12-27): the tokens of [theming.md](../../architecture/theming.md) are changed to fit it. Only one theme, the light one, is designed now; dark and child-friendly values and the screens for choosing a theme stay in the MVP (E10-F04, E07-F08, E09-F08) and are ordered from the designer separately. Owner decision of 2026-12-28: M1 screens do not wait for the design; they are built with the current styles and theme tokens, and E07-F09-S05 restyles them. Terms for the logo, the mascot, and other artwork are in [ADR-0011](../../architecture/decisions/0011-license-agpl.md#artwork). A story that adds or changes a screen updates the brief until the design of that screen is delivered.

### E07-F09-S02 Style and M1 screens in Figma
Milestone: M2 | Status: Todo | Depends on: E07-F09-S01

The designer delivers stages 1 and 2 of the [brief](../../design/ui-design-brief.md).

Acceptance criteria:
- Stage 1: the owner approves the logo, the mascot, the style, and the three trial screens.
- Stage 2: the component library and every entry marked "Stage 2" are drawn in all listed states and meet section 4 of the brief; the owner approves them.
- The source and the license of every font and every image made by others are listed and checked against [ADR-0011](../../architecture/decisions/0011-license-agpl.md).
- The link to the Figma file is in the brief.

Notes: work of the designer, so the usual story size does not apply. The open questions of the brief that stage 2 needs are answered first. Two proposals for stage 1 wait for the owner's choice: [variant 1](../../design/design-system.md) and [variant 2](../../design/design-system-variant-2.md). Both still lack the logo and the mascot.

### E07-F09-S03 Apply the design to the agent
Milestone: M2 | Status: Todo | Depends on: E07-F09-S02

Acceptance criteria:
- The token catalog and the light theme follow the approved design; [theming.md](../../architecture/theming.md) is updated.
- The shared control styles are in the agent and replace the bare Avalonia `Simple` look.
- The application icon, the tray icon with its approved states that M1 can show, the tray menu, and the "About" window follow the design.
- The window and the menu hold the longest text of all supported languages and Windows display scaling from 100% to 200%, and every action works with the keyboard.

Notes: the panel uses the same tokens, so its temporary styles must still work after the catalog changes. The panel itself follows in E09-F01-S02.

### E07-F09-S04 Remaining MVP screens in Figma
Milestone: M2 | Status: Todo | Depends on: E07-F09-S02

The designer delivers stage 3 of the [brief](../../design/ui-design-brief.md).

Acceptance criteria:
- Every entry marked "Stage 3" is drawn in all listed states and meets section 4 of the brief; the owner approves it. Entries of features that were cut are removed from the brief.
- The clickable prototype connects the journeys of section 7.

Notes: work of the designer, so the usual story size does not apply. Answer the open questions of the brief first. The stories of E07-F02, E07-F03, E07-F05, E07-F06, E09-F02 to E09-F09, E11-F02, E12-F01, and E12-F05 use this design; name the dependency when they are written.

### E07-F09-S05 Apply the design to the pairing window and the overlay
Milestone: M2 | Status: Todo | Depends on: E07-F09-S03, E07-F07-S01, E07-F04-S01

The screens built before the design was ready get the approved look.

Acceptance criteria:
- The pairing window, the tray state of an unpaired PC, and the time-is-up overlay follow the approved design and use the shared control styles.
- They hold the longest text of all supported languages and Windows display scaling from 100% to 200%, and every action works with the keyboard.
- The behavior defined by E07-F07-S01 and E07-F04-S01 does not change; their tests pass.

Notes: found in the manual check of E07-F07-S01: at a custom 200% on 1920x1080 the note about a renewed code pushes the lower half of "Open in browser" behind the taskbar. Windows offers at most 175% there.

### E07-F07-S01 Pairing UI
Milestone: M1 | Status: Done | Depends on: E07-F01-S01

Acceptance criteria:
- On an unpaired PC the agent opens a window in every Windows account with the code, a QR code, and the button "Open in browser" for the same link, `<panel>/devices/add?code=XXXX-XXXX`. It opens by itself at the start of the agent and after a reset, and otherwise stays as the user left it.
- A renewed code replaces the old one with a note. After the codes have stopped, anyone at the PC can start them again without UAC.
- The tray says "This PC is not set up yet" and can open the window.
- After pairing, the window shows which family the PC joined, so a parent can notice that someone else confirmed the code ([RFC 8628, section 5.5](https://www.rfc-editor.org/rfc/rfc8628#section-5.5)), and the next step. `GET /api/v1/devices/me` returns `familyName` for this.
- A local administrator can reset the pairing and start again; a standard user cannot. The reset deletes all data of the family on the PC or nothing.
- No code, link, or family name is logged.

Notes:
- This story has no real pairing: the service shows real states only with E04-F01-S03. Until then a Debug build shows them in the [developer mode](../../operations/windows-service.md#pairing-in-the-developer-mode).
- Decisions and rejected approaches: [ADR-0005](../../architecture/decisions/0005-windows-client-service-agent.md) (who sees the code, the reset), [ADR-0029](../../architecture/decisions/0029-windows-client-server-connection.md) (`Pairing:ConfirmationPage`), accepted risks in [security and privacy](../../architecture/security-and-privacy.md#4-authentication-and-authorization).
- The window does not show the address as text, because nobody should type it. This replaces the earlier criterion.
- The QR code stays dark on light in every theme, because a phone may not read an inverted code. It takes its colors from the surface tokens, so the work that adds a dark theme has to give it fixed ones.
- `Net.Codecrete.QrCodeGenerator` (MIT) gives the modules of the QR code and the window draws them. QRCoder was rejected, because it brings `System.Drawing.Common` for some targets.
- The [pairing checklist](../../operations/test-scenarios/windows-pairing.md) passed on the test VM and with a phone. Case 10 showed that the elevated process gets no variable of the standard account.

### E07-F04-S01 Time-is-up overlay
Milestone: M1 | Status: In progress | Depends on: E07-F01-S01

Acceptance criteria:
- On command from the service, a borderless, topmost, full-screen window covers every monitor, re-asserts focus when lost, and cannot be closed with Alt+F4 or Escape.
- The agent confirms to the service that the overlay is visible, and hides it on command.
- One button, "Switch user or shut down", locks the session, so a sibling can use the PC. Nothing is closed.
- Without a connection to the service there is no overlay, and it never holds up a sign-out or a shutdown of Windows.
- Checked on a real PC with a game in borderless and in exclusive full screen: whether the overlay is visible and takes the input. The result is recorded in [ADR-0006](../../architecture/decisions/0006-avalonia-agent-ui.md), because the warnings (E07-F03) have the same limit. The sign-out by the service does not depend on it.
- Each new message type from the agent has hostile-input tests (malformed, oversized, repeated, and out of order): it ends at most its own connection, never the service.
- Text and layout use theme tokens and resource strings (all supported languages, following the Windows display language).

Notes: PIN prompt and "request more time" buttons are M2. The confirmation is a hint that a child can forge; it must not cancel the sign-out by the service (E06-F04-S01).

Open before the story is done (owner decision of 2027-01-02): the check with the games, recorded in ADR-0006, and the open cases of the [overlay checklist](../../operations/test-scenarios/windows-overlay.md): 6 and 7, which need two monitors and a game on a real PC, and from case 8 the switch to another account and sleep. Case 9 waits for a service that sets an order by itself (E06-F04-S01).

### E07-F04-S02 Overlay that a child cannot end
Milestone: M2 | Status: Todo | Depends on: E07-F04-S01, E06-F04-S01

The overlay of E07-F04-S01 is a window of the agent, which runs as the child. A child can end it in Task Manager and use the PC for some seconds until the service starts the agent again.

Acceptance criteria:
- While time is up, a standard user cannot end, close, or minimize the overlay, and cannot use another program, Task Manager included.
- Ctrl+Alt+Del keeps working, and from there a user can switch the account, sign out, and shut down the PC.
- A failure of the overlay never leaves an empty or blocked screen.
- The text, the button, and the service's orders of E07-F04-S01 stay as they are.
- Checked on the Windows test VM from a standard account. The approach and the rejected ones are recorded in [ADR-0005](../../architecture/decisions/0005-windows-client-service-agent.md) and [ADR-0006](../../architecture/decisions/0006-avalonia-agent-ui.md) before the implementation.

Notes:
- Owner decision of 2027-01-02: split from E07-F04-S01. Disconnecting the session automatically instead of an overlay is rejected.
- The owner's reference is Microsoft Family Safety, checked by hand on Windows 11: its overlay has three buttons, one of which leads to the choice of accounts. Ctrl+Alt+Del shows its usual menu, and choosing Task Manager there shows nothing.
- Start with a throwaway prototype on the test VM. The child must not own the process that shows the overlay, so the service has to run it under another account. That window then needs as little input as possible and nothing from the child's environment.
