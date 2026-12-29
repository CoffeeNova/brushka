# Checking the panel on Android

Story: E01-F03-S10
Communication: none

## Intent

An AI agent has to see and operate the web panel in Chrome on Android by itself: open it, sign in, type with the on-screen keyboard open, turn the screen, look at the result, and leave nothing behind. The next stories add screens with forms, and there the keyboard can cover a field or a button. The result is a tool the agent drives step by step, not a fixed scenario, because every story checks a different screen.

## Goals

- One set of commands for the emulator and for a real phone.
- The check runs without the owner. Only a real phone needs them, to turn on "Wireless debugging" and give the address.
- An element that the keyboard covers is reported as covered, not clicked anyway.
- Test data never reaches the owner's database `brushka`.
- One command cleans up, also after a failure, and says what it could not remove.

Non-goals: automated browser tests (E15-F03-S01), Android in CI, iPhone, a phone over a USB cable, checks of the native Android app.

## Parts

| Part | What it does |
|---|---|
| `deploy/compose/scripts/android-check.cs` with `android-check/` | Installs and removes the tools, starts the emulator or connects the phone, opens the tab, taps, turns, takes screenshots, cleans up |
| [`chrome-devtools-mcp`](https://github.com/ChromeDevTools/chrome-devtools-mcp) 1.17.0 (BSD-3-Clause), its command line | Works inside the page: text snapshot, fill, type, console. The agent calls it only through the script |
| `deploy/compose/scripts/dev-test.cs` (exists) | API with the separate database `brushka_test`, and the test parent |
| `docs/operations/android-check.md` | Guide for people: install, use, phone, sizes, removal |
| `.agents/skills/android-check/SKILL.md` | When and how an agent uses the script |

The script sits beside `dev-test.cs` because both serve the local dev stack and share `shared/`. Code that both need moves from `dev-test/` to `shared/`.

## Commands

From `src/`: `dotnet run ../deploy/compose/scripts/android-check.cs -- <command>`

| Command | Behavior |
|---|---|
| `install --accept-android-sdk-license` | Downloads Google's Android CLI 1.1.17205650 and checks its SHA-256, installs emulator, platform tools, and the system image, creates the virtual phone, installs the npm package without its install scripts. Without the option it prints the link to the terms and stops. Repeating it installs only what is missing |
| `up` | Starts the emulator without a window, forwards the ports, opens the panel in a new tab |
| `up --phone <address:port>` | The same on a paired phone, in an isolated (incognito) tab |
| `page <command> [arguments]` | Runs one command of the package on the tab of the script. The script adds the page ID |
| `tap <css selector>` | A real touch in the middle of the element. Waits up to 10 seconds for the element. Fails when the element is missing or the middle is outside the visible part of the page |
| `visible <css selector>` | Says whether the whole element is in the visible part, and whether the keyboard is open |
| `rotate portrait` or `rotate landscape` | Turns the screen and waits until the page has the new size |
| `screenshot <name>` | Emulator: the whole screen with the keyboard. Phone: only the page |
| `status` | Device, tab, keyboard, what is installed |
| `down` | Cleans up (below) |
| `remove` | Runs `down`, then deletes everything that `install` created |

Exit codes as in `dev-test.cs`: 0 success, 1 failure, 2 wrong usage.

`page` accepts only `take_snapshot`, `click`, `fill`, `type_text`, `press_key`, `navigate_page`, `evaluate_script`, `take_screenshot`, and `list_console_messages`. Commands that list, select, open, or close tabs are refused.

## A check from start to end

1. `dev-test.cs -- up`, then `dev-test.cs -- parent`, which now also prints the email and a password.
2. The panel host from the same checkout, in the background: `dotnet run --project web/host/Brushka.Web.Host`. Its default API address is the API of `dev-test`.
3. `android-check.cs -- up`. It stops with a hint when `http://localhost:5090/health/ready` does not answer.
4. The agent signs in on the screen with `page` and `tap`, and checks its screen.
5. `android-check.cs -- down`, stop the panel host, `dev-test.cs -- down`.

## Behavior in detail

- Everything installed or created is in `.scratch/android-check/` of the main checkout: SDK, virtual phone, npm package, screenshots, `state.json`. One installation serves all worktrees. `ANDROID_HOME`, `ANDROID_USER_HOME`, and `ANDROID_AVD_HOME` point there for the processes of the script only.
- Virtual phone: 1080x2400 at 420 dpi, 4 GB RAM, 4 cores, software graphics, no hardware keyboard, system image `system-images/android-37.2/google_apis_playstore/x86_64`.
- Start: from the saved state of the last clean stop when there is one, otherwise a cold start. After a cold start the script waits until the load of the virtual phone has dropped, with a limit.
- `down` closes Chrome before it stops the emulator. If Chrome still runs, the emulator throws its saved state away.
- Chrome counts as ready when its debugging port answers, not after a fixed time.
- Ports to the PC: 5090 and 8080. Mailpit (8025) is not needed, because the test parent has a verified email.
- Tap position: the element's rectangle and `visualViewport` from the page, plus the bounds of the WebView from `uiautomator dump`. The first dump can be empty, so it is repeated.
- `down` works through its steps one by one and continues after a failed one: close the own tab, stop the package's daemon, restore the rotation settings and read them back, remove the own port forwards, then stop the emulator or disconnect the phone. If a step failed, `state.json` stays, the exit code is 1, and `down` can run again.
- One check at a time per machine. `up` is refused while `state.json` shows a running check.
- Usage statistics and update checks of the Android CLI and the package are off.

## Real phone

- Connected over Wi-Fi only. The owner pairs it once and gives the current address.
- Chrome's debugging port gives access to the whole browser. The owner allowed that for development. The script still never reads or closes a tab that it did not open. It opens the tab itself and keeps its ID, so cleanup needs no list. The package sees only tabs with an address of the panel or Zitadel; the script takes the line with the marker of its own tab from that list and never prints the rest. The limit needs Chrome 149, so `up` refuses an older one.
- The isolated tab is needed because a normal tab opens the panel with the owner's own session.
- Android returns a black picture for an incognito tab, so `screenshot` takes the page only. Whether the keyboard covers something is answered by `visible` and `tap`.
- Chrome and its data on the phone are never stopped or cleared.

## Security

- `dev-test.cs -- parent` gives each parent a random password and prints it. It opens only a user of the local Zitadel, which listens on `127.0.0.1`, and `dev-test.cs -- down` deletes the user.
- The debugging port is forwarded to `127.0.0.1` of the PC. While a check runs, every local program can use it. Accepted for a development machine, stated in the guide.
- No data about children is collected, no cost, nothing is shipped.

## Decisions

| Topic | Options | Decision and reason |
|---|---|---|
| Tool for the page | Own C# client for the DevTools protocol; Android CLI alone; Playwright; `chrome-devtools-mcp` plus a small script | The last one (owner). The page part exists and is maintained; only the Android part is ours |
| License of the Android SDK | | Accepted by the owner. Recorded in ADR-0011 as a tool for checks only, never shipped |
| Access to the phone's browser | | Allowed by the owner for development. The own rule stays: no other tab is touched |
| Test data | Database `brushka` through the compose service `web`, with deletion afterwards; `brushka_test` through `dev-test.cs` | Proposed: `brushka_test`. It is dropped as a whole, and nothing has to be deleted from the owner's database |
| Sign-in | A script command; steps by the agent | Proposed: by the agent, with the commands it uses for every screen. A scripted sign-in would break with each change of Zitadel's pages |
| System image | Android 16 with Chrome 133; Android 17 with Chrome 149 | Android 17. The panel does not start in Chrome 133, which lacks WebAssembly exception handling |
| Graphics | PC graphics card; automatic; software | Software. With the card a cold start took 168 s and the emulator then exited by itself |
| Memory of the virtual phone | 2 GB; 4 GB | 4 GB. With 2 GB Chrome's page processes died during the sign-in |
| Click while the keyboard is open | `click` of the package; a real touch | Real touch. On the owner's phone the package's click only closed the keyboard and still reported success |

## Measured on the development PC (2026-12-28)

- Cold start about 50 to 60 s, then up to 4 minutes until the first start has settled. Start from the saved state 6 s, Chrome ready 3 to 5 s later.
- Memory: 3 to 5 GB for the emulator beside the running dev stack.
- Disk: SDK with one image about 6 GB, virtual phone about 7 GB.

These come from the spike. The guide gets the numbers of the finished script.

## Changes to the story

- "The script and the skill never list, read, or close other tabs of the phone" becomes: "The script never reads, shows, or closes a tab that it did not open. For development it may connect to Chrome's debugging port, which covers the whole browser."
- "A committed script drives the panel ... signs in, visits the sections" becomes: "With the commands of a committed script, the same for the emulator and a real phone, an agent opens a tab of its own, signs in with a test account, visits the sections, turns the screen, takes screenshots, and cleans up, also after a failure."

## Acceptance checks

The scripts in `deploy/` have no test project, and an emulator does not run in CI, so these are runs by hand with recorded output. No code under `src/` changes.

| Criterion | Check |
|---|---|
| Install and remove | `install` into an empty folder, a second `install` changes nothing, `remove` leaves no folder and no process |
| License option | `install` without the option downloads nothing and exits with 1 |
| Whole flow on the emulator without the owner | Section "A check from start to end": sign in, visit Family, Devices, and Rules, type with the keyboard open, both orientations, screenshot shows the keyboard |
| Covered element | `tap` and `visible` on a button under the open keyboard report it as covered; the same button succeeds after the keyboard is closed |
| Cleanup after a failure | Kill Chrome, then the emulator, during a check: `down` exits with 0, no process, port forward, or state is left |
| Phone | The same flow over Wi-Fi. The number of tabs is not read; the owner confirms that their tabs and rotation setting are unchanged |
| Other tabs | `page list_pages`, `select_page`, `new_page`, and `close_page` are refused with 2 |
| Test data | No new row in `identity.parents` of `brushka`; the Zitadel user is gone after `dev-test.cs -- down` |
| Emulator and dev stack together | Memory and disk measured during the flow and written into the guide |
| Script quality | Builds without warnings, `dotnet csharpier check` passes, inspection gate passes, `dev-test.cs` still works after the move to `shared/` |

## Documents to change

- New guide and skill. The section "Check the panel on an Android phone" moves from `server-development.md` into the guide; the old place keeps a link.
- `AGENTS.md`: one line that points to the skill. `local-development.md`: the guide joins the overview. `manual-test` skill: a row in "Where to look".
- `server-development.md`: `dev-test.cs -- parent` prints email and password.
- ADR-0011: Android SDK tools in "Build-only tools", `chrome-devtools-mcp` as a hand-checked npm tool.
- `E01-platform.md`: criteria above, notes, status.
