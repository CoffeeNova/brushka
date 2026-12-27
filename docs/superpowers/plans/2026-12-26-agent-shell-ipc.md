# Agent Shell and IPC Implementation Plan

Story: E07-F01-S01
Communication: branch `comm/e07-f01-s01`, file `communication.md`, script `.agents/scripts/story-comm.sh`

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The agent has a tray icon and an "About" window and talks to the service over a private pipe; the service replaces a silent agent and does not restart one that ended with its session.

**Architecture:** `Brushka.Windows.Contracts` holds the messages and their line format. In `Application`, `AgentChannel` serves the pipe of one agent run and watches the heartbeat; `SessionAgent` combines it with the process. `Infrastructure` has the pipe adapter. The agent runs `ServiceLink` on the thread pool and shows a shared state through plain MVVM.

**Tech Stack:** .NET 11, C# 15, `System.IO.Pipes`, `System.Text.Json` source generation, Avalonia 12.2.0, NUnit, Shouldly, NSubstitute, `FakeTimeProvider`.

**Spec:** `docs/superpowers/specs/2026-12-26-agent-shell-ipc-design.md`

## Global Constraints

- Branch `feat/e07-f01-s01-agent-shell-and-ipc`. Run `dotnet` from `src/`.
- Read `.agents/rules/csharp.md`, `csharp-style.md`, `windows-client.md`, and `tests.md` first.
- Pipe name `Brushka.Agent.<32 random hex digits>`, in console mode `brushka-dev`. Argument `--pipe <name>`.
- Protocol version 1. One JSON object per line, UTF-8, at most 16 KB (16384 bytes without the line end).
- Heartbeat every 5 s. Silence limit 30 s; first `hello` within 60 s of the process start. Measured with `IUnbiasedClock`, checked every 5 s.
- The agent reconnects after 1 s and gives up when it had no `welcome` within 10 s of its start. The service waits 1 s after a refused process.
- Agent exit codes: 2 without a channel, 3 when the session ends. After code 3 the service waits 30 s and leaves the backoff series as it is.
- Logs carry the session number, error codes, and the kind of a problem only. Never a SID, name, pipe name, path, or message content.
- New packages, approved by the owner: `Avalonia.Themes.Simple` 12.2.0 in the group "Windows client" of `Directory.Packages.props`; the agent references the existing `Microsoft.Extensions.DependencyInjection`. No others.
- UI uses theme tokens only. All seven languages: default English, `ru`, `es`, `fr`, `it`, `pt`, `zh-Hans`.
- Commit after every task, in the format of `.agents/workflow.md`.

## Review Focus

- Windows signs the user out while the agent is reconnecting: the agent still exits at once with code 3 (Task 6).
- The agent process connects but never says `hello`: it is replaced after 60 s, not kept forever (Task 2).
- An agent that loses and restores its connection again and again while its UI hangs: a repeated `hello` does not count as a heartbeat (Task 2).
- The pipe breaks in the middle of a line: the half line is dropped, and the next connection starts clean (Task 1, Task 2).
- An unexpected exception in the agent's background connection: the process ends and is restarted, instead of a dead icon that stays (Task 6).

---

### Task 1: Messages and line format

**Files:**
- Create in `src/windows/Brushka.Windows.Contracts/Channel/`: `AgentMessage.cs`, `ServiceMessage.cs`, `ChannelProtocol.cs`, `AgentExitCodes.cs`, `ChannelJsonContext.cs`, `MessageReader.cs`, `MessageWriter.cs`, `ReadMessageResult.cs`
- Test: `src/tests/unit/Brushka.Windows.UnitTests/Channel/MessageFormatTests.cs`, `MessageReaderTests.cs`

**Interfaces (produced), namespace `Brushka.Windows.Contracts.Channel`, all public:**

```csharp
public closed record AgentMessage;
public sealed record AgentHello(int ProtocolVersion) : AgentMessage;
public sealed record AgentHeartbeat : AgentMessage;

public closed record ServiceMessage;
public sealed record ServiceWelcome(int ProtocolVersion) : ServiceMessage;
public sealed record ServiceTimeLeft(int? Minutes) : ServiceMessage;   // null: unknown

public static class ChannelProtocol { Version = 1; MaxLineBytes = 16384; PipeArgument = "--pipe"; DevelopmentPipeName = "brushka-dev"; }
public static class AgentExitCodes { NoChannel = 2; SessionEnding = 3; }

public sealed record MessageReceived<T>(T Message);
public enum MessageProblem { TooLong, Malformed }
public sealed record InvalidMessageError(MessageProblem Problem);
public union ReadMessageResult<T>(MessageReceived<T>, InvalidMessageError);

// Ends at the end of the stream, on IOException, and after the first InvalidMessageError.
public static class MessageReader { static IAsyncEnumerable<ReadMessageResult<T>> ReadAll<T>(Stream stream, JsonTypeInfo<T> type, CancellationToken cancellationToken); }
public static class MessageWriter { static Task Write<T>(Stream stream, T message, JsonTypeInfo<T> type, CancellationToken cancellationToken); }
```

- [ ] **Step 1: Failing tests.** `MessageFormatTests`: a test case per message, written and read back, against these exact lines, each followed by `\n`:

```
{"type":"hello","protocolVersion":1}
{"type":"heartbeat"}
{"type":"welcome","protocolVersion":1}
{"type":"timeLeft","minutes":80}
{"type":"timeLeft","minutes":null}
```

  `MessageReaderTests` over a stream that returns chosen chunks:
  - `ReadAll_ReturnsMessage_WhenLineArrivesInPieces`, `ReadAll_ReturnsBothMessages_WhenTheyArriveTogether`
  - `ReadAll_ReturnsMalformed_When...` for `{`, an empty line, `null`, `{"type":"grantTime"}`, `{"protocolVersion":1}`, `{"type":"hello"}`, and bytes that are not UTF-8
  - `ReadAll_ReturnsMessage_WhenLineHasMaximumLength` (16384 bytes, padded with spaces) and `ReadAll_ReturnsTooLong_WhenLineIsOneByteLonger`, also when no line end ever comes: the reader never buffers more than one line plus one chunk
  - `ReadAll_Ends_WhenStreamEndsInsideLine`, `ReadAll_Ends_WhenStreamThrowsIoException`, `ReadAll_Ends_WhenMessageIsInvalid` (a valid line after it is not returned), `ReadAll_Throws_WhenCancelled`

- [ ] **Step 2:** Run `dotnet test --project tests/unit/Brushka.Windows.UnitTests/Brushka.Windows.UnitTests.csproj`. Expected: does not compile, the types are missing.
- [ ] **Step 3: Implement.** Explicit `[JsonPolymorphic(TypeDiscriminatorPropertyName = "type")]` and `[JsonDerivedType]`; context options camel case and `RespectRequiredConstructorParameters = true`. The missing discriminator raises `NotSupportedException`, not `JsonException`: map both to `Malformed`. The writer sends line and line end in one write and flushes.
- [ ] **Step 4:** Same command. Expected: PASS. Commit.

### Task 2: Channel of one agent run

**Files:**
- Create in `src/windows/Brushka.Windows.Application/Agents/`: `IAgentPipes.cs`, `IAgentPipe.cs`, `IAgentChannel.cs`, `IAgentChannelFactory.cs`, `AgentChannel.cs`, `AgentChannelFactory.cs`; modify `AgentLimits.cs`, `Bootstrap/WindowsApplicationBootstrap.cs`
- Test: `src/tests/unit/Brushka.Windows.UnitTests/Agents/AgentChannelTests.cs`, `AgentChannelLogTests.cs`, `AgentChannelFactoryTests.cs`, `FakeAgentPipe.cs`

**Interfaces:**
- Consumes: Task 1, `IUnbiasedClock.Elapsed`, `TimeProvider`.
- Produces:

```csharp
public sealed record AgentConnection(Stream Stream, int ProcessId);
public interface IAgentPipe : IDisposable
{
    Task<AgentConnection> Accept(CancellationToken cancellationToken);
    void Disconnect();
}
public sealed record AgentPipeCreated(IAgentPipe Pipe);
public sealed record PipeCreationFailedError(int Win32Error);
public union CreatePipeResult(AgentPipeCreated, PipeCreationFailedError);
public interface IAgentPipes
{
    CreatePipeResult Create(string name, string userSid);
    CreatePipeResult CreateForCurrentUser(string name);
}

public interface IAgentChannel : IDisposable
{
    string PipeName { get; }
    bool HasHeartbeat { get; }                                              // since the channel was opened
    Task Serve(int? processId, CancellationToken cancellationToken);        // null accepts every process; ends only by cancellation
    Task WaitForSilence(CancellationToken cancellationToken);               // the 60 s start with this call
}
public sealed record AgentChannelOpened(IAgentChannel Channel);
public union OpenChannelResult(AgentChannelOpened, PipeCreationFailedError);
public interface IAgentChannelFactory
{
    OpenChannelResult Open(int sessionId, string userSid);
    OpenChannelResult OpenForDevelopment();
}
```

  `AgentLimits` gets `HeartbeatCheckInterval` 5 s, `MaximumSilence` 30 s, `MaximumStartTime` 60 s, `RefusalPause` 1 s, `SessionEndPause` 30 s.

- [ ] **Step 1: Failing tests.** `FakeAgentPipe` gives connections over in-memory duplex streams with a chosen process ID, so the test plays the agent.
  - Serve: `Serve_SendsWelcome_WhenHelloIsValid`; `Serve_Disconnects_When...` for version 2, heartbeat first, second `hello` on one connection, malformed line; `Serve_AcceptsAgain_WhenConnectionIsLost`; `Serve_AcceptsAgain_WhenConnectionEndsInsideLine`
  - `Serve_RefusesProcessAndAcceptsAgentAfterOneSecond_WhenProcessIdDiffers`; `Serve_AcceptsEveryProcess_WhenProcessIdIsNull`
  - Silence, clock advanced in 5 s steps: ends at 60 s and not at 55 s without `hello`, also when a connected process says nothing; after `hello` ends at 30 s and not at 25 s; a heartbeat starts the 30 s again; a `hello` on a second connection does not; `WaitForSilence_KeepsWaiting_WhenPcSleeps` (the time provider jumps 8 hours, the unbiased clock 5 s)
  - Factory: two names from `Open` differ and match `^Brushka\.Agent\.[0-9a-f]{32}$`; `OpenForDevelopment` uses `brushka-dev`; a pipe error is returned
  - Logs: `Serve_LogsConnectAndDisconnect_WhenAgentComesAndGoes` (Information, after a valid `hello` and at the end of that connection); levels and "once per agent run" from the spec table for a refused process and an invalid message; no text contains `S-1-`, the pipe name, or the content of the invalid line
- [ ] **Step 2:** Run the unit tests. Expected: does not compile.
- [ ] **Step 3: Implement** `internal sealed AgentChannel` and `AgentChannelFactory`; register the factory as singleton. The random part comes from `RandomNumberGenerator.GetHexString(32, lowercase: true)`. The last heartbeat is written by `Serve` and read by `WaitForSilence` on different threads: guard it. The first valid `hello` starts the 30 s; later ones do not touch the time.
- [ ] **Step 4:** Run the unit tests. Expected: PASS. Commit.

### Task 3: Windows pipe

**Files:**
- Create in `src/windows/Brushka.Windows.Infrastructure/Agents/`: `WindowsAgentPipes.cs`, `WindowsAgentPipe.cs`; modify `Bootstrap/WindowsInfrastructureBootstrap.cs`
- Test: `src/tests/integration/Brushka.Windows.IntegrationTests/Agents/WindowsAgentPipesTests.cs`

**Interfaces:** Consumes `IAgentPipes`, `IAgentPipe`, `AgentConnection`, `CreatePipeResult` from Task 2.

Client rights, needed again in Task 5: `ReadData | WriteData | ReadAttributes | WriteAttributes | ReadPermissions | Synchronize` of `PipeAccessRights`. A client created with `PipeDirection.InOut` is refused with these rights.

- [ ] **Step 1: Failing tests**, with real pipes of random names:
  - `Create_SetsThreeRules_WhenUserIsGiven`: read the security of the server stream; protected; exactly deny network full control, allow SYSTEM full control, allow the SID the rights above
  - `Accept_ReturnsConnectionOfThisProcess_WhenClientConnects` (process ID, one byte in each direction), also when the client connects before `Accept`
  - `Accept_WorksAgain_AfterDisconnect`; `Accept_Throws_WhenCancelled`
  - `Create_RefusesCurrentUser_WhenPipeIsForAnotherUser` (`TestSids`): the client gets `UnauthorizedAccessException`. Skip with `Assume` when the test runs as SYSTEM
  - `Create_RefusesSecondClient_WhenOneIsConnected` (times out); `Create_ReturnsError_WhenNameIsTaken`
- [ ] **Step 2:** Run `dotnet test --project tests/integration/Brushka.Windows.IntegrationTests/Brushka.Windows.IntegrationTests.csproj`. Expected: does not compile.
- [ ] **Step 3: Implement** with `NamedPipeServerStreamAcl.Create`: one instance, byte mode, `Asynchronous | FirstPipeInstance`, buffers 4096. `GetNamedPipeClientProcessId` is a private `LibraryImport`; when it fails, disconnect and accept again. A client that is gone before `Accept` (`IOException`) also means disconnect and accept again. `Create` turns `IOException` and `UnauthorizedAccessException` into `PipeCreationFailedError` with the Win32 code from the `HResult`. Register as singleton.
- [ ] **Step 4:** Same command. Expected: PASS. Commit.

### Task 4: Supervision with channel, silence, and session end

**Files:**
- Modify in `Brushka.Windows.Application/Agents/`: `IAgentProcess.cs`, `IAgentProcesses.cs`, `ISessionAgentFactory.cs`, `SessionAgentFactory.cs`, `SessionAgent.cs`, `AgentSupervisor.cs`; create `AgentLaunch.cs`
- Modify in `Brushka.Windows.Infrastructure/Agents/`: `WindowsAgentProcess.cs`, `WindowsAgentProcesses.cs`
- Create `src/windows/Brushka.Windows.Service/Hosting/DevelopmentAgentChannel.cs`; modify `Bootstrap/WindowsServiceBootstrap.cs`
- Test: `AgentSupervisorTests.cs`, `AgentSupervisorLogTests.cs`, `SupervisorFixture.cs`, `FakeAgentProcess(es).cs`, new `FakeAgentChannels.cs` and `AgentLaunchTests.cs` (unit); `WindowsAgentProcess(es)Tests.cs`, `ServiceHostFactoryTests.cs`, new `DevelopmentAgentChannelTests.cs` (integration)

**Interfaces:**

```csharp
public sealed record AgentLaunch(string Executable, string CommandLine, int SessionId)
{
    public static AgentLaunch Create(string executable, string pipeName, int sessionId);  // command line: "<executable>" --pipe <name>
}
public interface IAgentProcesses { StartAgentResult Start(AgentLaunch launch); }
public interface IAgentProcess : IDisposable { int Id { get; } Task<int> WaitForExit(CancellationToken cancellationToken); void Terminate(); }
internal interface ISessionAgentFactory { ISessionAgent Create(SignIn signIn); }
```

- [ ] **Step 1: Failing tests.** `FakeAgentChannels` is an `IAgentChannelFactory` for the fixture; per session it can be made silent, fail to open, or have a heartbeat, and records opened and disposed channels. It uses no timers, so the existing delay tests stay as they are.
  - `Create_QuotesExecutable_WhenPathHasSpaces`: `"C:\Program Files\Brushka\agent\Brushka.Windows.Agent.exe" --pipe Brushka.Agent.0123456789abcdef0123456789abcdef`
  - `Run_OpensNewChannelForEachStart_WhenAgentRestarts`: opened before the start, the process ID given to `Serve`, disposed after the exit
  - `Run_EndsAndRestartsAgent_WhenAgentIsSilent`: terminated, next start after 1 s; `Run_KeepsOtherAgent_WhenOneIsSilent`
  - `Run_DoesNotStartAgent_WhenSessionEndsAfterExitCode3`: exit 3, the tracker removes the session, 60 s pass, no start
  - `Run_StartsAgentAfterThirtySeconds_WhenSessionStaysAfterExitCode3`: delay is 30 s; an exit with code 0 before and after it still gives 1 s and then 2 s
  - `Run_KeepsOtherAgent_WhenOneUserSignsOut`
  - `Run_RetriesWithDelays_WhenPipeCannotBeCreated`: no process is started
  - `Run_Fails_WhenChannelThrows` (the exception leaves `Run`)
  - Logs: the last three rows of the spec table; a second silent run without a heartbeat gives no second warning, one after a heartbeat does; no `S-1-`
  - Integration: `WaitForExit_ReturnsExitCode_WhenProcessExits` (`cmd.exe /c exit 3` or the existing `TestAgent`); `CreateBuilder_HasDevelopmentAgentChannel_WhenRunModeIsConsole` and the opposite for the service; `DevelopmentAgentChannel` ends on stop and only logs a warning when the pipe cannot be created
- [ ] **Step 2:** Run both test projects. Expected: does not compile.
- [ ] **Step 3: Implement.** `SessionAgent`: open channel, start, then wait for the first of exit, silence, and `Serve`; cancel and await the others before the channel is disposed; on silence use the existing `End`. `CreateProcessAsUserW` can write into the command line: pass a mutable, null-terminated buffer, and keep the executable as application name. `Id` comes from the process information of the start. The exit code is `ProcessExitStatus.ExitCode`.
- [ ] **Step 4:** Run both test projects. Expected: PASS. Commit.

### Task 5: Connection in the agent

**Files:**
- Create in `src/windows/Brushka.Windows.Agent/Connection/`: `AgentArguments.cs`, `IPipeConnector.cs`, `PipeConnector.cs`, `IServiceLink.cs`, `ServiceLink.cs`; in `State/`: `AgentStatus.cs`, `IAgentState.cs`, `AgentState.cs`; in `Threading/`: `IUiDispatcher.cs`, `AvaloniaUiDispatcher.cs`
- Modify `Brushka.Windows.Agent.csproj` (`InternalsVisibleTo` for the unit tests, dependency injection package); add `Microsoft.Extensions.TimeProvider.Testing` to the test project
- Test in `src/tests/unit/Brushka.Windows.Agent.UnitTests/`: `Connection/AgentArgumentsTests.cs`, `Connection/ServiceLinkTests.cs`, `Connection/FakePipeConnector.cs`, `State/AgentStateTests.cs`, `Threading/ManualDispatcher.cs`

**Interfaces (produced), all internal:**

```csharp
// Valid: exactly --pipe and a non-empty name.
sealed record AgentArguments(string PipeName) { static ParseArgumentsResult Parse(string[] args); }
sealed record InvalidArgumentsError;
union ParseArgumentsResult(AgentArguments, InvalidArgumentsError);

sealed record ServiceConnected(Stream Stream); sealed record ServiceUnavailable;
union ConnectResult(ServiceConnected, ServiceUnavailable);
interface IPipeConnector { Task<ConnectResult> Connect(string pipeName, CancellationToken cancellationToken); }

enum LinkEnd { Stopped, NeverWelcomed }
interface IServiceLink { Task<LinkEnd> Run(string pipeName, CancellationToken cancellationToken); }

sealed record AgentStatus(bool IsConnected, int? MinutesLeft);
interface IAgentState { AgentStatus Current { get; } event EventHandler? Changed; void Update(AgentStatus status); }   // UI thread only

interface IUiDispatcher { void Post(Action action); Task Run(Action action, CancellationToken cancellationToken); }
```

- [ ] **Step 1: Failing tests** with a fake connector (in-memory streams, the test plays the service), a fake clock, and `ManualDispatcher`, which runs actions only when the test says so or at once:
  - `Run_SendsHelloThenHeartbeats_WhenServiceAnswers`: the first heartbeat right after `welcome`, then every 5 s
  - `Run_SendsNoHeartbeat_WhenUiThreadIsBlocked`, and continues when it is free
  - `Run_UpdatesState_WhenTimeLeftArrives`; `Run_ClearsTimeLeft_WhenConnectionIsLost`; every update goes through the dispatcher
  - `Run_ConnectsAgainAfterOneSecond_WhenConnectionIsLost`, also after more than 10 s without the service; no old message is sent again
  - `Run_ReturnsNeverWelcomed_WhenNoWelcomeInTenSeconds`: no pipe, a pipe that closes at once, a pipe that stays silent; `Run_DoesNotAcceptWelcome_WhenVersionDiffers`
  - `Run_ReturnsStopped_WhenCancelled` while connecting, connected, and in the pause
  - `Parse` for no arguments, `--pipe` alone, an empty name, an extra argument, a valid one
- [ ] **Step 2:** Run `dotnet test --project tests/unit/Brushka.Windows.Agent.UnitTests/Brushka.Windows.Agent.UnitTests.csproj`. Expected: does not compile.
- [ ] **Step 3: Implement.** Each connection has a cancellation source linked to the application's. The agent has no `Infrastructure` layer, so the port and its adapter stay next to the code that uses them (ADR-0014, Infrastructure calls); it calls only the pipe client this way. `PipeConnector` uses the client rights of Task 3 and `TokenImpersonationLevel.Anonymous`, and turns `IOException`, `TimeoutException`, and `UnauthorizedAccessException` into `ServiceUnavailable`.
- [ ] **Step 4:** Same command. Expected: PASS. Commit.

### Task 6: Tray, About window, languages, start and exit

**Files:**
- Modify `Program.cs`, `App.axaml`, `App.axaml.cs`, `Brushka.Windows.Agent.csproj`, `src/Directory.Packages.props`
- Create in `src/windows/Brushka.Windows.Agent/`: `Bootstrap/AgentBootstrap.cs` (`services.AddAgent()`), `Assets/brushka.ico`, `Resources/AgentText.resx` and six translations, `Tray/TimeLeftText.cs`, `Tray/TrayViewModel.cs`, `Tray/TrayPresenter.cs` with interface, `About/BuildInfo.cs`, `About/AboutViewModel.cs`, `About/AboutWindow.axaml(.cs)`, `About/AboutWindowFactory.cs`, `About/AboutPresenter.cs`, `About/IBrowser.cs`, `About/AvaloniaBrowser.cs` (every class with behavior has its interface next to it, view models included), `Hosting/AgentLifetime.cs` with interface, `Properties/launchSettings.json`
- Test: `Tray/TimeLeftTextTests.cs`, `Tray/TrayViewModelTests.cs`, `About/BuildInfoTests.cs`, `About/AboutViewModelTests.cs`, `About/AboutPresenterTests.cs`, `Resources/AgentTextTests.cs`, `Hosting/AgentLifetimeTests.cs`

**Interfaces (internal):**

```csharp
static class TimeLeftText { static string Tooltip(int? minutes, CultureInfo culture); }
sealed record BuildInfo(string Version, string? Commit, Uri SourceUrl) { static BuildInfo Parse(string informationalVersion, string repositoryUrl); }
interface IBrowser { Task Open(Uri address); }
interface IAboutWindow { event EventHandler? Closed; void Show(); void Activate(); }
interface IAboutWindowFactory { IAboutWindow Create(); }     // a new window with a new view model, disposed when it closes
interface IAgentLifetime { int ExitCode { get; } void SessionEnding(); Task Run(string pipeName); }   // ends the application through a callback given at creation
```

- [ ] **Step 1: Failing tests.**
  - Tooltip: null gives `Brushka`; English 80, 60, 20, 0 give `Brushka: 1 h 20 min left`, `Brushka: 1 h left`, `Brushka: 20 min left`, `Brushka: 0 min left`; Russian `Brushka: осталось 1 ч 20 мин`, `Brushka: осталось 1 ч`, `Brushka: осталось 20 мин`, `Brushka: осталось 0 мин`
  - `TrayViewModel`: raises the change of the tooltip, falls back to `Brushka` on disconnect
  - `BuildInfo.Parse`: `1.0.0+<40 hex>` gives version `1.0.0` and `https://github.com/CoffeeNova/brushka/tree/<40 hex>`; `1.0.0` and `1.0.0+local` give the repository root and no commit
  - About: the link calls `IBrowser` with that address; opening twice creates one window and activates it; after closing, a new one with a new view model is created and the old view model is disposed (fake `IAboutWindowFactory`). The view model shows the version and `AGPL-3.0-or-later`
  - `AgentText`: every translation has the same keys and the same placeholders as the default and no empty value; cultures `ru-KZ`, `pt-PT`, `zh-CN` find `ru`, `pt`, `zh-Hans`; `zh-TW` and `de-DE` find English
  - `AgentLifetime`: `SessionEnding` during a reconnect cancels the connection and gives exit code 3; `NeverWelcomed` gives 2; an exception of the connection is thrown on the UI thread and is not swallowed
- [ ] **Step 2:** Run the agent unit tests. Expected: does not compile.
- [ ] **Step 3: Implement.**
  - `Program`: without valid arguments return 2 before Avalonia starts. `App.axaml`: `SimpleTheme`, then the generated light dictionary (`avares://Brushka.Windows.Agent/Themes/light.axaml`), `RequestedThemeVariant="Light"`.
  - `ShutdownRequested` of the desktop lifetime comes only from Windows here, because own exits call `Shutdown(code)`, which does not raise it. Set exit code 3 there and hand it over in `Exit` (`ApplicationExitCode`).
  - Create the tray icon at the first connected state and keep it. Menu: one item "About" (localized).
  - About window: fixed size, not resizable, no minimize or maximize; lines for name, version, "License: AGPL-3.0-or-later", and the source link. `AvaloniaBrowser` uses `ILauncher.LaunchUriAsync` of the open window: `Process.Start` outside `Infrastructure` fails the architecture tests.
  - Repository URL: `AssemblyMetadata` item `RepositoryUrl` in the project file, so a fork changes one line. Version from `AssemblyInformationalVersionAttribute`. Check on a build that it contains `+<commit>`.
  - Icon: circle `#3B5BDB`, lowercase "b" from a stem and a ring in white; sizes 16, 20, 24, 32, 48, 256; also `ApplicationIcon`. Make it with a throwaway script in `.scratch/` and check it at 16 pixels.
  - `launchSettings.json`: `--pipe brushka-dev`.
- [ ] **Step 4:** Run the agent unit tests. Expected: PASS. Then start the service with `--console` and the agent from the launch profile: the icon appears, "About" works, and the agent reconnects after a restart of the service. If no elevated terminal is available, do this check on the VM in Task 7 and say so. Commit.

### Task 7: Documentation, full verification, VM

- [ ] **Step 1:** Change the documents as listed in the spec, section "Documentation to change". Texts must not mention the spec or plan. Backlog changes:
  - E07-F01-S01: reconnect criterion "reconnects after a lost connection; a restarted service starts new agents"; tooltip criterion "shows the time left when the service sends it, otherwise only the product name"; status and notes. Fix the note that puts the pipe ACL into M2.
  - E06-F06-S02, new criterion: "The service sends the time left today to the agent of a mapped account, and null when it is unknown."
  - E06-F04-S01, note: a missing agent counts from its first absence; exit code 3 delays the next start by 30 seconds.
  - E07-F04-S01 and E07-F08: all supported languages, following Windows. E08-F01: pipe ACL and process ID exist; path, signature, and a limit for the message rate are open.
- [ ] **Step 2:** From `src/`: `dotnet build Brushka.slnx`, `dotnet test --solution windows.slnf`, the architecture tests, `dotnet csharpier check .`, and the inspection gate. Expected: all pass, no warnings.
- [ ] **Step 3:** Run the new manual cases, case 16, and last case 11 on the test VM (`docs/operations/windows-test-vm.md`) and record them in `windows-sessions.md`. When an agent start is logged after a sign-out began, record the exit code of the ended agent and ask the designer over the channel (blocking). Without access to the VM, report these cases as not run; do not mark the story done.
- [ ] **Step 4:** Commit.
