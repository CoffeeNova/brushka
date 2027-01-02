# ADR-0006: Avalonia for the Windows agent UI

Status: Proposed

## Context

The agent needs a tray icon, notifications, a full-screen overlay, and runtime theme switching. One instance runs per logged-in user, so memory per instance matters. The code base is C#.

## Decision

Avalonia UI. Themes are Avalonia resource dictionaries generated from design tokens and swapped at runtime.

## Alternatives

- WPF: mature, best known to AI agents, Windows only. Acceptable fallback; XAML knowledge transfers.
- WinUI 3: full custom themes are harder to swap at runtime.
- WebView2-based UI (Blazor Hybrid or Tauri): shares UI code with the web panel, but each instance loads a browser engine, and the overlay is harder to harden.

## Consequences

- Same theme tokens as the web panel through generation.
- Possible reuse for a macOS or Linux agent later.

## Update 2027-01-02: time-is-up overlay

Story E07-F04-S01. When the overlay is shown follows from the orders in [ADR-0005](0005-windows-client-service-agent.md).

What the overlay does:

- One borderless, topmost, full-screen window covers each monitor, the taskbar included. The text and the button are on the primary monitor, the others show only the background. Added, removed, and changed monitors are followed within a second.
- Once per second, and at once when a window loses the focus, all windows go above other topmost windows again, and one that was minimized or moved is put back.
- If none of the windows is the foreground window of Windows, the primary one takes the foreground, also at once after the windows open. Avalonia's `IsActive` cannot tell this: it stayed true on the test VM while another program had the keyboard.
- The windows are [tool windows](https://learn.microsoft.com/en-us/windows/win32/winmsg/extended-window-styles). On the test VM a normal window stayed on its virtual desktop, so Win+Ctrl+D opened one without the overlay, while a tool window was on every desktop.
- The button ignores a press in the first second after the overlay opens and in the first second after it takes the foreground, because a child who is pressing Space or Enter in a game would lock the PC before seeing the overlay.
- When Windows refuses the lock, a text under the button names Ctrl+Alt+Del, which leads to the same choices.
- Alt+F4 and Escape do nothing. A close because Windows or the application shuts down always goes through.

Windows [refuses the foreground](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-setforegroundwindow) to a program in the background, so the keys of the child would still reach the game under the overlay. A process that received the last input may take it. The agent therefore sends an empty mouse event with [`SendInput`](https://learn.microsoft.com/en-us/windows/win32/api/winuser/nf-winuser-sendinput) and then calls `SetForegroundWindow`. It does this only while the overlay does not have the foreground, because the event counts as input of the user and would disturb a later measuring of idle time.

Rejected:

- Avalonia's `Activate` alone: on the test VM the foreground stayed with the other program, also when it was repeated every second.
- `AttachThreadInput`: it ties the input of the agent to the other program, so a hung game would hang the agent.

Limits:

- An open Start menu or Task View (Win+Tab) stays above the overlay until the next key or click.
- A child can end the agent and use the PC until the service starts it again. E07-F04-S02 covers this.
- Games in borderless and in exclusive full screen: not checked yet. The result belongs here before E07-F04-S01 is done, because the warnings (E07-F03) have the same limit. The sign-out by the service does not depend on it.
