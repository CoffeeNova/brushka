# Windows overlay manual checklist

Manual checks of the time-is-up overlay. They need real focus, monitors, games, or the lock screen, which no automated test can answer. The rules behind them are in [ADR-0005](../../architecture/decisions/0005-windows-client-service-agent.md), overlay orders, and [ADR-0006](../../architecture/decisions/0006-avalonia-agent-ui.md).

## Preconditions

- The [developer mode](../windows-service.md#overlay-in-the-developer-mode) with the overlay switched on: 10 seconds without the overlay, 30 seconds with it. Start the agent next to the service.
- Case 9 needs a service that starts the agent again, which the console does not do. Until the service sets an order by itself, only the restart of the agent can be checked there.

## Cases

| # | Action | Expected |
|---|---|---|
| 1 | Work in another program until the overlay appears, and keep typing | The overlay covers the screen and the taskbar, and the keys no longer reach the program |
| 2 | While it is shown: Alt+F4, Escape, Alt+Tab, Win+D, Win+Tab, Win+Ctrl+D (a new virtual desktop), the Windows key, start another program | The overlay stays or is back within a second, also on the new desktop. An open Start menu or Task View may stay above it until the next key or click |
| 3 | Let a program with a topmost window run, for example Task Manager with "Always on top" | The overlay is above it again within a second |
| 4 | Press the button | The lock screen appears and offers the other accounts and the power button. After unlocking, the overlay is still there |
| 5 | Use only the keyboard | The button has the focus, Enter and Space press it. A press in the first second does nothing |
| 6 | Two monitors with different scaling; press Win+Shift+Left and Right, then unplug one monitor and plug it in again while the overlay is shown | Both are covered completely, the text is on the primary one, and the windows follow within a second |
| 7 | A game in borderless and in exclusive full screen | Write down whether the overlay is visible and takes the input, also into ADR-0006 |
| 8 | Lock, unlock, user switch, and sleep while the overlay is shown; then sign out and shut down while it is shown | The overlay is there again, and it does not hold up the sign-out or the shutdown |
| 9 | End the agent in Task Manager | Write down how long it takes until the agent is back |
| 10 | The longest texts (Russian, French) at 1366 x 768 with 100% and at 1920 x 1080 with 175% scaling | No text is cut off, the button is visible |

## Results

| Date | Windows build | Commit | Case | Result |
|---|---|---|---|---|
| 2027-01-02 | 26300 | b9f101d | 1 | Pass, test VM, one monitor with 1024 x 768 at 100%, standard account. A script played the service. The overlay had the foreground within a second |
| 2027-01-02 | 26300 | dc56389 | 2 | Pass, test VM. The Start menu and Task View stayed above the overlay until Escape. Before this commit a new virtual desktop had no overlay |
| 2027-01-02 | 26300 | b9f101d | 3 | Pass, test VM, with a topmost window of a script instead of Task Manager. Before this commit it stayed above the overlay |
| 2027-01-02 | 26300 | 78275ba | 4 | Pass, test VM, pressed with the keyboard |
| 2027-01-02 | 26300 | 78275ba | 5 | Pass, test VM, Enter and Space |
| 2027-01-02 | 26300 | 78275ba | 8 | Partly, test VM: pass for lock, unlock, a disconnected session that was signed in again, sign-out (7 seconds), and shutdown (10 seconds). The switch to another account and sleep are open |
| 2027-01-02 | 26300 | 78275ba | 10 | Pass, test VM: nothing cut off in Russian and French at 1024 x 768 with 100%, which is narrower than the case asks, and at 1920 x 1080 with 175%. The language was set in the agent process |
