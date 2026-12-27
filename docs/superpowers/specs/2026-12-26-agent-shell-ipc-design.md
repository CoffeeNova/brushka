# Agent shell and IPC

Story: E07-F01-S01
Communication: comm/e07-f01-s01

## Intent

The agent is an empty Avalonia process today. This story gives it a tray icon with an "About" window and a private channel to the service. Pairing, the "time is up" overlay, warnings, and idle reporting build on this channel. The agent stays without authority: it shows and asks.

## Goals

- One agent per sign-in, connected to the service over a named pipe that only this user and SYSTEM can open.
- The service notices an agent that hangs and replaces it.
- Signing out of Windows does not make the service start the agent again.
- The child sees that the PC is managed, and the time left as soon as the service knows it.

Non-goals: computing the time left (E06-F06-S02 and later), path and signature check of the agent (E08-F01), idle reporting (M2), tray popup (E07-F02), theme and language choice (E07-F08), a final logo.

Anti-goals: killing healthy agents (slow sign-in, sleep), a restart loop that fills the log, a stale or invented time shown to the child, a SID or name in a log.

## Behavior

### Channel

1. For every agent start the service creates a new pipe named `Brushka.Agent.<32 random hex digits>` before the process, and passes the name as `--pipe <name>`. The executable is still given as the application name, so Windows never parses its path from the command line.
2. Pipe rights: SYSTEM full control; the SID of the sign-in only read data, write data, read and write attributes, read permissions, synchronize; network logons denied; no inheritance. One instance, `FirstPipeInstance`, asynchronous, byte mode, buffers of 4096 bytes. The same server object is reused (`Disconnect`, then wait again), so the name is never free while the agent runs.
3. The service accepts only the process ID it started. Another process is disconnected and logged, and the service waits 1 second before it accepts again.
4. Messages are UTF-8 JSON, one object per line, at most 16 KB, with a `type` property. The agent sends `hello` (protocol version) first, then `heartbeat` every 5 seconds. The service answers a valid `hello` with `welcome` (protocol version) and may send `timeLeft` (whole minutes, or null for unknown) at any time after it. No message from the agent is a command to change anything.
5. The version is 1. Service and agent are installed together, so any other version, an unknown type, invalid JSON, a line that is too long, or a heartbeat before `hello` ends the connection. No compatibility between versions.
6. The agent reconnects to the same pipe 1 second after a lost connection, until it is ended. After a service restart it does not: the service ends leftover agents at its start and starts new ones, which connect themselves.

### Hung agent

1. The heartbeat proves that the UI thread works: before each one, the agent runs an empty action on the UI thread and waits for it.
2. No heartbeat for 30 seconds: the service ends the agent and starts it again with the usual delays (1, 2, 5, 10 seconds). The first valid `hello` may take 60 seconds from the process start, because a sign-in on a slow PC is slow.
3. The time is measured with `IUnbiasedClock`, so sleep does not count. The channel checks every 5 seconds.
4. A connection loss alone does not end the agent; the missing heartbeat does.

### Sign-out

1. Windows tells the agent that the session ends (Avalonia raises `ShutdownRequested` of the desktop lifetime for `WM_QUERYENDSESSION`). The agent then exits with code 3, "session ending", when Windows gives it the time. On the VM (build 26300.9457) Windows ended it first at every sign-out, with `0x40010004` (DBG_TERMINATE_PROCESS). A start in a closing session fails with `0xC000026B` (STATUS_DLL_INIT_FAILED_LOGOFF). The process adapter of the service reports both as code 3.
2. After this exit code the service waits 30 seconds instead of 1. When the sign-in ends in that time, the supervision ends and nothing is started. When it is still there, for example because the user cancelled the sign-out, the agent is started again.
3. The backoff series does not change through this exit.
4. Two children signed in at the same time have separate agents, pipes, and supervisions. Signing out one never touches the agent of the other. Switching users without signing out keeps both agents running and sending heartbeats.
5. An agent that Windows ends before it can react is covered by the two statuses in item 1. Another status keeps the normal restart delays.
6. Limit: while another application holds the sign-out for more than 30 seconds, the sign-in still exists and one start every 30 seconds is tried. It fails at once and shows nothing. Windows does not tell the service that a sign-out is pending, and a fixed end of the wait is needed for a cancelled sign-out.
7. A child can end their own agent with code 3 and so delay its return to 30 seconds. Accepted: the agent has no authority. E06-F04-S01 must count the missing agent from its first absence, not from the next start.

### One instance

- An agent started without a valid `--pipe` argument exits with code 2 and shows nothing.
- The tray icon appears after the first `welcome`. A copy that a child starts with the pipe name of the real agent gets no `welcome` and exits with code 2 after 10 seconds, without an icon. The same limit applies to the real agent, which the service then starts again.
- Accepted: the agent does not check who owns the pipe. A child who writes their own pipe server can show themselves a second icon with an invented time, as with any program of their own. The agent of the service is not affected, because its pipe name is random and new.

### Tray

- Icon for every signed-in user, parents included. It stays when the connection is lost.
- Tooltip: `Brushka: 1 h 20 min left` (localized) when the time is known, otherwise only `Brushka`. Unknown means: never told, null, or not connected. On disconnect the old number disappears at once. Under one hour only minutes; exact hours without minutes; zero as 0 minutes.
- The service sends no `timeLeft` in this story, because the PC has no limits before sync. On a real PC the tooltip is `Brushka`.
- Avalonia adds the icon again when the taskbar appears ([12.2.0 source](https://github.com/AvaloniaUI/Avalonia/blob/12.2.0/src/Windows/Avalonia.Win32/TrayIconImpl.cs)), so no own code for it.
- Menu: one item, "About". No "Exit": the service would start the agent again.

### About window

- Small fixed-size window: name, version, "License: AGPL-3.0-or-later", link "Source code of this version". The link opens `https://github.com/CoffeeNova/brushka/tree/<commit>` in the default browser.
- Version and commit come from the assembly: the .NET SDK writes `<version>+<commit>` into the informational version. Without a commit the link opens the repository root.
- A second click on "About" brings the open window to the front.
- All colors and sizes from theme tokens; the light theme is merged in `App.axaml`.

### Icon

A white lowercase "b" on a circle in the accent color of the light theme (`#3B5BDB`), drawn from simple shapes, no font. Temporary until there is a logo. One committed `.ico` with 16, 20, 24, 32, 48, and 256 pixels, used for the tray, the window, and the executable.

### Language

All seven supported languages from the start: English (default), Russian, Spanish, French, Italian, Portuguese (Brazil), Simplified Chinese. The Windows display language decides. Resource files use neutral cultures (`AgentText.resx`, `.ru`, `.es`, `.fr`, `.it`, `.pt`, `.zh-Hans`), so .NET's own fallback gives the same result as the server's locale table: `ru-KZ` is Russian, `pt-PT` is Brazilian Portuguese, `zh-TW` is English.

### Logs

The agent writes no log files. The service logs, with the session number only:

| Event | Level |
|---|---|
| Agent connected, agent disconnected | Information |
| Another process refused, once per agent run | Warning |
| Invalid message or version, with the kind of problem, never the content; once per agent run | Warning |
| Agent does not respond and is ended: once until an agent of this sign-in sends a heartbeat again | Warning |
| Pipe cannot be created (error code), once per series of equal errors | Warning |
| Session is ending, next start in 30 seconds if it stays | Information |

### Console mode

`--console` still starts no agents. It opens one pipe with the fixed name `brushka-dev` for the current user, without a process ID check and without ending a silent agent. The launch profile of the agent passes `--pipe brushka-dev`. There the agent reconnects after a restart of the service.

## Acceptance criteria and tests

| Criterion | Proof | Level |
|---|---|---|
| Messages keep their format | Contract tests: exact JSON of every message, both directions; too long, unknown, invalid, and split lines | Unit |
| Hello, welcome, heartbeat; refused version and order | Channel tests over in-memory streams | Unit |
| Heartbeat per sign-in, 30 and 60 second limits, sleep does not count | Channel and supervisor tests with fake clocks: at the limit and just before it; silence in session 1 leaves the agent of session 2 alone | Unit |
| Foreign process refused, the real agent still connects | Channel test with a fake pipe | Unit |
| Pipe rights and process ID | Real pipe: the ACL has exactly the three rules; a client of the current user connects and exchanges messages; a pipe for another SID refuses the current user; a second client cannot connect; the process ID is right | Integration |
| Pipe name reaches the agent | Command line text test; the rest on the VM | Unit, manual |
| No restart at sign-out, restart when the sign-out was cancelled, other session untouched | Supervisor tests with exit code 3; adapter tests for the two Windows statuses | Unit, integration |
| Agent reconnects, stops on shutdown, exits without `welcome` | Agent connection tests with a fake connector and clock | Unit |
| No heartbeat while the UI thread is blocked | Agent test with a held dispatcher | Unit |
| Tooltip | Every row of the tray behavior in English and Russian; empty after a disconnect | Unit |
| About | Version and commit parsing, link with and without a commit, one window only | Unit |
| All languages complete | Every resource file has the same keys and placeholders; culture fallback for `ru-KZ`, `pt-PT`, `zh-CN`, `zh-TW`, `de-DE` | Unit |
| Console mode opens the development pipe, service mode does not | `ServiceHostFactoryTests` | Integration |
| No SID in logs | Log tests of channel and supervisor | Unit |

There is no endpoint and no family data, so cross-family tests do not apply. `Avalonia.Headless` is not used; the window and icon are checked by hand.

### Manual checks

New cases, next free numbers from 30, in `docs/operations/test-scenarios/windows-sessions.md`:

- Sign in: the icon appears, tooltip `Brushka`, "About" opens once, the link opens the installed commit.
- Restart Explorer, and sign in right after a PC start: the icon is there.
- Sign out through the Start menu, with `logoff`, and by a PC restart: with no application holding the sign-out, no line reports an agent start in that session after the sign-out began. When one does, record the exit code of the ended agent and ask the designer before changing the design.
- Two children signed in, sign out one: the agent of the other keeps its process ID.
- Cancel a sign-out that an unsaved Notepad document holds: the agent is back within about 30 seconds.
- Suspend the agent process: it is ended after 30 to 35 seconds and started again; one warning.
- Start the installed agent by hand, without and with the pipe name of the running one: it exits, no second icon, the real agent stays connected.
- Windows display language Russian: Russian texts.
- Sleep and wake on a real PC (the VM cannot sleep): the agent is not restarted.

Case 16 is repeated, then case 11 last.

## Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| A pipe with a random name for every agent start | Children cannot disturb each other's channel or take the name first, and a copy has no channel. Needs a start argument; no reconnect across a service restart | Chosen by the owner |
| One pipe with a fixed name for all agents | Simple discovery, but every user of the PC can occupy connections or create the name before the service | Rejected |
| One instance through a named mutex | A copy started by the child could take it first and block the real agent | Rejected |

## Decisions

Owner, 2026-12-26:

- Unknown time left shows nothing instead of "unknown". The calculation moves to E06-F06-S02.
- A silent agent is ended after 30 seconds and started again, in this story.
- A pipe per agent start. The criterion "reconnects after service restart" becomes "reconnects after a lost connection; a restarted service starts new agents".
- Icon for everybody, no "Exit", lowercase "b", no agent log files.
- Language follows Windows for all supported languages, not only Russian and English.
- New package `Avalonia.Themes.Simple` 12.2.0 (MIT). Reason: menu and buttons have no look without a theme, and Fluent brings its own palette.
- The service must not start the agent again after a sign-out.

Designer, for the owner to check:

- A sign-out held by another application for over 30 seconds can cause one agent start (Sign-out, 6). The alternative, a native window hook that waits for the final `WM_ENDSESSION`, is more code for a harmless case.
- The agent does not verify the pipe server (One instance).
- The explicit pipe ACL is part of this story, not of E08-F01: with the [default rights](https://learn.microsoft.com/en-us/windows/win32/ipc/named-pipe-security-and-access-rights) an agent of a standard user could only read. Path and signature stay in E08-F01.
- The icon appears after the first answer of the service, not before. Reason: a copy started by the child must not show a second icon.
- 60 seconds for the first contact, 30 seconds after a sign-out exit, 10 seconds for an agent without an answer.
- The agent uses `Microsoft.Extensions.DependencyInjection` 11.0.1 (MIT, already in the repository) as its container.
- The translations are written by the developer agent; the owner checks the Russian ones in the PR.

## Architecture

- `Brushka.Windows.Contracts`: message records as `closed` hierarchies (`AgentMessage`, `ServiceMessage`), a source-generated JSON context, the line reader and writer over a `Stream`, the protocol version, the agent exit codes, and the argument name `--pipe`. It references nothing.
- `Brushka.Windows.Application/Agents`: ports `IAgentPipes` and `IAgentPipe` (create, wait for a client with its process ID and stream, disconnect), and the channel of one agent run (handshake, heartbeat watch). `SessionAgent` opens the channel, starts the process, and waits for the exit or for silence. `IAgentProcesses.Start` takes the executable, the session, and the finished command line with the pipe name, `IAgentProcess` gives its ID, and `WaitForExit` returns the exit code.
- `Brushka.Windows.Infrastructure/Agents`: the pipe adapter (`NamedPipeServerStreamAcl`, `GetNamedPipeClientProcessId`); `WindowsAgentProcesses` passes the command line on.
- `Brushka.Windows.Service/Hosting`: the hosted service of the development pipe, console mode only.
- `Brushka.Windows.Agent`: plain MVVM (ADR-0014).

Rules inside the agent, which the later stories reuse:

- The connection runs on the thread pool. It reaches the UI only through `IUiDispatcher`, which posts to the Avalonia UI thread. View models are read and changed only there.
- Each connection has a cancellation source linked to the one of the application. A disconnect or shutdown cancels everything started on that connection; nothing is sent again on the next one.
- One shared state object (connected or not, time left) lives as long as the agent. The view model of a window is created when it opens, subscribes to that state, and is disposed when the window closes. The tray view model lives as long as the agent.

Verified with a throwaway program on Windows 11: the narrow rights are enough for `NamedPipeClientStream` when it is created with these `PipeAccessRights`; with `PipeDirection.InOut` the connection is refused. A second client times out. The process ID matches. With buffer size 0 the first write did not return while nobody read.

## Documentation to change

- ADR-0005: update section "agent channel" with behavior, approaches, exit code 3, limits, and the closed gap of the hanging agent. Approved by the owner with this spec.
- ADR-0014: `Contracts` also holds the message reader and writer; the agent, which has no `Infrastructure` layer, keeps its ports and adapters next to the code that uses them. Approved with this spec.
- Overview 6.5: launch and IPC paragraphs. Overview 12: the agent has all supported languages.
- `security-and-privacy.md`, section 3, IPC row: what exists now and what E08-F01 adds.
- `.agents/rules/windows-client.md`: pipe rule and the rules inside the agent. `.agents/rules/tests.md`: new helpers.
- `docs/operations/windows-service.md`: console mode with the agent.
- Backlog: E07-F01-S01 (changed criteria, notes, status). E06-F06-S02: criterion that the service sends the time left to the agent of a mapped account. E06-F04-S01: note on the missing agent. E07-F04-S01 and E07-F08: languages. E08-F01: ACL exists; a limit for the message rate is open.

No new kind of child data: the pipe carries no name or SID, and nothing is stored. No hosting cost.

## Left to the builder

Names and private structure of the classes, log wording within the table, and layout of the About window within the theme tokens.
