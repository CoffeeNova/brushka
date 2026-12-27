# E07 Windows agent UI

Goal: what the child (and a parent at the PC) sees: clear, friendly, themeable, and without authority.

Architecture: [ADR-0006](../../architecture/decisions/0006-avalonia-agent-ui.md), [overview](../../architecture/overview.md) sections 6.5, 8.4a.

| ID | Feature | Description | Release | Priority | Depends on |
|---|---|---|---|---|---|
| E07-F01 | Agent shell and IPC | Avalonia app, named pipe client, idle reporting, heartbeat | MVP | Must | E06-F08 |
| E07-F02 | Tray and remaining time | Tray icon with time left today, popup with today's schedule | MVP | Must | E07-F01 |
| E07-F03 | Warnings | Notifications at 15, 5, 1 minutes | MVP | Must | E07-F01 |
| E07-F04 | Time-is-up overlay | Topmost full-screen overlay on all monitors, focus reassertion, confirms visibility to the service | MVP | Must | E07-F01 |
| E07-F05 | PIN prompt | Parent PIN entry on the overlay or from the tray, duration choice | MVP | Must | E07-F04, E06-F09 |
| E07-F06 | Request more time | Button on overlay and tray, status of the request | MVP | Should | E07-F04, E05-F06 |
| E07-F07 | Pairing UI | Show device code and URL during pairing, success state | MVP | Must | E04-F01 |
| E07-F08 | Agent theme and language | Child chooses a theme; language follows Windows (all supported languages) or a parent setting | MVP | Must | E10-F03 |
| E07-F09 | Agent visual design | One design for every element the agent shows | MVP | Must | E07-F01 |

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

Notes: behavior and rejected approaches are in [ADR-0005](../../architecture/decisions/0005-windows-client-service-agent.md), agent channel. Client path and signature validation are M2 (E08-F01). The service sends no time left yet (E06-F06-S02). The protocol must already treat agent messages as requests only. Define how pipe messages reach the UI thread (Avalonia dispatcher), how pending operations are cancelled on disconnect or shutdown, and the lifetime of view models for windows that open and close repeatedly (tray popup, overlay). The service starts the agent and restarts it on exit (E06-F08-S01): the one-instance rule must not let a copy started by the child replace or block the agent started by the service. The agent can start before the taskbar exists, so the tray icon must cope with that.

### E07-F09-S01 Agent visual design
Milestone: M1 | Status: Todo | Depends on: E07-F01-S01, E10-F01-S01

A designer designs everything the agent shows, before further screens are built. Today the agent uses the bare Avalonia `Simple` theme with the theme tokens only.

| Element | Content and states | Built by |
|---|---|---|
| Application and tray icon | The current "b" on a circle is temporary. States such as normal, little time left, and not connected are the designer's proposal | E07-F01-S01 (exists), E07-F02 |
| Tray tooltip | Product name alone, or with the time left | E07-F01-S01 (exists) |
| Tray menu | "About" (exists). Later: request more time, parent PIN, theme, report a problem | E07-F01-S01, E07-F05, E07-F06, E07-F08, E14-F02 |
| "About" window | Name, version, license, link to the source | E07-F01-S01 (exists) |
| Tray popup | Time left today, today's schedule with allowed hours, unlimited, unknown, and offline states, status of a time request | E07-F02, E07-F06 |
| Warnings | 15, 5, and 1 minutes left, and the warning before an unexpected end of time (records moved, sync, limit changed by a parent) | E07-F03, E06-F04 |
| "Time is up" overlay | Full screen on every monitor. Time is up, outside allowed hours, countdown before sign-out, buttons "request more time" and "parent PIN" | E07-F04 |
| Parent PIN prompt | From the overlay or the tray: entry, wrong PIN, wait after repeated failures, choice of the duration, success | E07-F05 |
| Request more time | Button, sending, sent, approved, declined, no connection | E07-F06 |
| Pairing window | Administrator sessions: code, panel address, QR code, renewed code, success with the family joined, error, reset of the pairing | E07-F07-S01 |
| "This PC is not set up yet" | Shown in the tray only, in standard user sessions | E07-F07-S01 |
| Theme choice | Light, dark, child-friendly | E07-F08, E10-F04 |
| Screen time control is off | Open: E06-F01-S06 decides whether the agent shows it | E06-F01-S06 |
| Common controls | Window frame, buttons, links, text fields, menu items, typography, spacing, icons, illustrations | All of the above |

Acceptance criteria:
- Mockups of every element and state in the table, in the light theme, approved by the owner.
- A written style guide for the common controls, using semantic tokens only ([theming.md](../../architecture/theming.md)); missing tokens are listed with their proposed values.
- Layouts hold the longest text of all supported languages and Windows display scaling from 100% to 200%.
- The overlay and the warnings are readable and usable by a child, and every action works with the keyboard.
- The shared control styles are in the agent, and the tray menu and the "About" window follow the design.

Notes: the tray tooltip and the icon area of the taskbar are drawn by Windows and cannot be styled. Dark and child-friendly values belong to E10-F04. Only system fonts, nothing bundled (theming.md).

### E07-F07-S01 Pairing UI
Milestone: M1 | Status: Todo | Depends on: E07-F01-S01, E07-F09-S01

Acceptance criteria:
- In an administrator session on an unpaired PC, the agent opens a window with the user code, the panel URL, and a QR code of the URL; it updates when the code is renewed and shows success when paired.
- Agents in standard user sessions show "This PC is not set up yet" in the tray only.
- After pairing, the success state shows which family the PC joined, so a parent can notice that someone else confirmed the code ([RFC 8628, section 5.5](https://www.rfc-editor.org/rfc/rfc8628#section-5.5)).
- A local administrator can reset the pairing and start again; a standard user cannot.

Notes: the API does not yet tell the PC anything that identifies the family to a person. This story adds it.

### E07-F04-S01 Time-is-up overlay
Milestone: M1 | Status: Todo | Depends on: E07-F01-S01, E07-F09-S01

Acceptance criteria:
- On command from the service, a borderless, topmost, full-screen window covers every monitor, re-asserts focus when lost, and cannot be closed with Alt+F4 or Escape.
- The agent confirms to the service that the overlay is visible, and hides it on command.
- Each new message type from the agent has hostile-input tests (malformed, oversized, repeated, and out of order): it ends at most its own connection, never the service.
- Text and layout use theme tokens and resource strings (all supported languages, following the Windows display language).

Notes: PIN prompt and "request more time" buttons are M2. The confirmation is a hint that a child can forge; it must not cancel the sign-out by the service (E06-F04-S01).
