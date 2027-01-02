# Time-is-up overlay design

Story: E07-F04-S01
Communication: comm/e07-f04-s01

## 1. Intent

When a child's screen time is used up, a calm full-screen window covers the PC and says so. The service tells the agent when to show and hide it, and the agent reports that it is visible.

Goals:

- The child understands what happened, and has one honest way on: let someone else use the PC, or shut it down.
- The overlay comes back by itself after an agent restart or a lost connection.
- A fault of Brushka never leaves the overlay on the screen without a reason.

Not in this story:

- The decision that time is up, the countdown, the sign-out, and the time of the next allowance (E06-F04-S01).
- An overlay that a child cannot end (E07-F04-S02).
- "Request more time" and the parent PIN (E07-F05, E07-F06).

Must not happen: an overlay that blocks a sign-out or a shutdown of Windows, or an agent message that changes what is allowed.

## 2. Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| Overlay as a window of the agent here, a stronger one in a story of its own | Matches the criteria of the story, needs no new process or rights. Until the second story, a child can remove the overlay for some seconds by ending the agent | Chosen by the owner |
| The stronger overlay at once | Needs a prototype and changes of ADR-0005 and ADR-0006 first, and blocks E06-F04-S01 until then | Moved to E07-F04-S02 |
| Disconnect the session automatically when time is up | Works without an overlay, but acts for the user | Rejected by the owner |

## 3. Decisions

Of the owner:

| # | Decision | Reason |
|---|---|---|
| D1 | Do this story now, without waiting for E07-F01-S02. The overlay follows the agent status the way the pairing window does, and E07-F01-S02 converts it too | The dependency does not block the work |
| D2 | One button: "Switch user or shut down" | A sibling must be able to use the PC, and a small child does not know Ctrl+Alt+Del |
| D3 | The stronger overlay is a separate story | See section 2 |

Of the designer, approved by the owner on 2027-01-02:

| # | Decision | Reason |
|---|---|---|
| P1 | No connection to the service means no overlay | A fault counts in favour of the child, and a lost connection already resets everything the agent knows. Cost: after a short loss the overlay is gone for about a second |
| P2 | The button locks the session ([`LockWorkStation`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-lockworkstation)) | The lock screen leads to the other accounts and the power button. Nothing is closed, and the function needs no special rights |
| P3 | The text does not promise a sign-out or a next time | Neither exists yet. E06-F04-S01 adds both together with the data |
| P4 | The text and the button are on the primary monitor. The other monitors show only the background | One place to look at, one button for the keyboard |
| P5 | `WindowsSessionLock.cs` of the agent becomes the third exact-path exemption of the rule against direct infrastructure calls (ADR-0014) | Same reason as for `WindowsElevation`: the agent has no `Infrastructure` layer. |

Of the owner, after a question of the developer on 2027-01-02:

| # | Decision | Reason |
|---|---|---|
| P6 | `Overlay/WindowsForeground.cs` of the agent becomes the fourth exact-path exemption of the same rule. It tells whether a window of the overlay is the real foreground window, and takes the foreground with an empty mouse event (`SendInput`) and `SetForegroundWindow` | Windows refuses the foreground to the overlay while the child uses another program, and the keyboard keeps going there. Avalonia's `IsActive` does not show this. Rejected: exempting the whole agent project, because the rule keeps direct calls out of the rest of its code; exempting all `Windows*.cs` files of the agent; `AttachThreadInput`, because a hung game would hang the agent |
| P7 | The pull request opens before the owner's check with a game and two monitors. The story becomes `Done` only after the result is in ADR-0006, before the merge | The review does not have to wait |

## 4. Behavior

### Service

- It keeps one overlay order per sign-in (session and SID): shown or hidden, hidden at first. E06-F04-S01 sets it; in this story only the developer mode does.
- The agent of a sign-in gets its order after the welcome and at every change. A slow agent gets the latest order, not every step. An order never reaches the agent of another sign-in.
- The order survives a restart of the agent and a reconnect. It is forgotten when the sign-in ends, because Windows reuses session numbers.
- It offers E06-F04-S01 whether the overlay of a sign-in is confirmed. Confirmed means: the order is "shown" and the agent said so on the current connection. Hiding the overlay or losing the connection withdraws it.
- The confirmation is a hint that a child can forge. Nothing may be allowed because of it; the comment on the type says so.

### Agent

- The overlay is shown exactly while the agent is connected and the last order is "shown".
- It opens one borderless, topmost window per monitor, which covers the taskbar and is not in the taskbar. When monitors are added, removed, or changed, the windows follow within a second.
- The agent confirms after all windows have opened, and again at every later status it receives while the overlay is shown. A slow agent can miss a "hidden" between two "shown", and the service has withdrawn the confirmation by then. Repeated confirmations do no harm.
- When none of the overlay's windows is the foreground window of Windows, it takes the foreground for the primary one again. The empty mouse event is sent only then, never while the overlay has the foreground, because it counts as user input. It does this at once when focus is lost and checks once per second while shown, which also restores the topmost state.
- Alt+F4 and Escape do nothing. Only the agent itself closes the windows. A close because Windows or the application shuts down always goes through.
- A failed lock leaves the overlay as it is. The button stays usable.

## 5. Messages

Added to `Brushka.Windows.Contracts/Channel`. The protocol version stays 1, because service and agent are installed together.

| Direction | Message | Data |
|---|---|---|
| Service to agent | `overlay` | `isShown` |
| Agent to service | `overlayShown` | none |

- `overlayShown` before the hello ends the connection, as a heartbeat does.
- Repeated, or while the order is "hidden", it is ignored without ending the connection: a hide can cross a confirmation on the way.
- It causes no action, so `startPairing` stays the single exception of ADR-0005.
- The service now has two writers on one connection (pairing and overlay). They take turns, as in `ServiceLink` of the agent. A failure of either that is not a lost connection ends the reading and surfaces.

## 6. Window

| Element | Text (English) |
|---|---|
| Heading | Time is up for today |
| Text | Your screen time for today is used up. |
| Button | Switch user or shut down |

- Current `Simple` theme and existing tokens, centered, no new tokens. E07-F09-S05 restyles it.
- All 7 languages, following the Windows display language.
- The button has the initial focus and works with the keyboard. The heading is announced by a screen reader.
- It fits 1366 x 768 at 100% and 1920 x 1080 at 175% scaling in the longest language.

## 7. Developer mode

- Compiled only in Debug builds and registered only for `--console` in Development, like the pairing one.
- Off by default, switched on with `--Development:Overlay=true`, because it covers the developer's screen.
- It repeats: 10 seconds hidden, 30 seconds shown. Stopping the service ends the connection, so the overlay disappears.

## 8. Acceptance criteria and tests

Unit tests unless marked. Levels follow `.agents/rules/tests.md`.

| # | Criterion | Proof |
|---|---|---|
| A1 | Shown and hidden on command | Presenter: shown, hidden, repeated orders open no second set of windows |
| A2 | Covers every monitor | Presenter: one window per monitor, content only on the primary one, a monitor added and removed while shown |
| A3 | Returns to the front | Presenter with a fake clock: takes the foreground when no own window has it, and does nothing when one of them has it. Real focus: manual |
| A4 | Cannot be closed with Alt+F4 or Escape, never blocks Windows | The close rule for every close reason. Real keys and a sign-out while shown: manual |
| A5 | Confirms visibility | Presenter: after the last window opened, again at a repeated "shown", never while hidden. Link: the message is sent |
| A6 | No connection, no overlay | Presenter: hidden on loss; shown and confirmed again after the reconnect |
| A7 | The right agent gets the right order | Channel: two sign-ins, a late agent, a new agent after a restart. A reused session number with the same SID starts hidden |
| A8 | The confirmation is withdrawn | Channel and orders: after hide, after a lost connection, and for a late confirmation while hidden |
| A9 | Hostile input ends at most the own connection | Channel: malformed, oversized, repeated, and before the hello; another sign-in's channel keeps working |
| A10 | Writes never mix | Channel: pairing and overlay changes at the same time arrive as whole messages |
| A11 | The button locks the session | View model: calls the lock once per press, and a failure keeps the overlay. Real lock screen with other accounts and the power button: manual |
| A12 | All texts exist in 7 languages | Existing resource test, extended by the new keys |
| A13 | The developer mode is not in the product | Integration: registered only in Debug with console, Development, and the switch |
| A14 | One real pipe round trip | Integration: order and confirmation over a real pipe |

Manual checklist `docs/operations/test-scenarios/windows-overlay.md`, because real focus, monitors, and games cannot reasonably be automated:

- A game in borderless and in exclusive full screen on a real PC: is the overlay visible, does it take the input. The result goes into ADR-0006, whatever it is.
- Alt+Tab, the Windows key, Alt+F4, Escape, a window of another program that is also topmost.
- Two monitors with different scaling; one unplugged while the overlay is shown.
- Lock, unlock, user switch, sleep, and a sign-out while the overlay is shown.
- The agent ended in Task Manager: how long until the overlay is back.
- Keyboard only, the longest language, 100% and 175% scaling.

## 9. Documents to change in the story

| Document | Change |
|---|---|
| ADR-0005 | Update: the overlay order per sign-in, the confirmation as a hint, no connection means no overlay |
| ADR-0006 | Update: what the overlay window does, how it takes the foreground and the rejected ways (P6), the limit that an open Start menu stays above it until the next key or click, and the result of the check with games |
| ADR-0014 | Enforcement: the third and the fourth named exemption (P5, P6) |
| `overview.md` | Section 8.4a: the button, and that the confirmation never decides anything |
| `.agents/rules/windows-client.md` | `overlayShown` is a hint. Overlay orders only through the new service type |
| `.agents/rules/tests.md` | New reusable test helpers, if any |
| `E07-windows-agent.md` | S01: criterion for the button, notes, status. E07-F01-S02: the overlay is converted too, and the Avalonia events it uses join the allowed list |
| `E06-windows-service.md` | E06-F04-S01: how to set an order and read the confirmation; it adds the countdown and the next time to the message and the text |
| `ui-design-brief.md` | AG-05: the button, and that the internal version has one action |
| `docs/operations/windows-service.md` | The switch of the developer mode |

No new dependency, no new data about children, no hosting cost.

## 10. Left to the developer

- Names of types and files, except `Overlay/WindowsSessionLock.cs`, which the exemption names.
- How monitors and window activation are hidden behind interfaces for the unit tests.
- Translations of the three texts.
