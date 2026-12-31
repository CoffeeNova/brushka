# Last sync time of a PC Implementation Plan

Story: E04-F03-S01

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Communication: branch `comm/e04-f03-s01` (local channel, never pushed; found by every session in this clone or its worktrees), file `communication.md`, script `.agents/scripts/story-comm.sh`

**Goal:** Every successful sync stores its server time for the PC, and the device list returns it.

**Architecture:** `Device` in the Devices module holds the time. The sync handler in Usage commits the usage first, then calls the new `IDeviceSyncTimes` in `Brushka.Devices.Contracts`, which commits in Devices. `Device` gets the `xmin` row version, and its writers repeat after a conflict. When the second write fails, the exception reaches the PC as `500` and the PC repeats.

**Tech Stack:** .NET 11, C# 15, EF Core with Npgsql, Mediator, Mapperly, NUnit, Shouldly, NSubstitute, Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-31-last-sync-time-design.md`

## Global Constraints

- The branch `feat/e04-f03-s01-last-sync-time` is checked out in the worktree `E:\Repository\game-over-worktrees\E04-F03-S01`. Work there: git does not allow the same branch in a second worktree.
- Run every `dotnet` command from `src/`. Integration tests need Docker.
- Read `.agents/rules/csharp.md`, `csharp-style.md`, `backend.md`, `tests.md`, and `web.md` (Task 2) before editing.
- Usage is committed before the sync time. Never the other way round.
- Only the last time is stored: no history, no log line with the time.
- `catch` nothing around the second write.
- The migration only adds a nullable column: no default, no backfill.
- No em-dashes; Markdown paragraphs are not hard-wrapped.

Test commands, `<Class>` narrows to one class:

- Usage: `dotnet test --project tests/unit/Brushka.Usage.UnitTests/Brushka.Usage.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`
- Devices: `dotnet test --project tests/unit/Brushka.Devices.UnitTests/Brushka.Devices.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`
- Panel: `dotnet test --project tests/unit/Brushka.Web.Panel.UnitTests/Brushka.Web.Panel.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`
- Host: `dotnet test --project tests/integration/Brushka.Host.IntegrationTests/Brushka.Host.IntegrationTests.csproj --filter "FullyQualifiedName~<Class>"`

## Review Focus

- The second write fails after the usage is stored: the PC gets an error, the usage stays stored, the repeat succeeds (Task 3, order and failure tests; the repeat itself is covered by the existing `PostSync_CountsOnce_WhenRequestIsRepeated`).
- An earlier time arrives after a later one: the later one stays (Task 1).
- Two syncs of one PC overlap: the later time stays and neither gets an error (Task 1).
- A family with several PCs: only the PC that synced changes (Task 3, integration test).
- A sync that is refused, for example without a time zone: no time is stored (Task 3).
- A newer panel reads an answer without the field: null, no failure (Task 2).

---

### Task 0: Share the repeat after a conflict

**Files:**
- Move: `src/server/modules/policies/Brushka.Policies.Application/Limits/CommitAttempts.cs` to `src/server/building-blocks/Brushka.BuildingBlocks.Application/Data/CommitAttempts.cs`
- Test: `src/tests/unit/Brushka.BuildingBlocks.UnitTests/Application/CommitAttemptsTests.cs` (create)
- Modify: `docs/architecture/decisions/0014-clean-architecture-modules.md` (building block table, row `Brushka.BuildingBlocks.Application`)

**Interfaces:**
- Consumes: `CommitResult`, `ConflictError`.
- Produces, in `Brushka.BuildingBlocks.Application.Data`:

```csharp
public static class CommitAttempts
{
    public static Task Run(Func<CancellationToken, Task<CommitResult>> attempt, CancellationToken cancellationToken);

    public static Task<TResult> Run<TResult>(
        Func<CancellationToken, Task<AttemptResult<TResult>>> attempt,
        CancellationToken cancellationToken
    );
}

public sealed record AttemptFinished<TResult>(TResult Result);

public union AttemptResult<TResult>(AttemptFinished<TResult>, ConflictError);
```

- [ ] **Step 1: Write the failing tests** in `CommitAttemptsTests`, for the overload with a result: `Run_ReturnsResult_WhenFirstAttemptSucceeds` (one call), `Run_ReturnsResult_WhenAttemptSucceedsAfterConflict` (two calls), `Run_Throws_WhenEveryAttemptConflicts` (`InvalidOperationException`, three calls); and `Run_Throws_WhenEveryCommitConflicts` for the overload without one.
- [ ] **Step 2: Run** `dotnet test --project tests/unit/Brushka.BuildingBlocks.UnitTests/Brushka.BuildingBlocks.UnitTests.csproj --filter "FullyQualifiedName~CommitAttemptsTests"`. Expected: the build fails.
- [ ] **Step 3: Move and extend the class.** Three attempts for both overloads, one loop shared by both. The exception text names no policy: "The data kept changing during 3 attempts." The class comment about event delivery is no longer true for every caller: remove it. `RemovePolicyHandler` and `ResetUnlinkedDeviceHandler` already import the namespace.
- [ ] **Step 4: Run** the class again and the whole `Brushka.Policies.UnitTests` project. Expected: both pass, the Policies tests unchanged.

### Task 1: Store the time in Devices

**Files:**
- Modify: `src/server/modules/devices/Brushka.Devices.Domain/Devices/Device.cs`
- Create: `src/server/modules/devices/Brushka.Devices.Contracts/Devices/IDeviceSyncTimes.cs`
- Create: `src/server/modules/devices/Brushka.Devices.Application/Devices/DeviceSyncTimes.cs`
- Modify: `src/server/modules/devices/Brushka.Devices.Application/Bootstrap/DevicesApplicationBootstrap.cs`
- Modify: `src/server/modules/devices/Brushka.Devices.Infrastructure/Data/DeviceConfiguration.cs`
- Modify: `src/server/modules/devices/Brushka.Devices.Application/Devices/ReportClient/ReportClientHandler.cs`
- Create: migration `AddDeviceLastSync` in `src/server/modules/devices/Brushka.Devices.Infrastructure/Data/Migrations/` (generated, with the changed snapshot)
- Test: `src/tests/unit/Brushka.Devices.UnitTests/Devices/DeviceTests.cs` (modify), `src/tests/unit/Brushka.Devices.UnitTests/Devices/DeviceSyncTimesTests.cs` (create), `src/tests/integration/Brushka.Host.IntegrationTests/Devices/DeviceSyncTimesTests.cs` (create), `src/tests/integration/Brushka.Host.IntegrationTests/Devices/DevicePersistenceTests.cs` (modify)

**Interfaces:**
- Consumes: `IRepository<Device>.GetById`, `IModuleCommits` keyed with `DevicesModule.Key` (already registered), `CommitAttempts.Run<TResult>` and `AttemptResult<TResult>` (Task 0).
- Produces:

```csharp
namespace Brushka.Devices.Contracts.Devices;

public interface IDeviceSyncTimes
{
    Task<RecordSyncTimeResult> Record(Guid deviceId, DateTimeOffset syncedAt, CancellationToken cancellationToken);
}

public sealed record SyncTimeRecorded;

public union RecordSyncTimeResult(SyncTimeRecorded, NotFoundError);
```

  and on `Device`: `public DateTimeOffset? LastSyncAt { get; private set; }`, `public void RecordSync(DateTimeOffset syncedAt)`.

- [ ] **Step 1: Write the failing unit tests of `Device`** in `DeviceTests`, with a fixed `_syncedAt = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero)`:
  - `Create_LeavesSyncTimeEmpty_WhenRequestIsValid`: `device.LastSyncAt.ShouldBeNull()`.
  - `RecordSync_StoresTime_WhenNoneIsStored`: `RecordSync(_syncedAt)`, then `LastSyncAt.ShouldBe(_syncedAt)`.
  - `RecordSync_ReplacesTime_WhenNewOneIsLater`: stored `_syncedAt`, then `_syncedAt.AddMinutes(5)` is stored.
  - `RecordSync_KeepsTime_WhenNewOneIsEarlier`: stored `_syncedAt`, `RecordSync(_syncedAt.AddMinutes(-5))` leaves `_syncedAt`.
- [ ] **Step 2: Write the failing unit tests of `DeviceSyncTimes`** with substitutes for `IRepository<Device>` and `IModuleCommits`:
  - `Record_SavesTime_WhenDeviceExists`: the result is `SyncTimeRecorded`, `device.LastSyncAt.ShouldBe(_syncedAt)`, and `Commit` was received once.
  - `Record_ReadsDeviceAgain_WhenCommitConflicts`: `Commit` returns `ConflictError`, then `ChangesCommitted`; the result is `SyncTimeRecorded` and `GetById` was received twice.
  - `Record_ReturnsNotFound_WhenDeviceIsMissing`: the result is `NotFoundError`, `IModuleCommits` received no calls.
- [ ] **Step 3: Run both classes** (Devices command, `DeviceTests` and `DeviceSyncTimesTests`). Expected: the build fails because the members do not exist.
- [ ] **Step 4: Implement** `LastSyncAt` and `RecordSync`, the contract file above, and `internal sealed class DeviceSyncTimes : IDeviceSyncTimes` with the constructor `(IRepository<Device> devices, [FromKeyedServices(DevicesModule.Key)] IModuleCommits commits)`; one attempt loads, changes, and commits. Register it as `AddScoped<IDeviceSyncTimes, DeviceSyncTimes>()` next to `IMappedAccounts`. No log call.
- [ ] **Step 5: Run both classes again.** Expected: they pass.
- [ ] **Step 6: Map the row version** in `DeviceConfiguration`: `builder.Property<uint>("Version").IsRowVersion()`. Let `ReportClientHandler` load, change, mark (`IClientVersionWrites` stays), and commit inside `CommitAttempts.Run`, with `[FromKeyedServices(DevicesModule.Key)] IModuleCommits commits` as a new constructor parameter; log after the commit. The transaction behavior then has nothing left to save.
- [ ] **Step 7: Generate the migration** as in `docs/operations/server-development.md` (Add a migration), with the module `Devices` and the name `AddDeviceLastSync`. Expected: `Up` adds `last_sync_at` to `devices.devices`, type `timestamp with time zone`, `nullable: true`; `Down` drops it. EF may also generate an `AddColumn` for `xmin`. Check with `dotnet ef migrations script` (same project options) that the SQL of this migration contains no `xmin`; if it does, remove that operation from `Up` and `Down`.
- [ ] **Step 8: Write the integration tests.** `DeviceSyncTimesTests.Record_ReturnsNotFound_WhenDeviceIsOfOtherFamily` in the shape of `MappedAccountsTests` (own factory over `MigratedDatabase`, `RegisteredDevices.CreateAndSave`, `FamilyScopes.CreateForParent`): `Record` in the scope of another family returns `NotFoundError`, and the device read in a scope of its own family has `LastSyncAt` null. `DeviceSyncTimesTests.Record_KeepsLaterTime_WhenSyncsOverlap`: the first scope loads the device through `IRepository<Device>` (no time stored yet), `Record` with the later time commits in a second scope, then `Record` with the earlier time in the first scope returns `SyncTimeRecorded`, and the stored time is the later one. Prove the test: without `IsRowVersion()` it must fail, because the earlier time overwrites the later one.
- [ ] **Step 9: Adapt** `DevicePersistenceTests.SaveChanges_PreservesLastReportedVersionPair_WhenReportsReadBeforeEitherSave`: the handler now commits itself, so both scopes load the device before the first report, and the separate saves go away. Both cases keep their assertions. Rename it to `Handle_PreservesLastReportedVersionPair_WhenReportsOverlap`.
- [ ] **Step 10: Run** the Host command with `DeviceSyncTimesTests`, `DevicePersistenceTests`, `CurrentDeviceTests`, and `ConfirmPairingTests`. Expected: all pass.

### Task 2: Return the time in the device response

**Files:**
- Modify: `src/shared/contracts/Brushka.Shared.Contracts/Devices/DeviceResponse.cs`
- Modify: `src/server/modules/devices/Brushka.Devices.Application/Devices/Models/DeviceModel.cs`
- Modify (generated by the build): `src/server/host/openapi/brushka-api-v1.json`
- Modify: `bruno/Devices/list-family-devices.yml`, `bruno/Devices/confirm-pairing.yml`
- Test: `src/tests/unit/Brushka.Web.Panel.UnitTests/Api/PanelJsonContextTests.cs`; add the new argument `null` in `Features/Family/FamilyClientTests.cs`, `Features/Devices/DeviceClientTests.cs`, and `Features/Devices/AddDeviceTest.cs` of the same project

**Interfaces:**
- Consumes: `Device.LastSyncAt` (Task 1).
- Produces: `DateTimeOffset? LastSyncAt` as the last positional parameter of `DeviceResponse` and `DeviceModel`, without a default value. JSON name `lastSyncAt`.

- [ ] **Step 1: Write the failing panel tests**:
  - `Deserialize_ReadsDevice_WhenItIsComplete`: add `"lastSyncAt": "2026-12-31T12:00:00+00:00"` to the JSON and the same time to the expected `DeviceResponse`.
  - `Deserialize_ReadsNoSyncTime_WhenApiDoesNotSendIt`: the JSON without the field gives `LastSyncAt.ShouldBeNull()`.
- [ ] **Step 2: Run** the Panel command with `PanelJsonContextTests`. Expected: the build fails.
- [ ] **Step 3: Add the parameter** to both records and `null` to the three test files. The Mapperly mappers need no change.
- [ ] **Step 4: Run** the whole Panel project. Expected: it passes.
- [ ] **Step 5: Build** with `dotnet build server.slnf`. Expected: in the OpenAPI document only `DeviceResponse` changes, with `lastSyncAt` nullable and listed in `required`.
- [ ] **Step 6: Update the Bruno texts**: add `lastSyncAt` to the field lists of both requests, and to the device list "`lastSyncAt` is the server time of the last sync, null before the first one."

### Task 3: Store the time with every successful sync

**Files:**
- Modify: `src/server/modules/usage/Brushka.Usage.Application/Sync/SyncDevice/SyncDeviceHandler.cs`
- Modify: `bruno/Devices/sync.yml`
- Test: `src/tests/unit/Brushka.Usage.UnitTests/Sync/SyncDeviceHandlerTests.cs`, `src/tests/integration/Brushka.Host.IntegrationTests/Usage/SyncTests.cs`

**Interfaces:**
- Consumes: `IDeviceSyncTimes.Record` (Task 1), `DeviceResponse.LastSyncAt` (Task 2), `AccountApi.DevicesPath(familyId)`, `RegisteredDevices.Register(host, familyId)`.
- Produces: new constructor parameters of `SyncDeviceHandler`: `IDeviceSyncTimes syncTimes` and `[FromKeyedServices(UsageModule.Key)] IUnitOfWork unitOfWork`.

- [ ] **Step 1: Write the failing unit tests.** `SetUp` substitutes both new dependencies; `Record` returns `new SyncTimeRecorded()` by default.
  - `Handle_RecordsServerTime_WhenNothingIsUploaded`: `Record(_deviceId, _now, Cancellation)` was received once, and the model's `ServerTime` is `_now`.
  - `Handle_CommitsUsageBeforeSyncTime_WhenIntervalsAreUploaded`: `Received.InOrder` with `_recorder.Record(...)`, `_unitOfWork.SaveChanges(Cancellation)`, `_syncTimes.Record(_deviceId, _now, Cancellation)`.
  - `Handle_Throws_WhenSyncTimeCannotBeStored`: `Record` throws `TimeoutException`; `Should.ThrowAsync<TimeoutException>` under `// Act and Assert`, and `SaveChanges` was received once.
  - `Handle_ReturnsNotFound_WhenDeviceDisappearsDuringSync`: `Record` returns `NotFoundError`; the result is `NotFoundError`.
  - In the existing `Handle_ReturnsNotFound_WhenDeviceIsMissing` and `Handle_ReturnsNotFound_WhenTimeZoneIsMissing`: `_syncTimes.ReceivedCalls().ShouldBeEmpty()` and `_unitOfWork.ReceivedCalls().ShouldBeEmpty()`.
- [ ] **Step 2: Run** the Usage command with `SyncDeviceHandlerTests`. Expected: the build fails.
- [ ] **Step 3: Implement the new end of `Handle`** after `ListLimits`: read `_time.GetUtcNow()` once, commit the usage, record the time, return `NotFoundError` when that is the result, otherwise the model with the same time. The commit runs without intervals too. Move steps into private methods when `Handle` passes 15 lines.
- [ ] **Step 4: Run** the class again. Expected: it passes.
- [ ] **Step 5: Write the integration test** `SyncTests.PostSync_StoresServerTime_WhenNothingIsUploaded`: a PC from `CreatePc()` and a second PC registered in the same family; the first one syncs without intervals; the owner (`pc.Child.Owner.Token`) reads the device list as `DeviceResponse[]`. The first PC has `LastSyncAt` within 1 ms of the `ServerTime` of the sync response (PostgreSQL keeps microseconds), the second one has null.
- [ ] **Step 6: Run** the Host command with `~Usage.Sync` (covers `SyncTests` and `SyncRefusalTests`) and with `ListFamilyDevicesTests`. Expected: all pass, the existing tests unchanged.
- [ ] **Step 7: Update the Bruno text of the sync**: every `200` also stores the server time as the last sync time of the PC, which the device list returns.

### Task 4: E2E scenario

**Files:**
- Modify: `docs/operations/test-scenarios/e2e/server/sync.md`
- Modify: `src/tests/e2e/Brushka.Server.E2ETests/Api/Models/DeviceResponse.cs`, `src/tests/e2e/Brushka.Server.E2ETests/Scenarios/SyncTests.cs`

**Interfaces:**
- Consumes: JSON field `lastSyncAt` (Task 2), `ApiPaths.FamilyDevices`, `NewMappedPc`, `SyncSteps.Sync`.

- [ ] **Step 1: Write the scenario** `SRV-SYN-04 The parent sees when a PC synced last` in the format of the file, source `E04-F03-S01`. Precondition: the PC has not synced yet, and `GET /api/v1/families/{familyId}/devices` returns `lastSyncAt: null` for it. Steps: the PC syncs without intervals and gets `200 OK`; the parent reads the list again; the PC has a `lastSyncAt`.
- [ ] **Step 2: Automate it** as `SRV_SYN_04_PostSync_ShowsSyncTime_WhenPcSyncsFirstTime`. Add `DateTimeOffset? LastSyncAt` to the E2E model. The precondition is asserted in Arrange, the act is the sync.
- [ ] **Step 3: Run** the E2E command from `AGENTS.md` with `--filter "FullyQualifiedName~SyncTests"` (needs the dev stack for itself, see `docs/operations/server-development.md`). Expected: all scenarios pass. If the stack cannot run, say so in the PR instead of claiming a pass.

### Task 5: Documents and definition of done

**Files:**
- Modify: `docs/architecture/security-and-privacy.md`, `docs/architecture/decisions/0010-offline-first-sync.md`, `docs/architecture/overview.md`, `docs/architecture/persistence-flow.md`, `docs/backlog/epics/E04-devices.md`, `docs/backlog/epics/E09-web-panel.md`

Nothing outside `docs/superpowers/` may link to or mention the spec or this plan.

- [ ] **Step 1: `security-and-privacy.md`, section 7, Device registry**: `devices.devices` also holds the server time of the last sync (E04-F03-S01, owner decisions of 2026-12-28 and 2026-12-31). It tells when the PC was last connected. Only the last time is kept, because a history would be a log of when the PC was on. It is never logged.
- [ ] **Step 2: `0010-offline-first-sync.md`**: a new section "Update 2026-12-31: last sync time" with the owner decisions: the usage is committed first, then the time in Devices; a failed second write answers with an error and the PC repeats, with the accepted cost that new limits wait for the repeat; the time only moves forward and equals `serverTime`; overlapping writes of one device conflict on `xmin` and are repeated up to three times; the approaches table of the spec with its reasons.
- [ ] **Step 3: `overview.md`, section 7, `Device` row**: add "last sync time (nullable)" to the fields; replace "last seen is planned for E04-F03" with "online state is planned for E04-F03".
- [ ] **Step 4: `persistence-flow.md`** walks through `ReportClientHandler`: correct what Task 1 changed. The handler commits itself through `IModuleCommits` and repeats after a conflict, `TransactionBehavior` then has nothing left to save, and `xmin` is a concurrency check next to `family_id`.
- [ ] **Step 5: `E04-devices.md`**: set the story's status and add notes: `lastSyncAt` is also in `GET /devices/me` and the pairing confirmation; a sync with only rejected intervals counts as successful; PCs paired before the migration show null until their next sync; `updated_at` of a device changes with every sync; link ADR-0010 for the commit order.
- [ ] **Step 6: `E09-web-panel.md`, notes of E09-F06-S02**: the last sync time is `lastSyncAt` of the device list; null means that the PC has never synced.
- [ ] **Step 7: Run the definition of done** from `.agents/workflow.md`, from `src/`: `dotnet csharpier check .`, `dotnet build linux.slnf`, `dotnet test --solution linux.slnf`, and `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: no warnings, no failures.
- [ ] **Step 8: Check the API contract** from the repository root in Git Bash: `bash build/check-openapi-breaking.sh origin/main` (needs `oasdiff` on `PATH`; the `API contract` workflow runs it too). Expected: exit code 0.
