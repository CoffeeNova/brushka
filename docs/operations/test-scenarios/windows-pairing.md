# Windows pairing manual checklist

Manual checks of the pairing window and of the reset on the PC. They need a real screen, a phone, or the UAC dialog, which no automated test can answer. The rules behind them are in [ADR-0005](../../architecture/decisions/0005-windows-client-service-agent.md), pairing on the PC.

## Preconditions

- The [developer mode](../windows-service.md#pairing-in-the-developer-mode): the service runs in the console as administrator, the agent runs next to it. It deletes the local data of the PC at a reset.
- Cases 9 and 10 need a standard account and the password of another account that is an administrator. The console service accepts only the account that started it, so start the reset there directly: `Brushka.Windows.Agent.exe --reset-pairing`, with "Run as administrator".

## Cases

| # | Action | Expected |
|---|---|---|
| 1 | Set the Windows display language to the longest texts (French), scaling 100%, then 200%, and go through all statuses | No text is cut off, the window fits the screen, the QR code is sharp |
| 2 | Use the window only with the keyboard | The button is reached with Tab and works with Enter and Space |
| 3 | Scan the QR code with a phone | The phone shows the link with the same code as the window |
| 4 | "Connect this PC again", decline UAC | Nothing happens, the tray item still works |
| 5 | "Connect this PC again", leave the UAC dialog open for more than 60 seconds | The agent keeps running and its tray icon stays |
| 6 | "Connect this PC again", confirm UAC, press Enter at once | "Cancel" had the focus: the window closes and nothing was reset |
| 7 | "Connect this PC again", confirm UAC, "Connect again" | The window closes, and the pairing window opens with a new code |
| 8 | Open the reset window, stop the service, "Connect again" | After about 10 seconds the window says that it did not work and offers "Try again" |
| 9 | Start the reset from a standard account with the password of the administrator | The reset window opens and works as in case 7 |
| 10 | See below | No variable of the standard account reaches the elevated process |

Case 10, environment of the elevated process. If it fails, a child can run code as administrator: stop and change the design.

1. In the standard account run `setx BRUSHKA_PROBE 1`, and `setx DOTNET_STARTUP_HOOKS <path>` with a harmless test assembly that writes its user name into a file. Sign out and in.
2. Start the reset with the password of the administrator. While its window is open, look at the environment of the elevated process, for example with Process Explorer as administrator.
3. Neither variable is there, and the file has no entry of the administrator.
4. Repeat with the variables set only for the process that starts the reset.
5. Delete the variables, and write the result into ADR-0005.

## Results

| Date | Windows build | Commit | Case | Result |
|---|---|---|---|---|
