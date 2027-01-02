# ADR-0005: Windows client as service plus per-session agent

Status: Proposed

## Context

Several children may share one PC with separate Windows accounts, possibly logged in at the same time (fast user switching). The child must not be able to stop enforcement. Idle detection (`GetLastInputInfo`) works only inside the user's own session. A Windows service runs in session 0 and cannot show UI.

## Decision

- A .NET Windows service running as LocalSystem is the single authority: session tracking via `SERVICE_CONTROL_SESSIONCHANGE` and WTS APIs, accounting per Windows SID, policy evaluation, enforcement (logoff via `WTSLogoffSession`), local state, sync, tamper detection.
- An agent process runs in every interactive session, launched by the service with the session user's token. It renders UI and reports idle time. It has no authority.
- They talk over a named pipe with an ACL; the service validates the client binary.

## Alternatives

- Agent only (per-user startup app): trivially killed by the child.
- Kernel driver: needs Microsoft-signed driver ([policy](https://learn.microsoft.com/en-us/windows-hardware/drivers/install/kernel-mode-code-signing-policy--windows-vista-and-later-)), high stability risk. Not for MVP.
- C++ or Rust: harder to reverse engineer, much slower to build with one developer.

## Consequences

- Enforcement survives agent termination.
- Requires careful testing of session edge cases: fast user switching, lock and unlock, sleep and hibernate, remote desktop, updates and reboots.
- Children must be standard users for the protection to hold.

## Update 2026-12-22: session tracking

- A session change notification is only a signal. Each one, and a periodic timer, makes the service read the full state from WTS. .NET queues notifications to the thread pool, so their order is not guaranteed ([source](https://github.com/dotnet/runtime/blob/main/src/libraries/System.ServiceProcess.ServiceController/src/System/ServiceProcess/ServiceBase.cs)), and a lost one is repaired by the timer.
- Rejected: building the state from the events (a reordered or lost event leaves a wrong state, and `--console` gets no events), and a timer alone (late reaction).
- The SID comes from the session's user token (`WTSQueryUserToken`). Only when Windows refuses it for lack of the privilege (error 1314, `--console`), the session's account name is translated instead. `WTSUserSid` failed on the test VM with error 87 for an unknown reason.
- A remote desktop session is never the active console session, so its time is not counted. Accepted: a parent must have allowed remote sign-in, and the device the child connects from is the one to control.
- An unknown lock state counts as unlocked and logs a warning, so that failure never gives the child free time. Replaced on 2026-12-24, see below.
- A failed read keeps the last known state, logs one warning, and is tried again at the next notification or timer tick. Consumers read the age of the state from `ISessionTracker.StateAge` (added on 2026-12-24, see below).
- When only the user of one session cannot be read, the others are still followed. That session keeps its last known user, takes the console and lock state from the current read, and logs one warning. A session never read before is not tracked.
- Accepted gap: a session that is not tracked for this reason looks to consumers like no session. After a service restart, a signed-in child whose user cannot be read is missing from the state, so nothing would be counted while the error lasts. Only the warning in the log shows it.

Measured under LocalSystem on Windows 11 Enterprise 26300.9457:

| Session | `WTSQueryUserToken` | Lock flag |
|---|---|---|
| Signed in, active | succeeds | current at the sign-in, lock, unlock, and switch-back notifications |
| Signed in, disconnected (user switch, remote disconnect) | succeeds | unlocked at the disconnect notification, locked at the lock notification about 100 ms later |
| Remote desktop | succeeds; not the console session | unlocked |
| Sign-in screen, or ending after sign-out | error 1008 | not read |
| Services (session 0) | error 1008 | not read |
| Listener, or not existing | error 2 | not read |

The flag does not lag, so one read per notification is enough.

## Update 2026-12-23: agent launch

- The service starts one agent for every sign-in it tracks: child or parent, mapped or not, remote desktop, locked, and disconnected after a user switch. A sign-in is a session number plus a SID, because Windows reuses session numbers. The sign-in screen has no agent.
- The agent runs as the session user (`WTSQueryUserToken`, `CreateProcessAsUser`) on `winsta0\default`, with the user's own environment, no inherited handles, and the full path of the executable as the application name, so no command line is parsed. The path is built from `%ProgramFiles%` and is not configurable.
- After any exit, whatever the exit code, the agent is started again after 1, 2, 5, 10, and then always 10 seconds. A run of 60 seconds or longer starts the delays from 1 second again. A failed start uses the same delays and logs one warning per series of equal errors. Errors 1008, 2, and 7022 (the session has no user any more, or is gone) are not logged.
- When the sign-in ends, its agent is ended and a pending restart is cancelled. When the service stops, it ends all agents by force and waits up to 5 seconds for them, so that an installer can replace the files.
- Before the first start, the service ends every process that runs exactly the installed agent executable, in all sessions. This covers a service that crashed. A leftover that cannot be ended gives a warning and does not stop the service.
- With `--console` no agent is started or ended.
- An unexpected exception in the supervision of any session ends the host.
- A hung agent is found by its heartbeat (see the agent channel below).
- Accepted: the user's environment is passed unfiltered, so a child can influence their own agent, for example with `DOTNET_` variables. The agent has no authority, and a valid path and signature do not prove that it behaves as built (E08-F01).

| Approach | Reason | Outcome |
|---|---|---|
| End agents when the service stops, end leftovers when it starts, start new ones | The service follows only processes it started. The agent disappears for some seconds when the service restarts | Chosen |
| Adopt an agent that still runs | No gap, but the service must tell its own agent from one the child started, and installers must end agents themselves | Rejected |
| Job object that ends agents with the service | [All processes in a job must run in the session of the job](https://learn.microsoft.com/en-us/windows/win32/api/jobapi2/nf-jobapi2-assignprocesstojobobject), and the service runs in session 0. Not tried | Rejected |

## Update 2026-12-24: time accounting

Owner decisions. Principle: the child must not lose time because of a fault of Brushka, and a fault stays visible in the logs.

- Only accounts mapped to a child are counted. Their SIDs are in the local table `controlled_accounts`, which sync fills. Other accounts, adults included, are neither counted nor stored, and time before the mapping is never counted.
- One accounting step runs every 5 seconds and after every session change; steps never overlap. An account counts when its session is the active console session and not locked. The time since the previous step is added only when the same account counted at both steps and at most 30 seconds passed. Otherwise it is dropped, so a switch, lock, or unlock loses at most one step, in the child's favour.
- Time is measured only with `QueryUnbiasedInterruptTime`. The start of an interval is the UTC clock of the device minus the first gap, so a clock change can make intervals overlap or shift, but never changes a duration (the start is replaced on 2026-12-25, see below).
- One open interval per account is extended in place and saved at every step. It is closed when the account stops counting, when time is dropped, after 5 minutes, and when the service stops. An interval left open by a crash is closed at the next start with the saved duration. Sync uploads closed intervals only, so the parent sees time at most 5 minutes late.
- Stale state: while the sessions cannot be read, the last known state counts for 2 minutes, then counting stops with the status "sessions unknown" and one warning. A state that was never read has the same status, not "nobody is signed in". `Sessions:RefreshInterval` is at most 1 minute, so a healthy service is never stale.
- Unknown lock state (replaces the rule of 2026-12-22): the session keeps its last known lock state for 2 minutes. After that, or when it was never known for this sign-in, it counts as locked. The change takes effect at a read, so up to one refresh interval later. When whole reads start to fail while the lock state is already unknown, both limits add up: the last known state can count for about 4 minutes.
- The gap of 2026-12-22 stays: a session whose user cannot be read and was never read is not tracked and not counted. The warning in the log shows it.

Alternatives:

| Approach | Trade-off | Outcome |
|---|---|---|
| Timer step, woken early by session changes, one open interval closed after 5 minutes | Repairs a missed notification, one mechanism for counting and staleness, about 12 rows per hour | Chosen |
| The same step, a new closed row every 30 seconds | Rows never change, but about 120 rows per hour on the PC and the server | Rejected |
| Events only, a timer only for saving | Less idle work, but `Watch` may skip states and staleness needs its own timer anyway | Rejected |

## Update 2026-12-25: interval start and sleep

- The start of a new interval is the service's current time ([ADR-0010](0010-offline-first-sync.md)) minus the first counted gap, not the clock of the device. An interval recorded while the time is unverified carries the ID of the run and is moved once, in the save of an accounting step, when server time has arrived.
- A step is also dropped when more than 30 seconds of uptime passed, which includes sleep, even when the unbiased gap is small. The open interval is then closed, so its start plus its duration stays its real end. The cost is at most one uncounted step, in the child's favour.

## Update 2026-12-26: agent channel

Owner decisions.

- For every agent start the service creates a new named pipe `Brushka.Agent.<32 random hex digits>` before the process and passes the name as `--pipe <name>`. Its rights: SYSTEM full control, the SID of the sign-in only what reading and writing need, network sign-ins denied, one instance. Only the process the service started is accepted.
- Messages are UTF-8 JSON, one per line, at most 16 KB (`Brushka.Windows.Contracts`). Service and agent are installed together, so there is one protocol version and no compatibility between versions: anything unexpected ends the connection. No message of the agent is a command to change anything.
- The agent reconnects to the same pipe after a lost connection. A restarted service does not take over: it ends leftover agents and starts new ones.
- The agent sends a heartbeat every 5 seconds, each one only after its UI thread has run an action. After 30 seconds without one, or 60 seconds from the process start without a first contact, the service ends the agent and starts it again. The time is measured without sleep.
- A session that is ending is recognized by the exit status of the agent. The agent exits with code 3 when Windows asks it to end its session and gives it the time. On Windows 11 build 26300.9457, Windows ended the agent before that at every sign-out (Start menu, `logoff`, restart) with status `0x40010004` (DBG_TERMINATE_PROCESS), and a start in the closing session failed with `0xC000026B` (STATUS_DLL_INIT_FAILED_LOGOFF) ([status values](https://learn.microsoft.com/en-us/openspecs/windows_protocols/ms-erref/596a1078-e883-4972-9bbc-49e60bebca55)). The service treats all three the same: it waits 30 seconds. A sign-out ends the sign-in in that time, and after a cancelled sign-out the agent is started again. The restart delays stay as they are.
- One agent per sign-in: an agent without `--pipe` exits, and a copy started with the name of the real agent's pipe gets no answer and exits after 10 seconds. The tray icon appears only after the first answer, so a copy shows none.
- With `--console` the service opens one pipe with the fixed name `brushka-dev` for the current user, without the process check and without ending a silent agent.

| Approach | Trade-off | Outcome |
|---|---|---|
| A pipe with a random name for every agent start | Children cannot disturb each other's channel or take the name first, and a copy has no channel. No reconnect across a service restart | Chosen |
| One pipe with a fixed name for all agents | Simple discovery, but every user of the PC can occupy connections or create the name before the service | Rejected |
| One instance through a named mutex | A copy started by the child could take it first and block the real agent | Rejected |

Limits, accepted:

- A process of the child that knows the pipe name can take the single pipe instance before the agent, again after every refusal. The agent then gets no welcome and is started again. It has no authority.
- While another application holds the sign-out for more than 30 seconds, one start every 30 seconds is tried in the session that is closing. It fails at once and shows nothing.
- A child can end their own agent with code 3 or one of these statuses and so delay its return to 30 seconds. The agent has no authority. Enforcement counts a missing agent from its first absence.
- The agent does not check who owns the pipe. A child who writes their own pipe server can show themselves a second icon, as with any program of their own.

## Update 2027-01-01: pairing on the PC

Owner decisions.

- The service owns one pairing status (preparing, code, unavailable, stopped, connected) and sends it to every agent after the welcome and at every change. A slow agent gets the latest status, not every step. The agent only displays it.
- While the PC is not paired, every Windows account sees the code, because a parent often installs from the child's account and confirms with UAC. This replaces the earlier rule that only administrators see it.
- `startPairing` is the only message of the agent that causes an action, the single exception from "no message of the agent is a command to change anything". It is honored only when the codes have stopped after 24 hours, and ignored in every other status, so it cannot touch a paired PC.
- A paired PC is connected again through a reset. The tray starts the agent program a second time with `--reset-pairing` through UAC. This elevated process has one window, no tray icon, and no agent channel. It asks the service over a pipe of its own. The normal agent still cannot change a pairing.
- The pipe for the reset is `ProtectedPrefix\Administrators\Brushka.Pairing`. Its rights: SYSTEM full control, Administrators only what reading and writing need, network sign-ins denied. One connection at a time, one request per connection, 10 seconds for it. Without elevation, creating the name failed with "access denied" on Windows 11 build 26300, so a child cannot take it while the service is stopped. When the service cannot create the pipe, it logs one warning and runs on without the reset.
- The service does not check which program is connected to this pipe, unlike the agent channel. An administrator can stop the service or delete its data anyway, so the check would protect almost nothing.
- The reset deletes the device credential, the controlled accounts, all usage intervals, and the family time zone in one transaction. It never overlaps an accounting step, and no step writes data of the old family after it. A failure changes nothing. The server is not informed: the PC stays in the old family's list until a parent removes it there.
- Verified on 2027-01-01 on Windows build 26300.9457: with the password of another administrator account, Windows does not pass the environment of the child's account to the elevated process, neither variables of the account nor variables of the process that starts the reset. If it did, a variable such as `DOTNET_STARTUP_HOOKS` would run the child's code as administrator, and this design would have to change. Checked by hand with the [pairing checklist](../../operations/test-scenarios/windows-pairing.md), case 10.

| Approach | Reason | Outcome |
|---|---|---|
| Code in every account, reset in an elevated process over a pipe for administrators | Works from the child's account, and the normal agent gets no authority | Chosen |
| Show the code only to administrators | The service must find out who is an administrator, and a parent who installs from the child's account sees nothing | Rejected |
| Let the normal agent reset the pairing | It runs as the child, so the child could remove the PC from the family | Rejected |
| UAC for starting codes again after 24 hours | The code was visible in every account before, so UAC would protect nothing | Rejected |

## Update 2027-01-02: overlay orders

Owner decisions.

- The service keeps one overlay order per sign-in, shown or hidden, hidden at first. The agent of that sign-in gets it after the welcome and at every change; a slow agent gets the latest order, not every step. The order survives a restart of the agent and a reconnect, and is forgotten when the sign-in ends, because Windows reuses session numbers.
- The agent answers with `overlayShown` once its windows are open. The service keeps this confirmation until it hides the overlay or the connection is lost. A child can forge it, so nothing may be allowed because of it. The message causes no action, so `startPairing` stays the only exception.
- `overlayShown` while the order is "hidden" is ignored without ending the connection, because a hide can cross a confirmation on the way.
- Without a connection to the service the agent shows no overlay. A fault counts in favour of the child. After a short loss the overlay is gone for about a second.

| Approach | Reason | Outcome |
|---|---|---|
| The overlay is a window of the agent | Needs no new process or rights. A child can remove it for some seconds by ending the agent | Chosen for the first version |
| An overlay that a child cannot end | Needs a prototype and another process | A later step |
| Disconnect the session when time is up | Works without an overlay, but acts for the user | Rejected |
