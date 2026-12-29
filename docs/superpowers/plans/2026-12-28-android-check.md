# Android check Implementation Plan

Story: E01-F03-S10
Communication: none

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** An AI agent operates the web panel in Chrome on an Android emulator or a real phone with the commands of one script, and one command cleans up.

**Architecture:** `android-check.cs` is a C# file-based app beside `dev-test.cs`. It owns the device (emulator or phone), one Chrome tab, and the state file; the npm package `chrome-devtools-mcp` works inside that tab and is called only through the script. Test data comes from `dev-test.cs`.

**Tech Stack:** .NET 11 file-based app, Android CLI, Android emulator, adb, Node.js with `chrome-devtools-mcp` 1.17.0, Chrome DevTools protocol over `ClientWebSocket`.

**Spec:** `docs/superpowers/specs/2026-12-28-android-check-design.md`

## Global Constraints

- Rules: `.agents/rules/deploy.md` (scripts), `csharp.md`, and `csharp-style.md`, sections Methods, Asynchronous calls, Comments, Naming, Constants. Methods aim for 10 lines, at most about 15.
- `ScriptFailure` for every expected failure; its message says what to do next. Exit codes: 0 success, 1 failure, 2 wrong usage.
- Everything the script creates is under `.scratch/android-check/` of the main checkout; the lock file is `.scratch/android-check.lock`.
- Package `chrome-devtools-mcp@1.17.0`, installed with `--ignore-scripts`. System image `system-images/android-37.2/google_apis_playstore/x86_64`. Minimum Chrome 149.
- Usage statistics and update checks off: `--no-metrics`, `CHROME_DEVTOOLS_MCP_NO_USAGE_STATISTICS=1`, `CHROME_DEVTOOLS_MCP_NO_UPDATE_CHECKS=1`, `--no-usage-statistics`, `--no-performance-crux`.
- Ports to the PC: 5090 and 8080. Allowed addresses of the package: `http://localhost:5090/*`, `http://localhost:8080/*`.
- Never read, show, or close a tab that the script did not open. Never stop or clear Chrome on a phone.
- Never print `.env`, User Secrets, or the state file of `dev-test`.
- Documents in English, no em-dashes, no hard-wrapped paragraphs, no mention of `docs/superpowers/` outside that folder.
- The scripts have no test project. Each task ends with runs whose expected output is given; they replace unit tests. `[run]` steps are done on the development PC from `src/`, with `$a = '../deploy/compose/scripts/android-check.cs'` and `$t = '../deploy/compose/scripts/dev-test.cs'`.

## Review Focus

1. The phone shows another app or another tab when `tap` runs: refuse, never touch it (Task 4).
2. Another program already uses port 9222, for example a desktop browser: the check still works (Task 3).
3. A wrong or outdated phone address: a clear message with the next step, and nothing left behind (Task 3).
4. `up` stops halfway (Ctrl+C, Chrome too old, panel down): `down` removes what exists so far (Tasks 3 and 5).
5. Text with quotes and Cyrillic letters in `page fill` and `page evaluate_script`: arrives and prints unchanged (Task 3).

## File Structure

All under `deploy/compose/scripts/`.

| File | Responsibility |
|---|---|
| `shared/ScriptFailure.cs`, `shared/LocalHttp.cs` | Moved from `dev-test/`; `LocalHttp` gets the readiness probe of `ApiHost` |
| `shared/FileLock.cs` | Exclusive lock file with a timeout, extracted from `StateStore` |
| `shared/NodeTools.cs` | Finds `node`, `npm`, `npx` on `PATH`, extracted from `BruCommand` |
| `shared/DetachedProcess.cs` | Starts a process with a log file and without inherited handles, extracted from `ApiHost` |
| `shared/CleanupStep.cs` | Runs one cleanup step and reports its failure, extracted from `DownCommand` |
| `android-check.cs` | Entry point: Ctrl+C, parsing, dispatch |
| `android-check/CommandLine.cs` | Invocation records, `Parse`, `Usage` |
| `android-check/CheckFolder.cs` | Every path, and the environment of Android processes |
| `android-check/CheckState.cs` | State record, its JSON context, `CheckStore` (lock, read, save, delete) |
| `android-check/InstallCommand.cs`, `RemoveCommand.cs`, `StatusCommand.cs` | One command each |
| `android-check/VirtualPhone.cs` | Creates, starts, settles, and stops the emulator |
| `android-check/Adb.cs` | adb calls for one device |
| `android-check/DevTools.cs` | Chrome's debugging port: readiness, version, open and close the own tab |
| `android-check/PageTool.cs` | Command line of the npm package: start, stop, run on the own page |
| `android-check/PageCommand.cs` | Allowed page commands and refused options |
| `android-check/Screen.cs` | Foreground check, keyboard, WebView bounds, rotation, whole-screen picture |
| `android-check/TouchCommands.cs` | `tap` and `visible` |
| `android-check/ScreenCommands.cs` | `rotate` and `screenshot` |
| `android-check/UpCommand.cs`, `DownCommand.cs` | Start and cleanup |

---

### Task 1: Shared code and a password for test parents

**Files:**
- Move: `dev-test/{ScriptFailure,LocalHttp}.cs` to `shared/`
- Create: `shared/FileLock.cs`, `shared/NodeTools.cs`, `shared/DetachedProcess.cs`, `shared/CleanupStep.cs`
- Modify: `dev-test.cs` (includes), `dev-test/StateStore.cs`, `dev-test/BruCommand.cs`, `dev-test/ApiHost.cs`, `dev-test/DownCommand.cs`, `dev-test/ZitadelUsers.cs`, `dev-test/ParentCommand.cs`
- Modify: `docs/operations/server-development.md` (row `parent` of the table in Test environment)

**Interfaces (produced):**
- `static class FileLock { static Task<FileStream> Acquire(string path, string busyMessage, CancellationToken) }`: creates the folder, tries every 200 ms for 60 s, then throws `ScriptFailure(busyMessage)`.
- `static class NodeTools { static string Find(string name) }`: `name` is `node`, `npm`, or `npx`; returns the full path, on Windows of `node.exe`, `npm.cmd`, `npx.cmd`; throws `ScriptFailure("<file> is not on PATH. Install Node.js.")`.
- `static class DetachedProcess { static Process Start(ProcessStartInfo, string logPath) }`, `static class CleanupStep { static Task<bool> Run(string item, Func<Task> action, CancellationToken) }`, `LocalHttp.IsReady(HttpClient http, Uri address, CancellationToken)` (`false` when nothing answers).
- `internal sealed record TestLogin(string UserId, string Email, string Password)`; `ZitadelUsers.Create` returns `Task<TestLogin>`.

Steps:
- [ ] Move the files and extract the helpers. The `dev-test` classes use them; their messages stay the same.
- [ ] `ZitadelUsers.NewUser` sends `password: { password: <value>, changeRequired: false }`. The password is random per user and contains upper case, lower case, a digit, and a symbol: `$"Aa1!{RandomNumberGenerator.GetHexString(16, lowercase: true)}"`.
- [ ] `ParentCommand` prints `sign-in: <email> / <password>` after `parent <n>: <id>`. The password is not stored in `state.json`.
- [ ] `server-development.md`, row `parent`: "Creates a parent with a verified email, an account, and a family, without a browser or an email, and prints the email and password for signing in to the panel".
- [ ] `[run]` `dotnet run $t -- up`, `parent`, `bru Families/get-family.yml`, `status`, `down`. Expected: `parent` prints the sign-in line, `bru` prints `200 GET`, `down` exits with 0.
- [ ] `[run]` `dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs` without arguments still builds and prints its usage.
- [ ] `dotnet csharpier check --config-path .csharpierrc ../deploy/compose/scripts` passes. Commit `feat: Give test parents a password`.

### Task 2: Install, status, and remove

**Files:** Create `android-check.cs`, `CommandLine.cs`, `CheckFolder.cs`, `CheckState.cs`, `InstallCommand.cs`, `StatusCommand.cs`, `RemoveCommand.cs`, `VirtualPhone.cs` (creation only).

**Interfaces (produced):**
- `closed record Invocation` with `InstallInvocation(bool LicenseAccepted)`, `UpInvocation(string? Phone)`, `PageInvocation(string Command, IReadOnlyList<string> Arguments)`, `TapInvocation(string Selector)`, `VisibleInvocation(string Selector)`, `RotateInvocation(Orientation Orientation)`, `ScreenshotInvocation(string Name)`, `StatusInvocation`, `DownInvocation`, `RemoveInvocation`; `enum Orientation { Portrait, Landscape }`. Screenshot names match `^[A-Za-z0-9-]+$`, otherwise wrong usage.
- `sealed record CheckFolder(string Root)`: `AndroidCli` (`cli/android.exe`), `Sdk` (`sdk`), `UserHome` (`home`), `AvdHome` (`home/avd`), `Adb` (`sdk/platform-tools/adb.exe`), `PackageFolder` (`node`), `PageToolEntry` (`node/node_modules/chrome-devtools-mcp/out/Default/gen/src/bin/chrome-devtools.js`), `Screenshots` (`screenshots`), `StatePath`, `LockPath`; `ProcessStartInfo Start(string fileName, IEnumerable<string> arguments)` sets `ANDROID_HOME`, `ANDROID_USER_HOME`, `ANDROID_AVD_HOME`; `void RequireInstalled()`.
- `sealed class CheckState { required string Serial; required bool IsPhone; int? DebugPort; string? BrowserContextId; string? TargetId; int? PageId; ScreenRotation? OriginalRotation }`, `sealed record ScreenRotation(string Automatic, string User)`.
- `sealed class CheckStore(CheckFolder)`: `Task<FileStream> Lock(ct)`, `Task<CheckState?> Read(ct)`, `Task<CheckState> Require(ct)` (failure: "No check is running. Start one with the up command."), `Task Save(CheckState)` (temporary file then move; no token, for the reason stated in `LockedState.Save`: what was created must reach the file after Ctrl+C), `void Delete()`.
- `VirtualPhone.Name = "brushka"`, `VirtualPhone.Image`, `Task Create(ct)`.

Steps:
- [ ] The folder is `.scratch/android-check` below `Repository.FindMainRoot`. `Script.Run` in `android-check.cs` as in `dev-test.cs`. Outside Windows it fails with "This script runs on Windows only." `Console.OutputEncoding` is UTF-8.
- [ ] `install` without the option prints `https://developer.android.com/studio/terms` and the option, exits with 1, creates nothing.
- [ ] `install` steps, each skipped when its result exists, each reported with `Report.Line`: download `https://dl.google.com/android/cli/1.1.17205650/windows_x86_64/android.exe` to a temporary name, compare its SHA-256 with `e269c90f03f14750050ee2d9f9d84e7caf1b3f86aea1b9f009c8099ea73d5d17`, then rename; `sdk install` of `platform-tools`, `emulator`, and the image (skipped when `adb.exe`, `emulator.exe`, and the image's `system.img` exist); virtual phone; `npm install --prefix <node> --ignore-scripts --no-audit --no-fund chrome-devtools-mcp@1.17.0`. A present package of another version is replaced.
- [ ] `VirtualPhone.Create` writes `brushka.ini` and `brushka.avd/config.ini` with exactly these values: `AvdId=brushka`, `PlayStore.enabled=true`, `abi.type=x86_64`, `avd.ini.displayname=Brushka`, `avd.ini.encoding=UTF-8`, `disk.dataPartition.size=6G`, `hw.cpu.arch=x86_64`, `hw.cpu.ncore=4`, `hw.gpu.enabled=yes`, `hw.gpu.mode=software`, `hw.keyboard=no`, `hw.lcd.density=420`, `hw.lcd.height=2400`, `hw.lcd.width=1080`, `hw.mainKeys=no`, `hw.ramSize=4096`, `image.sysdir.1=system-images/android-37.2/google_apis_playstore/x86_64/`, `tag.id=google_apis_playstore`, `target=android-37.2`, `vm.heapSize=228`.
- [ ] `status` prints what is installed and, with a state, device, tab, and later the keyboard (Task 4).
- [ ] `remove` always runs `down` first (Task 5 wires it) and stops with 1 when `down` fails, stops the script's adb server only when its executable lies in the folder, then deletes the folder and the lock.
- [ ] `[run]` `install` (exit 1, no folder), `install --accept-android-sdk-license` (exit 0), the same again (every line says `exists`, under 5 s), `status`, wrong arguments (exit 2, usage). Commit `feat: Install the Android check tools`.

### Task 3: Start a check and work in the page

**Files:** Create `Adb.cs`, `DevTools.cs`, `PageTool.cs`, `PageCommand.cs`, `UpCommand.cs`; extend `VirtualPhone.cs`.

**Interfaces (produced):**
- `sealed class Adb(CheckFolder folder, string serial)`: `Task<string> Shell(string command, ct)`, `Task<string> Run(string[] arguments, ct)` (both throw `ScriptFailure` with adb's message), `Task Reverse(int port, ct)`, `Task RemoveReverse(int port, ct)`, `Task<int> ForwardToChrome(ct)` (`forward tcp:0 localabstract:chrome_devtools_remote`, returns the port), `Task RemoveForward(int port, ct)`, `Task<bool> IsConnected(ct)`; static `Connect(CheckFolder, string address, ct)`, `Disconnect(...)`.
- `VirtualPhone`: `Task<string> Start(ct)` returns the serial; `Task Stop(ct)`; `Task<bool> IsRunning(ct)`.
- `sealed class DevTools(int port)`: `Task<Version> WaitUntilReady(ct)` (up to 90 s, asks `/json/version`), `Task<OwnTab> OpenTab(string url, TabKind kind, ct)` with `enum TabKind { Normal, Isolated }`, `Task CloseTab(string targetId, string? contextId, ct)`; `sealed record OwnTab(string TargetId, string? ContextId)`. Uses `Target.createBrowserContext`, `Target.createTarget`, `Target.closeTarget`, `Target.disposeBrowserContext` over `ws://127.0.0.1:<port>/devtools/browser/`. No other method, so nothing can list tabs. A tab that no longer exists counts as closed.
- `sealed class PageTool(CheckFolder folder)`: `Task Start(int port, ct)`, `Task Stop(ct)`, `Task<CommandResult> Run(string[] arguments, ct)`, `Task<int> FindPage(string marker, ct)` (reads the list of the package, which holds only tabs of the panel and Zitadel, keeps the line with the marker, and never prints the list), `Task<JsonNode?> Evaluate(int pageId, string function, ct)`. Runs `node <PageToolEntry>` directly, because the `.cmd` wrapper removes double quotes; UTF-8 output; `CHROME_DEVTOOLS_SESSION_ID=e01f0310`.

Steps:
- [ ] Addresses come from `DevEnvironment.PanelHostUrl` and `DevEnvironment.ZitadelUrl`; the ports are derived from them.
- [ ] `VirtualPhone.Start`: `android --no-metrics emulator start --headless brushka` through `DetachedProcess`, limit 5 minutes. After a cold start (uptime of the device below 3 minutes and no loaded snapshot) wait until `/proc/loadavg` is below 2, limit 5 minutes, then continue with a note.
- [ ] Prepare Chrome on the emulator only, on every `up`: `show_ime_with_hard_keyboard 1`, `/data/local/tmp/chrome-command-line` with `_ --disable-fre --no-default-browser-check --no-first-run`, `am set-debug-app --persistent com.android.chrome`, `pm grant com.android.chrome android.permission.POST_NOTIFICATIONS`.
- [ ] `UpCommand.Run`: hold the lock; refuse when a state exists; `RequireInstalled`; panel answers `200` at `http://localhost:5090/health/ready`, otherwise fail with the `dotnet run` command of the panel host; start or connect the device; save the state; ports; start Chrome; forward; `WaitUntilReady`; version at least 149, otherwise fail; open the tab with `http://localhost:5090/?androidCheck=<8 hex digits>`; start the package; find the page by that marker; navigate to `http://localhost:5090/`. The state is saved after each step that creates something.
- [ ] Phone: `adb connect` prints its failure with exit code 0, so check the text. On failure: "Cannot connect to <address>. Take the current address from the main Wireless debugging screen." and no state is saved. The tab is isolated.
- [ ] `PageCommand`: allowed commands exactly as in the spec; others print the allowed list and return 2. `--pageId`, `--sessionId`, and `--serviceWorkerId` (also as `--name=value`) are refused with 2. The page ID goes first, for `evaluate_script` as `--pageId <id>` after the function. Prints the package's output and returns its exit code, 1 when the output starts with `Error:`.
- [ ] `[run]` With `dev-test up`, `parent`, and the panel host: `up`; `page take_snapshot` shows `button "Create account"`; `page evaluate_script '() => "Привет, \"мир\""'` prints the text unchanged; `page` with `list_pages`, `select_page`, `new_page`, and `close_page` exits with 2; `page click 1_1 --pageId=1` exits with 2.
- [ ] `[run]` A listener on port 9222 while `up` runs: `up` succeeds. `up --phone 127.0.0.1:1`: the message above, exit 1, no `state.json`. Commit `feat: Open the panel on Android from a script`.

### Task 4: Touch, visibility, rotation, screenshots

**Files:** Create `Screen.cs`, `TouchCommands.cs`, `ScreenCommands.cs`; extend `StatusCommand.cs`.

**Interfaces (produced):**
- `sealed class Screen(Adb adb)`: `Task RequireChromeInFront(ct)` (`dumpsys window`, `mCurrentFocus` contains `com.android.chrome/`; failure "Chrome is not in front on the device."), `Task<bool> IsKeyboardOpen(ct)` (`mInputShown=true` in `dumpsys input_method`), `Task<PixelPoint> PageOrigin(ct)`, `Task Tap(PixelPoint, ct)`, `Task<ScreenRotation> ReadRotation(ct)`, `Task SetRotation(ScreenRotation, ct)` (writes, reads back, up to 5 times), `Task Capture(string file, ct)`; `readonly record struct PixelPoint(int X, int Y)`.
- `internal sealed record ElementPlace(double Left, double Top, double Right, double Bottom, double VisibleWidth, double VisibleHeight, double PixelRatio)` with `bool IsWholeVisible`, `bool IsMiddleVisible`, `PixelPoint Middle(PixelPoint origin)`.

Steps:
- [ ] `PageOrigin`: `RequireChromeInFront` first; `uiautomator dump` to a file on the device, read it, delete it; the first `android.webkit.WebView` node; up to 5 tries when there is none. The dump is never printed.
- [ ] The place of an element comes from one `evaluate_script`: `getBoundingClientRect()` minus `visualViewport.offsetLeft` and `offsetTop`, times `visualViewport.scale`; visible size is `visualViewport.width` and `height` times `scale`; the ratio is `devicePixelRatio`. The selector is embedded as a JSON string. The function returns `null` for a missing element and `"hidden"` when `document.visibilityState` is not `visible`. Failures: "No element matches <selector>." and "The tab of the check is not in front."
- [ ] `tap`: middle not visible: exit 1 with "<selector> is not in the visible part of the page (keyboard open|closed)."; otherwise touch and print `tapped: <x>,<y>`. `visible`: prints `yes`, `partly`, or `no` and the keyboard state; exit 0 for `yes`, 1 otherwise.
- [ ] `rotate`: save the original rotation in the state before the first change; portrait is `accelerometer_rotation 0`, `user_rotation 0`; landscape is `user_rotation 1`; wait up to 15 s until `screen.width > screen.height` has the wanted value (not the size of the page, whose height changes with the keyboard), then print `innerWidth` and `innerHeight`.
- [ ] `screenshot`: emulator `screencap -p` to a file, `adb pull`, delete; phone `take_screenshot --filePath`. Prints the full path.
- [ ] `[run]` On the registration page of Zitadel: `tap 'input[name=firstname]'`, `visible 'input[name=firstname]'` says `yes` and keyboard open; type; `tap 'input[name=lastname]'` with the keyboard open and `document.activeElement.name` is `lastname`; `rotate landscape`; a button covered by the keyboard is `no` and `tap` on it exits with 1; `tap` on a visible heading closes the keyboard, and then `tap` on the same button works; `screenshot` shows the keyboard (open the picture).
- [ ] `[run]` `adb shell input keyevent 3` (home screen), then `tap`: "Chrome is not in front on the device.", exit 1. Commit `feat: Touch, turn, and capture the Android screen`.

### Task 5: Clean up

**Files:** Create `DownCommand.cs`; wire `RemoveCommand.cs`.

Steps:
- [ ] `down` holds the lock and runs each step on its own, through `CleanupStep.Run`. When a step failed, the state stays and the exit code is 1. Order: tab, package, rotation, reverse ports, forward, Chrome (emulator only: `am force-stop`, `pm clear`, `input keyevent 3`), device (`emulator stop` and wait until `adb devices` no longer shows it and no `qemu` process of the folder is left, or `adb disconnect <address>`), state.
- [ ] When the emulator is gone, the steps for the tab, ports, rotation, and Chrome are skipped with `gone with the emulator`. When a phone is not connected, `down` tries to connect once; if that fails it keeps the state, exits with 1, and says that the tab and the rotation could not be restored.
- [ ] Without a state: "No check is running.", exit 0; an emulator named `brushka` that still runs is stopped.
- [ ] `[run]` Normal: `down` exits with 0; `adb devices` is empty; no `qemu` or `node` process of the folder; the next `up` starts from the saved state in under 30 s.
- [ ] `[run]` Failures: (a) `adb shell am force-stop com.android.chrome` during a check, then `down`: 0. (b) kill `qemu-system-x86_64-headless`, then `down`: 0. (c) Ctrl+C during `up`, then `down`: 0. Commit `feat: Clean up after an Android check`.

### Task 6: Guide, skill, license, and backlog

**Files:**
- Create: `docs/operations/android-check.md`, `.agents/skills/android-check/SKILL.md`
- Modify: `docs/operations/server-development.md` (replace the section "Check the panel on an Android phone" with one sentence and a link, keep the heading so that old links work), `docs/operations/local-development.md` (guide table), `.agents/README.md`, `AGENTS.md`, `.agents/skills/manual-test/SKILL.md` (row in "Where to look"), `docs/architecture/decisions/0011-license-agpl.md`, `docs/backlog/epics/E01-platform.md`, `docs/backlog/epics/E09-web-panel.md:90` (link)

Steps:
- [ ] Guide: what it needs (Windows Hypervisor Platform with `Enable-WindowsOptionalFeature -Online -FeatureName HypervisorPlatform`, Node.js version range `^20.19.0 || ^22.12.0 || >=23`, dev stack), install and remove, command table, phone over Wi-Fi with pairing, what the debugging port exposes, measured memory, disk, and times, troubleshooting (Chrome too old, PC graphics card, address changed).
- [ ] Skill: frontmatter `name: android-check` and a `description` starting with "Use when"; the check from start to end, the choice between `tap` and `page click`, the 10 seconds between password attempts, phone rules (ask for the address, only the own tab), cleanup always, report. Link to the guide instead of repeating it.
- [ ] ADR-0011: a row in "Build-only tools" for Android CLI, emulator, platform tools, and system image (Android SDK terms, used only to check the panel, never shipped, owner decision of 2026-12-28), and `chrome-devtools-mcp` 1.17.0 (BSD-3-Clause) among the tools checked by hand.
- [ ] Backlog: the two criteria as worded in the spec, status, notes with the decisions, numbers, and what stays manual.
- [ ] `git grep` for the old anchor and for em-dashes in the changed files. Commit `docs: Add the Android check guide and skill`.

### Task 7: Full check and pull request

- [ ] `[run]` The whole flow of the spec on the emulator, following only the skill text: sign in with the test parent, Family, Devices, Rules, both orientations, screenshots, console without errors, `down`, `dev-test down`. Compare `select count(*) from identity.parents` of `brushka` before and after: equal. The user of the test parent is gone from Zitadel (`GET /v2/users/<id>` answers 404). Measure memory and disk, and put the numbers into the guide.
- [ ] `[run]` The same on the owner's phone (ask for the current address). The owner confirms that their tabs and rotation are unchanged.
- [ ] `[run]` `remove`: no folder, no process. Then `install` again from nothing.
- [ ] Definition of done: `dotnet build server.slnf`, `dotnet csharpier check .`, the check of the script folder, the inspection gate. Then push and open the PR as in section 8 of `start-story`.
