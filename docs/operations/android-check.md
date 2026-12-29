# Check the panel on Android

How to open and operate the web panel in Chrome on an Android emulator or on a real phone. One script, [`android-check.cs`](../../deploy/compose/scripts/android-check.cs), does it for people and for AI agents; agents use it through the skill [android-check](../../.agents/skills/android-check/SKILL.md). Windows 11 only. Checked on 2026-12-29 with Android 17 and Chrome 149 in the emulator, and with Android 14 and Chrome 155 on a phone.

Run every command from `src/`, also in a worktree:

```
dotnet run ../deploy/compose/scripts/android-check.cs -- <command>
```

## Install

1. Turn on the Windows Hypervisor Platform once, in PowerShell as administrator, and restart the PC: `Enable-WindowsOptionalFeature -Online -FeatureName HypervisorPlatform`. A real phone does not need it.
2. Install Node.js 20.19, 22.12, 23, or later.
3. Read the [terms of the Android SDK](https://developer.android.com/studio/terms). They cover the emulator, the platform tools, and the system image.
4. Run `install --accept-android-sdk-license`. It downloads about 3 GB in three to four minutes. Run it again to add what is missing.

The versions of all tools are fixed in the script, and `install` replaces another version. It refuses while a check runs. Everything goes into `.scratch/android-check/` of the main checkout and serves all worktrees. `remove` deletes it again. It keeps `%USERPROFILE%\.android\adbkey`, the key a paired phone knows this PC by.

| Need | Emulator beside the dev stack |
|---|---|
| Memory | 3 to 5 GB |
| Disk | 13 GB: 5.6 GB tools and system image, about 7 GB virtual phone after the first start |
| Start | About 20 seconds from the saved state, up to 2 minutes without one, and about 4 minutes the very first time |

## Run a check

1. Start the [test environment](server-development.md#test-environment) and create a parent. The command prints the email and password:

```
dotnet run ../deploy/compose/scripts/dev-test.cs -- up
dotnet run ../deploy/compose/scripts/dev-test.cs -- parent
```

2. Start the panel host of the same checkout in another terminal: `dotnet run --project web/host/Brushka.Web.Host`. Port 5090 must be free, so stop the compose service `web` first.
3. Run `up`, then the commands below.
4. At the end run `down`, stop the panel host, and run `dev-test.cs -- down`.

| Command | What it does |
|---|---|
| `up` | Starts the emulator without a window, clears Chrome, turns the screen to portrait, and opens the panel in a new tab |
| `up --phone <address:port>` | Connects to a paired phone and opens the panel in an incognito tab. Does not clear Chrome or turn the screen |
| `page <command> [arguments]` | Works inside the tab: `take_snapshot`, `click`, `fill`, `type_text`, `press_key`, `navigate_page`, `evaluate_script`, `take_screenshot`, `list_console_messages`. The script adds the page ID. These are commands of [chrome-devtools-mcp](https://github.com/ChromeDevTools/chrome-devtools-mcp) |
| `tap <css selector>` | Touches the middle of an element. Waits up to 10 seconds for the element. Fails when it is hidden, when the keyboard or another element covers its middle, or when it is outside the screen |
| `visible <css selector>` | Prints `yes`, `partly`, or `no`, and whether the keyboard is open. A hidden element, or one with another element over its middle, is `no`. Exit code 0 only for `yes` |
| `rotate portrait`, `rotate landscape` | Turns the screen |
| `screenshot <name>` | Emulator: the whole screen with the keyboard. Phone: the page only, because Android returns a black picture of an incognito tab. The picture is a little higher than the visible page, so an empty strip at the bottom is not a defect |
| `status` | What is installed, the running check, the keyboard |
| `down` | Closes the tab, restores the rotation, removes the port forwards, and stops the emulator or disconnects the phone. Run it also after a failure; when it exits with 1, run it again |
| `down --phone <address:port>` | The same when the address of the phone has changed since `up`. Refuses another phone |

Exit codes: 0 success, 1 failure, 2 wrong usage. One check runs at a time on a PC.

## Use a real phone

Android 11 or later, Chrome 149 or later, phone and PC in the same home network. No cable.

1. On the phone, turn on the developer options and "Wireless debugging".
2. Once per PC: tap "Pair device with pairing code", and run `.scratch\android-check\sdk\platform-tools\adb.exe pair <address:port>` in the main checkout with the address and the code from that window.
3. Run `up --phone <address:port>` with the address from the main "Wireless debugging" screen. The port differs from the one for pairing and changes from time to time.
4. After `down`, turn "Wireless debugging" off.

What the script does on the phone:

- It opens one incognito tab, so your own session in the panel is not used, and closes only this tab. It stops and clears nothing else.
- Chrome's debugging port, which the script uses, gives access to the whole browser. The script never shows, changes, or closes another tab, but while a check runs every program on the PC could.
- To find its own tab, the script gets the titles and addresses of open tabs of the panel and Zitadel. It does not print them.
- `tap` and `visible` add a tiny element with a random name to the page for a moment and ask Android whether it is on the screen. `tap` asks again in the same command that touches. When another app or tab is in front, nothing is touched.
- When Chrome covers the sign-in page with an offer to use a password saved on the phone, `tap` and `visible` close the offer with the Back key. They do this only for the addresses of the panel and Zitadel, and never choose an account. The keyboard is closed after that: `tap` the field again.
- When the Wi-Fi connection was lost, the next command restores it and says so. Reload the page then.
- `adb` does not connect to the phone by itself while the script uses it. `down` also stops the `adb` server of this installation.
- `rotate` changes the rotation setting of the phone; `down` restores it.

## Troubleshooting

- `up` says that the panel does not answer: start the panel host (step 2 above).
- A build or the inspection gate fails with `MSB3027` or `MSB3021` (cannot copy a file): the running panel host keeps its files in use. Stop it first.
- `The emulator did not start`: see the log file that the message names. `.scratch\android-check\sdk\emulator\emulator.exe -accel-check` says whether the Windows Hypervisor Platform works.
- The panel on a phone loads for a minute or shows "Something went wrong": check the connection with `ping` to the phone. Lost packets mean bad Wi-Fi; 5 GHz near the router helped.
- `Cannot connect to <address>`: the port of "Wireless debugging" has changed, or the phone is not paired.
- The phone of a check cannot be reached any more (switched off for good, given away, debugging no longer possible): delete `.scratch/android-check/state.json` in the main checkout, then `up` works again. The phone keeps the incognito tab and the rotation setting of the check: close and set them by hand.
- The address of the phone changed during a check, for example after a restart: run `down --phone <new address:port>`.
- `The page tool has stopped`: run `down`, then `up`.
- `The tab of the check is not in front on the device`: another tab of Chrome covers it. Go back to the tab of the check, or run `down`, then `up`.
- `Chrome is not in front on the device`: a dialog or another app covers it. On the emulator `screenshot` shows what.
- Do not change the emulator to the graphics card of the PC (`hw.gpu.mode=host`): in a test it needed 168 seconds to start and then exited by itself.
- The panel needs a browser with WebAssembly exception handling. Chrome 133 in the system image of Android 16 has none, so the panel does not start there.
