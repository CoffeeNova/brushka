# Pairing UI Implementation Plan

Story: E07-F07-S01

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Communication: branch `comm/e07-f07-s01` (local channel, never pushed; found by every session in this clone or its worktrees), file `communication.md`, script `.agents/scripts/story-comm.sh`

**Goal:** A parent sees on the PC a code, a QR code, and which family the PC joined, and can connect the PC again with administrator rights.

**Architecture:** The service owns one `PairingStatus` in `IPairingState` and pushes it to every agent over the existing pipe. The agent shows it in one window and in the tray. A second, elevated process of the agent program sends the reset over a pipe for administrators only. The API gets one new field, `familyName` in `GET /devices/me`. Real pairing is not in this story; a Debug-only developer mode produces the states.

**Tech Stack:** .NET 11, C# 15, Avalonia 12.2, named pipes, SQLite with EF Core, `Net.Codecrete.QrCodeGenerator` 3.2.1, ASP.NET Core, NUnit, Shouldly, NSubstitute.

**Spec:** `docs/superpowers/specs/2027-01-01-pairing-ui-design.md`. Read it first: the tasks cite its decisions (D1 to D17), states (section 4), and criteria (A1 to A16).

## Global Constraints

- The branch `feat/e07-f07-s01-pairing-ui` is checked out in the worktree `E:\Repository\game-over-worktrees\E07-F07-S01`. Work there.
- Run every `dotnet` command from `src/`. Host integration tests need Docker.
- Read `.agents/rules/csharp.md`, `csharp-style.md`, `tests.md`, `windows-client.md`, `backend.md` (Task 1), and `web.md` (Task 2) before editing.
- Never log a user code, a link, a family name, or a SID.
- The channel protocol version stays 1. The server learns nothing about the panel.
- The normal agent may cause exactly one action: `startPairing`, honored only in the status Stopped.
- The service stays the only authority; the agent references only `.Contracts` and `Brushka.Shared.Theming`.
- Every new text key exists in all 7 languages (en, ru, es, fr, it, pt, zh-Hans). The tasks give English and Russian; translate the other five from English.
- UI uses theme tokens only.
- New package: only `Net.Codecrete.QrCodeGenerator` 3.2.1 (MIT), only in `Brushka.Windows.Agent`.
- No migration.
- No em-dashes; Markdown paragraphs are not hard-wrapped.

Test commands, `<Class>` narrows to one class:

- Service: `dotnet test --project tests/unit/Brushka.Windows.UnitTests/Brushka.Windows.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`
- Agent: `dotnet test --project tests/unit/Brushka.Windows.Agent.UnitTests/Brushka.Windows.Agent.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`
- Windows: `dotnet test --project tests/integration/Brushka.Windows.IntegrationTests/Brushka.Windows.IntegrationTests.csproj --filter "FullyQualifiedName~<Class>"`
- Devices: `dotnet test --project tests/unit/Brushka.Devices.UnitTests/Brushka.Devices.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`
- Host: `dotnet test --project tests/integration/Brushka.Host.IntegrationTests/Brushka.Host.IntegrationTests.csproj --filter "FullyQualifiedName~<Class>"`
- Panel: `dotnet test --project tests/unit/Brushka.Web.Panel.UnitTests/Brushka.Web.Panel.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`

Every task follows the same order: write the listed tests, run them and see them fail for the expected reason, implement, run them again and see them pass.

## Review Focus

- The UAC dialog stays open for longer than 30 seconds: the agent keeps its heartbeat and is not ended by the service (Task 10).
- A user presses the tray item twice while UAC is open: only one dialog (Task 10).
- The service answers the reset and disconnects before the elevated process has read the answer: the parent would see a failure after a successful reset (Task 6).
- The service takes an accounting step or stops during a reset: no data of the old family is written afterwards (Task 5).
- A late answer arrives after a reset: it does not bring back the old family (Tasks 3 and 7).
- The agent loses the pipe while the pairing window is open: the window shows "Unavailable" and comes back without a second window (Tasks 8 and 9).

---

### Task 1: Family name for the PC

**Files:**
- Create: `src/server/modules/families/Brushka.Families.Contracts/Families/IFamilyNames.cs`
- Create: `src/server/modules/families/Brushka.Families.Application/Families/FamilyNames.cs`, `NameOfFamily.cs`
- Modify: `src/server/modules/families/Brushka.Families.Application/Bootstrap/FamiliesApplicationBootstrap.cs`
- Create: `src/server/modules/devices/Brushka.Devices.Application/Devices/Models/CurrentDeviceModel.cs`
- Modify: `src/server/modules/devices/Brushka.Devices.Application/Devices/GetCurrentDevice/GetCurrentDeviceHandler.cs`, `GetCurrentDeviceQuery.cs`
- Create: `src/shared/contracts/Brushka.Shared.Contracts/Devices/CurrentDeviceResponse.cs`
- Modify: `src/server/modules/devices/Brushka.Devices.Api/Devices/DeviceEndpoints.cs`, `DeviceResponseMapper.cs`
- Modify: `src/server/host/openapi/brushka-api-v1.json` (regenerated by the host build), `bruno/Devices/get-current-device.yml`
- Modify: `docs/operations/test-scenarios/e2e/server/devices.md`, `src/tests/e2e/Brushka.Server.E2ETests/Scenarios/DeviceTests.cs` and a model in `Api/Models/`
- Test: `src/tests/unit/Brushka.Devices.UnitTests/Devices/GetCurrentDeviceHandlerTests.cs` (create), `src/tests/integration/Brushka.Host.IntegrationTests/Devices/CurrentDeviceTests.cs`, `src/tests/integration/Brushka.Host.IntegrationTests/Families/FamilyNamesTests.cs` (create)

**Interfaces:**
- Produces:

```csharp
public interface IFamilyNames
{
    /// <summary>Null also for a family outside the caller's family scope.</summary>
    Task<string?> Find(Guid familyId, CancellationToken cancellationToken);
}

public sealed record CurrentDeviceModel(DeviceModel Device, string FamilyName);
public union GetCurrentDeviceResult(CurrentDeviceModel, NotFoundError);

// The fields of DeviceResponse in the same order, then FamilyName.
public sealed record CurrentDeviceResponse(/* ... */ string FamilyName);
```

- [ ] **Step 1: Unit tests of the handler**
  - `Handle_ReturnsDeviceWithFamilyName_WhenBothExist`: `FamilyName` is `"Test family"`, asked with the `FamilyId` of the device.
  - `Handle_ReturnsNotFound_WhenDeviceIsMissing`: `NotFoundError`, and `IFamilyNames` received no call.
  - `Handle_ReturnsNotFound_WhenFamilyNameIsMissing`.
- [ ] **Step 2: Integration tests**
  - `FamilyNamesTests`, like `FamilyTimeZonesTests`: `Find_ReturnsName_WhenFamilyIsInScope`, `Find_ReturnsNull_WhenFamilyIsOutOfScope`.
  - `CurrentDeviceTests.GetDevicesMe_ReturnsOwnDevice_WhenCallerIsDevice`: also `familyName` equals the name `FamilyApi.CreateFamily` uses.
  - `CurrentDeviceTests.GetDevicesMe_ReturnsOnlyOwnFamilyName_WhenOtherFamilyHasDevice`: two families with different names, each device reads its own.
  - `CurrentDeviceTests.GetDevicesMe_LogsNoFamilyName_WhenRequestIsValid`: `_host.ShouldNotLogAny([name])` with a unique name.
  - In the existing test of `GET /families/{familyId}/devices`: the response has no `familyName`.
- [ ] **Step 3: Implement.** `FamilyNames` and `NameOfFamily` mirror `FamilyTimeZones` and `TimeZoneOfFamily`. `NameOfFamily` projects only the name.
- [ ] **Step 4:** Build the host, commit the regenerated OpenAPI document, update the Bruno request (and its example, if it has one), and add the family name to the scenario and to the e2e test that reads `/devices/me`.
- [ ] **Step 5: Run** Devices, Host (`CurrentDeviceTests`, `FamilyNamesTests`, `ListFamilyDevices`), and the architecture tests. Expected: pass.

### Task 2: Remove "Sign in as an administrator" from the panel

**Files:**
- Modify: `src/web/panel/Brushka.Web.Panel/Features/Devices/CodeStep.razor:12`, `DevicesText.resx`, `DevicesText.ru.resx`
- Test: the fixture of the code step in `src/tests/unit/Brushka.Web.Panel.UnitTests/Features/Devices/`

- [ ] **Step 1: Test** `Render_ShowsTwoInstallSteps_WhenCodeStepIsOpen`: the install list has exactly two items, "Turn on your child's Windows 11 computer." and "Download and install Brushka."
- [ ] **Step 2: Implement:** delete the `<li>` and the key `InstallSignIn` in both files.
- [ ] **Step 3: Run** Panel. Expected: pass, including `TextFileTests`.

### Task 3: Pairing status, link, and start of the service

**Files:**
- Create: `src/windows/Brushka.Windows.Contracts/Pairing/PairingStatus.cs`
- Modify: `src/windows/Brushka.Windows.Contracts/Channel/ServiceMessage.cs`, `AgentMessage.cs`
- Create in `src/windows/Brushka.Windows.Application/Pairing/`: `IPairingState.cs`, `PairingState.cs`, `PairingOptions.cs`, `PairingOptionsValidator.cs`, `IConfirmationLinks.cs`, `ConfirmationLinks.cs`
- Create: `src/windows/Brushka.Windows.Application/Server/AddressRules.cs`; modify `ServerOptionsValidator.cs`
- Create: `src/windows/Brushka.Windows.Service/Hosting/PairingStartup.cs`
- Modify: `WindowsApplicationBootstrap.cs`, `WindowsServiceBootstrap.cs`, `src/windows/Brushka.Windows.Service/appsettings.Development.json`
- Test: `src/tests/unit/Brushka.Windows.UnitTests/Pairing/PairingStateTests.cs`, `PairingOptionsValidatorTests.cs`, `ConfirmationLinksTests.cs`, `Channels/MessageFormatTests.cs`; `src/tests/integration/Brushka.Windows.IntegrationTests/Hosting/PairingStartupTests.cs`, `PairingOptionsHostTests.cs`, `ServiceHostFolders.cs`

**Interfaces:**
- Produces:

```csharp
namespace Brushka.Windows.Contracts.Pairing;

[JsonPolymorphic(TypeDiscriminatorPropertyName = "state")]
// "preparing", "code", "unavailable", "stopped", "connected"
public closed record PairingStatus;
public sealed record PairingPreparing : PairingStatus;
public sealed record PairingCode(string UserCode, string Link) : PairingStatus; // ToString returns only the type name
public sealed record PairingUnavailable : PairingStatus;
public sealed record PairingStopped : PairingStatus;
public sealed record PairingConnected(string? FamilyName) : PairingStatus;      // ToString returns only the type name

namespace Brushka.Windows.Contracts.Channel;
public sealed record ServicePairing(PairingStatus Status) : ServiceMessage;     // "pairing"
public sealed record AgentStartPairing : AgentMessage;                          // "startPairing"

namespace Brushka.Windows.Application.Pairing;
public interface IPairingState
{
    /// <summary>Null until a status was reported.</summary>
    PairingStatus? Current { get; }

    /// <summary>The current status if there is one, then later changes. Intermediate ones may be skipped.</summary>
    IAsyncEnumerable<PairingStatus> Watch(CancellationToken cancellationToken);

    void Report(PairingStatus status);

    /// <summary>
    /// Reports only while <paramref name="expected"/> is still the current instance (null: nothing was reported), and
    /// tells whether it did. An operation that waits passes the status it began with.
    /// </summary>
    bool TryReport(PairingStatus? expected, PairingStatus status);

    void RequestStart();
}

public sealed class PairingOptions { public const string SectionName = "Pairing"; public string? ConfirmationPage { get; set; } }

public interface IConfirmationLinks { string For(string userCode); }

// In Brushka.Windows.Application.Server; also used by ServerOptionsValidator.
internal static class AddressRules
{
    // Required, absolute, scheme by policy, no user information, no query or fragment. Null when valid.
    public static string? FindProblem(string key, string? value, ServerAddressPolicy policy);
}
```

`PairingState` copies the subscriber pattern of `SessionTracker` (one bounded channel of size 1 with `DropOldest` per watcher). `RequestStart` and `TryReport` check and change the status under the same lock as `Report`. `TryReport` compares by reference, not by value: after a reset and a new pairing, Connected without a name is equal to the old one but is another pairing.

- [ ] **Step 1: Unit tests**
  - `PairingStateTests`: `Current_IsNull_WhenNothingWasReported`; `Watch_StartsWithCurrent_WhenStatusExists`; `Watch_WaitsForFirstStatus_WhenNothingWasReported`; `Watch_ReturnsLatest_WhenConsumerIsSlow`; `Watch_ReturnsChangesToAll_WhenTwoConsumersWatch`; `Report_PublishesNothing_WhenStatusIsEqual`; `TryReport_Reports_WhenStatusIsUnchanged`; `TryReport_ChangesNothing_WhenPairingWasReset`; `TryReport_ChangesNothing_WhenPairedAgainWithEqualStatus`; `TryReport_Reports_WhenNothingWasReportedAndNullIsExpected`; `RequestStart_ReportsPreparing_WhenStopped`; `RequestStart_ChangesNothing_WhenNotStopped` with a case for null, Preparing, Code, Unavailable, and Connected.
  - `PairingOptionsValidatorTests`: valid `https://panel.example/devices/add`; `http://localhost:5090/devices/add` valid with `AllowHttp`, refused with `HttpsOnly`; refused: null, blank, `/devices/add`, `ftp://panel.example/x`, `https://user@panel.example/x`, `https://panel.example/x?a=1`, `https://panel.example/x#a`. Each message contains `Pairing:ConfirmationPage`.
  - `ServerOptionsValidatorTests` stay unchanged and pass.
  - `ConfirmationLinksTests`: `For_AppendsCode_WhenPageIsValid`: `https://panel.example/devices/add?code=BCDF-GHJK`.
  - `MessageFormatTests`: exact JSON of each status inside `pairing`, and of `startPairing`, for example `{"type":"pairing","status":{"state":"code","userCode":"BCDF-GHJK","link":"https://panel.example/devices/add?code=BCDF-GHJK"}}` and `{"type":"pairing","status":{"state":"connected","familyName":null}}`; each reads back to an equal record; `new PairingCode(...).ToString()` contains neither value.
- [ ] **Step 2: Integration tests**
  - `PairingStartupTests` on `LocalDatabase`: `StartAsync_ReportsConnectedWithoutName_WhenCredentialIsStored`; `StartAsync_ReportsNothing_WhenNoCredentialIsStored`; `StartAsync_ReportsNothing_WhenCredentialCannotBeDecrypted`; `StartAsync_WarnsAndReportsNothing_WhenDatabaseFails` (the warning has only the SQLite error code); `ExecuteAsync_ReportsConnected_WhenDatabaseWorksAgain`; `ExecuteAsync_WarnsOnce_WhenDatabaseKeepsFailing`; `ExecuteAsync_ChangesNothing_WhenStatusWasReportedMeanwhile`.
  - `ServiceHostFactoryTests`: `CreateBuilder_StartsPairingStartupBeforeAgentSupervision_WhenRunModeIsService`, `CreateBuilder_HasPairingStartup_WhenRunModeIsConsole`.
  - `PairingOptionsHostTests`: the host does not start without `Pairing:ConfirmationPage`, and the error names the key.
- [ ] **Step 3: Implement.** `PairingStartup` is a `BackgroundService` registered after the database migration and before `AgentSupervision`. It loads in one scope through `ILocalDatabaseGuard`, first in `StartAsync`. After a failed read it tries again every 30 seconds (`TimeProvider`) until a read succeeds, and reports with `TryReport(null, ...)`. "No credential" and "could not read" stay apart: only a successful read without a credential is the place where E04-F01-S03 will report Preparing. Add `"Pairing": { "ConfirmationPage": "http://localhost:5090/devices/add" }` to `appsettings.Development.json` and a valid page to the defaults of `ServiceHostFolders`. Tests that write their own `Server` JSON need the new key too.
- [ ] **Step 4: Run** Service and Windows. Expected: pass.

### Task 4: Send the status to agents and accept `startPairing`

**Files:**
- Modify: `src/windows/Brushka.Windows.Application/Agents/AgentChannel.cs`, `AgentChannelFactory.cs`
- Test: `src/tests/unit/Brushka.Windows.UnitTests/Agents/AgentChannelTests.cs`, `AgentChannelLogTests.cs`, `ChannelFixture.cs`, `AgentChannelFactoryTests.cs`; `src/tests/integration/Brushka.Windows.IntegrationTests/Agents/PipeConnectorTests.cs`

**Interfaces:**
- Consumes: `IPairingState`, `ServicePairing`, `AgentStartPairing` (Task 3).
- Produces: `AgentChannel` and `AgentChannelFactory` take `IPairingState pairing` after `clock`. `ChannelFixture.Pairing` is a real `PairingState`.

After the welcome, one task per connection follows `IPairingState.Watch` and is the only writer on that connection in this story, so it needs no lock. It ends with the connection, and `Talk` awaits it. An `IOException` in it means that the agent left. Any other failure ends the reading and surfaces.

- [ ] **Step 1: Tests**
  - `Serve_SendsStatusAfterWelcome_WhenStatusExists`; `Serve_SendsNothingAfterWelcome_WhenNoStatusWasReported`; `Serve_SendsEachChange_WhenStatusChanges`.
  - `Serve_SendsCurrentStatus_WhenAgentConnectsAgain`.
  - `Serve_SendsStatusToBoth_WhenTwoChannelsShareState`.
  - `Serve_SendsWholeMessages_WhenStatusChangesOften`: 50 changes while the agent connects and sends heartbeats; the welcome comes first, every line the peer reads is valid, and the last one is the last status.
  - `Serve_ReportsPreparing_WhenAgentStartsPairingWhileStopped`.
  - `Serve_KeepsConnectionAndStatus_WhenAgentStartsPairingWhileConnectedToFamily`: a later heartbeat is still accepted.
  - `Serve_EndsConnection_WhenStartPairingComesBeforeHello`: the log names the problem `StartBeforeHello`.
  - `WaitForSilence_Ends_WhenAgentSendsOnlyStartPairing`: `startPairing` is no heartbeat.
  - `Serve_LogsNoCodeOrFamily_WhenStatusIsSent`.
  - Integration in `PipeConnectorTests`: `Connect_ReceivesPairingStatus_WhenServiceReportsIt` over a real pipe, with an `AgentChannel` on the service side.
- [ ] **Step 2: Implement and run** Service and Windows (`PipeConnectorTests`, `DevelopmentAgentChannelTests`). Expected: pass.

### Task 5: Delete all family data

**Files:**
- Modify: `src/windows/Brushka.Windows.Application/Data/IRepository.cs`, `src/windows/Brushka.Windows.Infrastructure/Data/EfRepository.cs`
- Modify: `src/windows/Brushka.Windows.Domain/Time/ClockState.cs`, `src/windows/Brushka.Windows.Application/Time/IServiceClock.cs`, `ServiceClock.cs`
- Create: `src/windows/Brushka.Windows.Application/Accounting/IAccountingGate.cs`, `AccountingGate.cs`, `AllUsageIntervals.cs`
- Modify: `src/windows/Brushka.Windows.Service/Hosting/UsageMonitor.cs`
- Modify: `src/windows/Brushka.Windows.Application/Credentials/IDeviceCredentials.cs`, `DeviceCredentials.cs`
- Create in `src/windows/Brushka.Windows.Application/Pairing/`: `IFamilyDataRemoval.cs`, `FamilyDataRemoval.cs`, `IPairingReset.cs`, `PairingReset.cs`, `DeleteFamilyData/DeleteFamilyDataCommand.cs`, `DeleteFamilyData/DeleteFamilyDataHandler.cs`
- Modify: `WindowsApplicationBootstrap.cs`
- Test: `src/tests/unit/Brushka.Windows.UnitTests/Pairing/PairingResetTests.cs`, `Pairing/FamilyDataRemovalTests.cs`, `Time/ServiceClockTests.cs`; `src/tests/integration/Brushka.Windows.IntegrationTests/Pairing/FamilyDataStorageTests.cs`, `Hosting/UsageMonitorTests.cs`

**Interfaces:**
- Consumes: `IPairingState` (Task 3).
- Produces:

```csharp
// IRepository<T>
void Remove(T aggregate);

// ClockState
public void ForgetTimeZone();

// IServiceClock: the day is unknown until the next time zone arrives.
void ForgetTimeZone();

// Singleton. UsageMonitor uses it instead of its own semaphore.
public interface IAccountingGate { Task<IDisposable> Enter(CancellationToken cancellationToken); }

// Scoped. Marks all family data except the device credential for deletion and does not save. E04-F01-S03 calls it
// before IDeviceCredentials.Save in one operation: Save replaces the single row, and a row already marked as deleted
// would stay deleted.
public interface IFamilyDataRemoval { Task Remove(CancellationToken cancellationToken); }

public sealed record PairingWasReset;
public union ResetPairingResult(PairingWasReset, LocalDatabaseError);

// IDeviceCredentials: marks the stored credential for deletion without decrypting it, and does not save.
Task Delete(CancellationToken cancellationToken);

// Returns the number of rows written. The handler calls IFamilyDataRemoval.Remove and IDeviceCredentials.Delete, then
// IUnitOfWork.SaveChanges once:
// only a command handler or a hosted service may commit (windows-client.md, Data access).
public sealed record DeleteFamilyDataCommand : ICommand<int>;

// Singleton, creates a scope per call and sends DeleteFamilyDataCommand in it.
public interface IPairingReset { Task<ResetPairingResult> Reset(CancellationToken cancellationToken); }
```

Order in `PairingReset.Reset`: enter the gate; send `DeleteFamilyDataCommand` in one scope through `ILocalDatabaseGuard`; on success forget the time zone in `IServiceClock`, report `PairingPreparing`, and log "The pairing of this PC was reset."; leave the gate. On `LocalDatabaseError` change nothing and log a warning with the SQLite error code only.

`UsageMonitor` enters the gate for every save, the one in `StartAsync` and the one in `StopAsync` included.

- [ ] **Step 1: Unit tests**
  - `PairingResetTests`: `Reset_ReportsPreparing_WhenSaved`; `Reset_KeepsStatusAndTimeZone_WhenSavingFails`; `Reset_Waits_WhenAccountingStepRuns` (the test holds the gate); `Reset_ReleasesGate_WhenSavingFails`; `Reset_LogsNoPersonalData_WhenSaved`.
  - `FamilyDataRemovalTests` (unit, substituted repositories): `Remove_Succeeds_WhenNothingIsStored`.
  - `DeviceCredentialsTests`: `Delete_RemovesCredentialWithoutDecrypting_WhenOneIsStored`; `Delete_Succeeds_WhenNoneIsStored`.
  - `ServiceClockTests`: `ForgetTimeZone_MakesDayUnknown_WhenZoneWasKnown`; `ForgetTimeZone_KeepsVerifiedTime_WhenServerTimeIsKnown`.
- [ ] **Step 2: Integration tests**
  - `DeleteFamilyData_EmptiesEveryTable_WhenDatabaseHasFamilyData`: fill every table, send the command, then go through `context.Model.GetEntityTypes()`. Every table must have no rows, except the types in the list `kept`, which holds only `ClockState`. The failure message names the table and says: empty it in the reset or add it to `kept`. The test also fails when it did not fill a table.
  - `Remove_ClearsTimeZoneAndKeepsLastKnownTime_WhenClockStateExists`.
  - `Remove_KeepsNewCredential_WhenItIsSavedInSameOperation`, with an unreadable old credential: `Remove`, `IDeviceCredentials.Save`, one `SaveChanges`. Afterwards there is one credential row, it loads as the new key, and the other family tables are empty.
  - `Reset_LeavesEverything_WhenSavingFails`: a trigger refuses the delete in `usage_intervals`; credential and accounts are still there.
  - `UsageMonitorTests`: `ExecuteAsync_WritesNothing_WhenPairingWasReset`: a counted child, a reset between two steps, two more steps, no interval. `StopAsync_WaitsForReset_WhenResetRuns`.
- [ ] **Step 3: Implement and run** Service and Windows. Expected: pass.

### Task 6: Pipe for administrators

**Files:**
- Create in `src/windows/Brushka.Windows.Contracts/Pairing/`: `ResetProtocol.cs`, `ResetMessages.cs`; modify `Channel/ChannelJsonContext.cs`
- Modify: `src/windows/Brushka.Windows.Application/Agents/IAgentPipes.cs`, `src/windows/Brushka.Windows.Infrastructure/Agents/WindowsAgentPipes.cs`
- Create: `src/windows/Brushka.Windows.Application/Pairing/IResetListener.cs`, `ResetListener.cs`; `src/windows/Brushka.Windows.Service/Hosting/ResetListening.cs`
- Modify: `WindowsApplicationBootstrap.cs`, `WindowsServiceBootstrap.cs` (registered in both run modes)
- Create: `src/tests/integration/Brushka.Windows.IntegrationTests/Support/BasicUser.cs` (move the `runas /trustlevel:0x20000` start out of `Links`, which then uses it)
- Test: `src/tests/unit/Brushka.Windows.UnitTests/Pairing/ResetListenerTests.cs`; `src/tests/integration/Brushka.Windows.IntegrationTests/Agents/AdministratorPipeTests.cs`

**Interfaces:**
- Consumes: `IPairingReset` (Task 5), `MessageReader`, `MessageWriter`, `IAgentPipe`.
- Produces:

```csharp
public static class ResetProtocol
{
    public const string PipeName = @"ProtectedPrefix\Administrators\Brushka.Pairing";
    public const string ResetArgument = "--reset-pairing";
    public static readonly TimeSpan TimeLimit = TimeSpan.FromSeconds(10);
}

public closed record ResetRequest;                       // type discriminator "type", as in the agent channel
public sealed record ResetPairing : ResetRequest;        // "resetPairing"
public closed record ResetReply;
public sealed record ResetDone : ResetReply;             // "resetDone"
public sealed record ResetFailed : ResetReply;           // "resetFailed"

// IAgentPipes. Rights: NETWORK denied, SYSTEM full control, BUILTIN\Administrators ChannelProtocol.ClientRights.
CreatePipeResult CreateForAdministrators(string name);

// Ends when cancelled, or after one warning when the pipe cannot be created.
public interface IResetListener { Task Run(CancellationToken cancellationToken); }
```

- [ ] **Step 1: Prove the pipe name.** Write `AdministratorPipeTests` first, `[Category("Elevated")]` where marked:
  - `CreateForAdministrators_Succeeds_WhenProcessIsElevated` (Elevated), with `ResetProtocol.PipeName`.
  - `CreateForAdministrators_RefusesCreation_WhenUserIsBasic` (Elevated): a PowerShell process started through `BasicUser` tries to create the pipe and writes the error into a file; the file says access denied.
  - `CreateForAdministrators_RefusesConnection_WhenUserIsBasic` (Elevated): the same way, a client is refused.
  - `CreateForAdministrators_SetsThreeRules_WhenNameIsFree`: not elevated, with an ordinary random name.

  If the first or second test shows that the prefix does not protect the name, stop and ask through the channel. Do not choose another protection.
- [ ] **Step 2: Unit tests of `ResetListener`** over a substituted `IAgentPipe`, with `MessagePeer` and `RecordingTimeProvider`:
  - `Run_ResetsAndAnswersDone_WhenRequestIsValid`; `Run_AnswersFailed_WhenResetFails`.
  - `Run_ResetsNothing_WhenMessageIsInvalid` with cases: malformed JSON, a line over 16 KB, `{"type":"hello","protocolVersion":1}`.
  - `Run_EndsConnection_WhenClientIsSilentForTenSeconds`, and the next client is served.
  - `Run_ResetsOnce_WhenClientSendsTwoRequests`.
  - `Run_KeepsConnectionUntilClientLeaves_WhenAnswerWasSent`: no `Disconnect` before the client closed or the limit passed, because a disconnect discards an answer that was not read.
  - `Run_ServesNextClient_WhenClientLeavesBeforeAnswer`.
  - `Run_WarnsOnceAndEnds_WhenPipeCannotBeCreated`.
- [ ] **Step 3: Registration tests** in `ServiceHostFactoryTests`: `CreateBuilder_HasResetListening_WhenHostIsBuilt` with a case for each run mode.
- [ ] **Step 4: Implement and run** Service and Windows, the Windows tests once in an elevated terminal. Expected: pass; without elevation the Elevated tests are inconclusive.

### Task 7: Developer mode

**Files:**
- Create: `src/windows/Brushka.Windows.Service/Hosting/DevelopmentPairing.cs` (the whole file inside `#if DEBUG`)
- Modify: `WindowsServiceBootstrap.cs`
- Test: `src/tests/integration/Brushka.Windows.IntegrationTests/Hosting/DevelopmentPairingTests.cs`, `ServiceHostFactoryTests.cs`

**Interfaces:**
- Consumes: `IPairingState`, `IConfirmationLinks`, `TimeProvider`.
- Produces: `internal sealed class DevelopmentPairing : BackgroundService`, registered inside `#if DEBUG` only for `ServiceRunMode.Console` in the Development environment, after `PairingStartup`.

Sequence, 20 seconds per step: Preparing, Code `BCDF-GHJK`, Code `LMNP-QRST`, Unavailable, Code `VWXZ-BCDF`, Stopped. In Stopped it waits for Preparing. Then Code `GHJK-LMNP`, Connected without a name, and after 20 seconds Connected with "Test family". Then it waits for Preparing and starts over. After the first Preparing, every step uses `TryReport` with the status of the step before. When it returns false, the sequence starts over with the first code.

- [ ] **Step 1: Tests**
  - `ExecuteAsync_ReportsStatesInOrder_WhenTimePasses` up to Stopped.
  - `ExecuteAsync_Continues_WhenStartIsRequested` up to "Test family".
  - `ExecuteAsync_StartsOver_WhenPairingIsReset`.
  - `ExecuteAsync_DoesNotReportFamily_WhenPairingIsResetBeforeNameArrives`: a reset 10 seconds after Connected without a name; the first code follows, and "Test family" is not reported before the next pass.
  - `ServiceHostFactoryTests`: `CreateBuilder_HasDevelopmentPairing_WhenConsoleInDevelopment` inside `#if DEBUG`; `CreateBuilder_HasNoDevelopmentPairing_WhenConsoleInProduction` and `..._WhenRunModeIsService`, compared by type name so they compile in Release; inside `#if !DEBUG` `CreateBuilder_HasNoDevelopmentPairing_WhenBuiltForRelease`.
- [ ] **Step 2: Implement and run** Windows in Debug, then `ServiceHostFactoryTests` with `-c Release`. Expected: both pass.

### Task 8: Status in the agent

**Files:**
- Modify: `src/windows/Brushka.Windows.Agent/State/AgentStatus.cs`, `Connection/IServiceLink.cs`, `Connection/ServiceLink.cs`
- Test: `src/tests/unit/Brushka.Windows.Agent.UnitTests/Connection/ServiceLinkTests.cs`

**Interfaces:**
- Consumes: `ServicePairing`, `AgentStartPairing` (Task 3).
- Produces:

```csharp
internal sealed record AgentStatus(bool IsConnected, int? MinutesLeft, PairingStatus? Pairing = null);

// IServiceLink. Does nothing without a connection; nothing is kept for the next one.
void StartPairing();
```

Time left and pairing arrive in separate messages, and each one keeps the other value. A lost connection clears both. Requests and heartbeats share one write gate per connection.

- [ ] **Step 1: Tests**
  - `Run_UpdatesPairing_WhenStatusArrives`; `Run_KeepsTimeLeft_WhenPairingArrives`; `Run_KeepsPairing_WhenTimeLeftArrives`; `Run_ClearsPairing_WhenConnectionIsLost`.
  - `StartPairing_SendsRequest_WhenConnected`; `StartPairing_SendsNothing_WhenNotConnected`, also not after the next connection.
  - `StartPairing_SendsWholeMessages_WhenHeartbeatIsSentAtTheSameTime`: 50 requests mixed with heartbeats, every line the peer reads is valid.
- [ ] **Step 2: Implement and run** Agent. Expected: pass.

### Task 9: Pairing window

**Files:**
- Modify: `src/Directory.Packages.props`, `src/windows/Brushka.Windows.Agent/Brushka.Windows.Agent.csproj` (package), `Resources/AgentText*.resx`, `Bootstrap/AgentBootstrap.cs`, `App.axaml.cs`
- Create in `src/windows/Brushka.Windows.Agent/Pairing/`: `QrMatrix.cs`, `QrCodeView.cs`, `IShownCode.cs`, `ShownCode.cs`, `IPairingViewModel.cs`, `PairingViewModel.cs`, `IPairingWindow.cs`, `IPairingWindowFactory.cs`, `PairingWindowFactory.cs`, `PairingWindow.axaml`, `PairingWindow.axaml.cs`, `IPairingPresenter.cs`, `PairingPresenter.cs`
- Test: `src/tests/unit/Brushka.Windows.Agent.UnitTests/Pairing/QrMatrixTests.cs`, `PairingViewModelTests.cs`, `PairingPresenterTests.cs`

**Interfaces:**
- Consumes: `IAgentState`, `IServiceLink.StartPairing` (Task 8), `IBrowser` from `About`.
- Produces:

```csharp
internal sealed class QrMatrix
{
    public static QrMatrix Encode(string text);   // error correction level M
    public int Size { get; }
    public bool IsDark(int x, int y);
}

// Singleton: the last code this agent showed. PairingPresenter clears it when the PC is connected, because no view model
// exists while the window is closed.
internal interface IShownCode { string? Last { get; set; } }

internal interface IPairingViewModel : INotifyPropertyChanged, IDisposable
{
    string Title { get; }
    string Heading { get; }
    string Text { get; }            // instructions, or the next step when connected
    string? Code { get; }
    QrMatrix? Qr { get; }
    string QrName { get; }          // accessible name
    string? UpdatedNote { get; }
    string? FamilyText { get; }
    string? ActionText { get; }     // null hides the one button
    Task Act();                     // Code: open the link. Stopped: start pairing.
}

internal interface IPairingPresenter
{
    void Start();                   // called once at the start of the agent
    void Show();                    // from the tray
}
```

Texts (a code or a family name is never part of a translated sentence except through `{0}`):

| Key | English | Russian |
|---|---|---|
| `PairingTitle` | Connect this PC | Подключение ПК |
| `PairingPreparing` | Preparing the code | Готовим код |
| `PairingPreparingText` | This takes a few seconds. | Это займёт несколько секунд. |
| `PairingCode` | Connect this PC to your family | Подключите этот ПК к семье |
| `PairingCodeText` | Scan the QR code with your phone, or open the page on this PC. Check that the page shows the same code. | Отсканируйте QR-код телефоном или откройте страницу на этом ПК. Проверьте, что на странице тот же код. |
| `PairingUpdated` | The code was updated. | Код обновлён. |
| `PairingQrName` | QR code with the link to connect this PC | QR-код со ссылкой для подключения этого ПК |
| `PairingOpen` | Open in browser | Открыть в браузере |
| `PairingUnavailable` | No connection | Нет связи |
| `PairingUnavailableText` | Trying again. Check the internet connection of this PC. | Пробуем ещё раз. Проверьте, есть ли на этом ПК интернет. |
| `PairingStopped` | The code is no longer shown | Код больше не показывается |
| `PairingStoppedText` | This PC was not connected within 24 hours. | За 24 часа этот ПК не подключили. |
| `PairingGetCode` | Get a new code | Получить новый код |
| `PairingConnected` | This PC is connected | ПК подключён |
| `PairingFamily` | Family: {0} | Семья: {0} |
| `PairingNextStep` | Now choose in the web panel which Windows account belongs to which child. Limits work only after that. | Теперь в веб-панели выберите, какая учётная запись Windows принадлежит какому ребёнку. До этого ограничения не действуют. |

- [ ] **Step 1: Tests of `QrMatrix`:** `Encode_MatchesLibrary_WhenTextIsLink` compares size and every module with `QrCode.EncodeText` of the package for `https://panel.example/devices/add?code=BCDF-GHJK`.
- [ ] **Step 2: Tests of `PairingViewModel`** (`[SetUICulture("en-US")]`)
  - One test per status checks heading, text, code, QR code present or not, and action text. A null status shows the texts of Unavailable.
  - `Act_OpensExactLink_WhenCodeIsShown`; `Act_StartsPairing_WhenStopped`.
  - `UpdatedNote_IsNull_WhenCodeIsFirst`; `..._IsShown_WhenCodeChanges`; `..._StaysAsItWas_WhenSameCodeArrivesAgain`; `..._IsNull_WhenWindowOpensAgainWithSameCode`; `..._IsNull_WhenFirstCodeComesAfterReset`.
  - `FamilyText_IsNull_WhenNameIsUnknown`; `FamilyText_Appears_WhenNameArrivesLater`.
  - `Dispose_StopsUpdates_WhenWindowIsClosed`.
- [ ] **Step 3: Tests of `PairingPresenter`** over a substituted window factory
  - `Start_OpensWindow_WhenFirstStatusIs...` with cases Preparing, Code, Unavailable; not for Stopped and Connected.
  - `Start_OpensWindow_WhenConnectedChangesToPreparing`; `Start_DoesNotOpen_WhenStoppedChangesToPreparing`.
  - `Start_DoesNotReopen_WhenUserClosedWindow` after a renewed code, and after a lost and restored connection.
  - `Start_ClearsShownCode_WhenConnectedWhileWindowIsClosed`: a code is shown, the window is closed, then Connected, Preparing, and a new code; the new window has no note.
  - `Start_OpensOnce_WhenStatusChanges`; `Show_ActivatesWindow_WhenAlreadyOpen`; the view model is disposed when the window closes.
- [ ] **Step 4: Implement.** `QrCodeView` is a `Control` with the styled properties `Matrix`, `Dark`, and `Light`; it draws the light area with a quiet zone of 4 modules and dark squares of whole device pixels. Bind them to the tokens `color.on-surface` and `color.surface`. The code uses the `font.display` tokens. The family name wraps. `App` calls `IPairingPresenter.Start()` before the connection starts.
- [ ] **Step 5: Run** Agent, including `AgentTextTests`, and the license check from `docs/operations/local-development.md`. Expected: pass.
- [ ] **Step 6: Check by hand** with the developer mode: every state, Russian and the longest language at 100% and 200% scaling, keyboard only, and a scan of the QR code with a phone (the address is `localhost`, so only the decoded text matters).

### Task 10: Tray and start of the elevated process

**Files:**
- Modify: `src/windows/Brushka.Windows.Agent/Tray/ITrayViewModel.cs`, `TrayViewModel.cs`, `TrayPresenter.cs`, `Resources/AgentText*.resx`, `Bootstrap/AgentBootstrap.cs`
- Create: `src/windows/Brushka.Windows.Agent/Reset/IResetLauncher.cs`, `ResetLauncher.cs`, `IElevation.cs`, `WindowsElevation.cs`
- Modify: `src/tests/fitness/Brushka.ArchitectureTests/Code/CodeRules.InfrastructureCalls.cs`, `docs/architecture/decisions/0014-clean-architecture-modules.md` (Enforcement)
- Test: `src/tests/unit/Brushka.Windows.Agent.UnitTests/Tray/TrayViewModelTests.cs`, `Reset/ResetLauncherTests.cs`; `src/tests/fitness/Brushka.ArchitectureTests/Code/InfrastructureCallRulesTests.cs`

**Interfaces:**
- Consumes: `IPairingPresenter.Show` (Task 9), `IServiceLink.StartPairing` (Task 8), `ResetProtocol.ResetArgument` (Task 6).
- Produces:

```csharp
// ITrayViewModel
string? PairingText { get; }   // null hides the item
Task Pair();

internal interface IResetLauncher { Task Start(); }

// Adapter: starts this program with the verb "runas" and returns after the UAC dialog was answered.
internal sealed record ElevatedStarted;
internal sealed record ElevationDeclinedError;                 // error 1223
internal sealed record ElevationFailedError(int Win32Error);
internal union ElevateResult(ElevatedStarted, ElevationDeclinedError, ElevationFailedError);
internal interface IElevation { ElevateResult Start(string argument); }
```

`ResetLauncher` calls `IElevation` on the thread pool, because the call blocks until UAC is answered and the heartbeat needs the UI thread. A second call during an open dialog returns at once. Declined and failed show nothing (spec section 7); the agent has no log.

Texts: `TrayNotSetUp` "Brushka: this PC is not set up yet" / "Brushka: этот ПК ещё не настроен"; `TrayConnect` "Connect this PC" / "Подключить ПК"; `TrayConnectAgain` "Connect this PC again" / "Подключить этот ПК заново".

- [ ] **Step 1: Tests**
  - Tooltip and item for every row of the table in spec section 4, one case each.
  - `Pair_ShowsWindow_WhenPreparing`; `Pair_StartsPairingAndShowsWindow_WhenStopped`; `Pair_StartsReset_WhenConnected`, and no window.
  - `PairingText_RaisesPropertyChanged_WhenStatusChanges`.
  - `ResetLauncherTests`: `Start_ReturnsBeforeElevationIsAnswered_WhenCalledOnUiThread`; `Start_StartsOnce_WhenCalledTwiceWhileDialogIsOpen`; `Start_StartsAgain_WhenFirstWasDeclined`; the argument is `--reset-pairing`.
- [ ] **Step 2: Implement.** `TrayPresenter` puts the pairing item above "About" and hides or removes it when `PairingText` is null. `WindowsElevation` uses `Environment.ProcessPath` and `UseShellExecute`. It is exempt from `DirectInfrastructureCallViolations` by its exact path, `windows/Brushka.Windows.Agent/Reset/WindowsElevation.cs` (D18), like `ThemeFiles.cs`. Tests: `Process.Start` is allowed in this file and still reported in another file of the same folder. ADR-0014, Enforcement, names the second exemption and why: the agent has no `Infrastructure` layer.
- [ ] **Step 3: Run** Agent and the architecture tests. Expected: pass.

### Task 11: The elevated process

**Files:**
- Modify: `src/windows/Brushka.Windows.Agent/Connection/AgentArguments.cs`, `Program.cs`, `App.axaml.cs`, `Bootstrap/AgentBootstrap.cs`, `Resources/AgentText*.resx`
- Create in `src/windows/Brushka.Windows.Agent/Reset/`: `IResetClient.cs`, `ResetClient.cs`, `IResetViewModel.cs`, `ResetViewModel.cs`, `ResetWindow.axaml`, `ResetWindow.axaml.cs`
- Test: `src/tests/unit/Brushka.Windows.Agent.UnitTests/Connection/AgentArgumentsTests.cs`, `Reset/ResetClientTests.cs`, `Reset/ResetViewModelTests.cs`; `src/tests/integration/Brushka.Windows.IntegrationTests/Agents/AdministratorPipeTests.cs`

**Interfaces:**
- Consumes: `ResetProtocol`, `ResetPairing`, `ResetReply` (Task 6), `IPipeConnector`.
- Produces:

```csharp
internal sealed record ResetArguments;
internal union ParseArgumentsResult(AgentArguments, ResetArguments, InvalidArgumentsError);

internal sealed record ResetConfirmed;
internal sealed record ResetNotDoneError;
internal union ResetResult(ResetConfirmed, ResetNotDoneError);
internal interface IResetClient { Task<ResetResult> Reset(CancellationToken cancellationToken); }

internal interface IResetViewModel : INotifyPropertyChanged
{
    string Title { get; }
    string Text { get; }
    string? Problem { get; }        // after a failure
    string ConfirmText { get; }     // "Connect again", after a failure "Try again"
    string CancelText { get; }
    bool IsBusy { get; }            // disables both buttons
    event EventHandler? Finished;   // closes the window and ends the process
    Task Confirm();
}
```

`ResetClient` has one limit of `ResetProtocol.TimeLimit` for connecting, sending, and reading. It repeats the connection every second within it, because another request may hold the single instance.

Texts: `ResetTitle` "Connect this PC again" / "Подключить этот ПК заново"; `ResetText` "This PC will leave its family, and its limits stop at once. Screen time that was not sent yet is lost. In the web panel the PC stays in the list until a parent removes it there." / "Этот ПК выйдет из семьи, и ограничения сразу перестанут действовать. Неотправленное экранное время пропадёт. В веб-панели ПК останется в списке, пока родитель его не удалит."; `ResetConfirm` "Connect again" / "Подключить заново"; `ResetCancel` "Cancel" / "Отмена"; `ResetProblem` "It did not work. Nothing was confirmed by Brushka on this PC." / "Не получилось: Brushka на этом ПК не подтвердила сброс."; `ResetRetry` "Try again" / "Повторить".

- [ ] **Step 1: Tests**
  - `Parse_ReturnsReset_WhenOnlyResetArgumentIsGiven`; `--reset-pairing` with anything else is invalid.
  - `ResetClientTests`: done, failed, no pipe for 10 seconds, no answer for 10 seconds, a connection that closes, and an invalid answer. Only the first gives `ResetConfirmed`.
  - `ResetViewModelTests`: `Confirm_RaisesFinished_WhenDone`; `Confirm_ShowsProblemAndRetry_WhenNotDone`; `Confirm_SendsOnce_WhenCalledWhileBusy`; `Confirm_ClearsProblem_WhenTriedAgain`.
  - Integration (Elevated): `Reset_ReturnsConfirmed_WhenListenerRuns`: the real `ResetClient` against the real `ResetListener` with a substituted `IPairingReset`.
- [ ] **Step 2: Implement.** In this mode `App` opens only `ResetWindow`: no tray icon, no agent link, no pairing presenter. "Cancel" has the first focus and reacts to Escape. Closing the window ends the process with code 0.
- [ ] **Step 3: Run** Agent and Windows. Expected: pass.
- [ ] **Step 4: Check by hand** with the console run as administrator and the developer mode in Connected: decline UAC, leave the UAC dialog open for more than 60 seconds (the agent stays), confirm (the pairing window opens with a new code), and stop the service first (the problem appears). Repeat UAC once from a standard account.
- [ ] **Step 5: Check the environment of the elevated process by hand.** In the standard account set user variables with `setx`: `BRUSHKA_PROBE=1`, and `DOTNET_STARTUP_HOOKS` with the path of a harmless test assembly that writes its user name into a file. Sign out and in, start the agent, and start the reset with the password of another, administrator account. While the reset window is open, look for both variables in the elevated process (for example with Process Explorer as administrator), and check that the file has no entry of the administrator account. Repeat with the variables set only for the process that starts the agent. If one reaches the elevated process, stop and ask through the channel. Remove the variables afterwards and write the result into ADR-0005.

### Task 12: Documents and final checks

**Files:** every row of spec section 12, and `docs/operations/windows-service.md`, `docs/operations/test-scenarios/windows-service-host.md` (the machine settings need `Pairing:ConfirmationPage` now), `docs/operations/test-scenarios/manual-regression.md`, `.agents/rules/tests.md`.

- [ ] **Step 1: Architecture.** ADR-0005: an update with the status push, `startPairing` as the single exception, the pipe for administrators, why its client is not checked (D15), the elevated process, and the rejected alternatives (show the code only to administrators; let the normal agent reset; UAC for starting codes again). ADR-0029: `Pairing:ConfirmationPage`, why the server does not send the address, and the steps of a move to another domain (D6), with the limit that a PC that was off during the move must be updated by hand. `overview.md` sections 6.5 and 8.1.
- [ ] **Step 2: Security.** `security-and-privacy.md` section 4: replace both places that say codes appear only in administrator sessions and that an administrator restarts pairing; add the three accepted risks of the spec, the family name on the PC, and the reset. In the table of threats, the row about the agent channel (line 38) says that no message of the agent changes anything and that the service accepts only the process it started: name both exceptions there.
- [ ] **Step 3: Rules.** `.agents/rules/windows-client.md`: the two exceptions, and "a new table of the local database is emptied by `FamilyDataRemoval` or named as kept in its test". `tests.md`: new shared helpers (`BasicUser`, `ChannelFixture.Pairing`).
- [ ] **Step 4: Backlog.** E07-F07-S01: criteria and notes as decided, status as `implement-story` says. E04-F01-S03: codes in every account, no UAC for a restart after 24 hours, report through `IPairingState`, Preparing is the signal to work and a reset also ends an open pairing; `PairingStartup` reports Preparing only after a successful read without a credential, never after a failed one; commit the credential only on success, in one operation after `IFamilyDataRemoval.Remove`, and report Connected, both under `IAccountingGate` and only when the pairing was not reset meanwhile; ask for `familyName` after pairing and report it with `TryReport`, so a late answer never overwrites a reset; build links with `IConfirmationLinks`; the stop after 24 hours survives a restart of the service and of the PC: the time of the first start is stored on the PC, a new start from the agent or a reset begins a new period, and the stored value is handled by the table test of the reset (tests for a restart before and after the 24 hours). E06-F06-S02: a sync answer is applied under `IAccountingGate` and only when the pairing is still the one the request was sent for, so an answer after a reset writes no accounts, time zone, or other data of the old family; `ITimeKeeping.Synchronize` changes the clock in memory before anything is saved, so the check comes before it; sending the time left makes a second writer in `AgentChannel`, so the writes of one connection are serialized. E07-F05 and E06-F09: the PIN as a second way to the reset, checked by the service (D14). E08-F05: a PC that was reset offline is found as silent. E11: tell the parents when a PC is reset locally, panel first, push later. E12: recommend a standard account for the child before the installation; the installer writes `Pairing:ConfirmationPage` and contains a Release build without `DevelopmentPairing` (checked in E12-F01). The main checkout has an unrelated, uncommitted change in `E12-distribution.md`: do not touch that checkout.
- [ ] **Step 5: Design brief.** AG-03, AG-08, AG-09, AG-10, and the two answered questions (reset is the way back from a wrong family; old rules stop at once).
- [ ] **Step 6: Operations.** Developer mode with its sequence, that the reset needs an elevated console and deletes the local data of that PC, the new setting, and the manual checks of Tasks 9 and 11 that cannot be automated, with the reason.
- [ ] **Step 7: Search** `git grep -n -i "administrator session"` and `git grep -n "superpowers"` in the changed files outside `docs/superpowers`: no old rule and no link is left.
- [ ] **Step 8: Final run** from `src/`: `dotnet csharpier check .`, `dotnet build Brushka.slnx`, `dotnet test --solution windows.slnf` (once elevated), `dotnet test --solution server.slnf`, `dotnet test --solution web.slnf`, and `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: everything passes without warnings.

## Criteria and tasks

| Criteria | Tasks |
|---|---|
| A1 to A5 | 3, 4, 9 |
| A6 | 10 |
| A7 | 4, 8 |
| A8, A10 | 6, 10, 11 |
| A9 | 5 |
| A11 | 3 |
| A12 | 1 |
| A13 | 1, 3, 4, 5, 6 |
| A14 | 9, 10, 11 |
| A15 | 7 |
| A16 | 2 |
