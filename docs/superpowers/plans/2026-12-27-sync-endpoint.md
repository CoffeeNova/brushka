# Sync endpoint Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Story: E06-F06-S01
Communication: comm/e06-f06-s01, file `communication.md`, script `.agents/scripts/story-comm.sh`

**Goal:** A PC uploads its usage with `POST /api/v1/devices/me/sync` and gets the full state it needs to enforce the rules; the server stores intervals and daily totals.

**Architecture:** The Usage module owns the endpoint and its two tables. It reads accounts, time zone, and limits through new interfaces in the `Contracts` of Devices, Families, and Policies. A pure domain function decides about each interval; an advisory lock per family orders syncs and child removals.

**Tech Stack:** .NET 11, minimal APIs, Mediator, EF Core with Npgsql, Ardalis.Specification, `Brushka.Shared.Policy` (NodaTime inside), NUnit, Shouldly, NSubstitute, Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-27-sync-endpoint-design.md`

## Global Constraints

- Paths are relative to `src/` unless they start with `docs/`, `bruno/`, or `.agents/`. Run `dotnet` from `src/`.
- Limits: 500 intervals, body 131072 bytes, 12 requests per minute per device, duration 1 to 900000 ms, 5 minutes of future tolerance, 90 days of age.
- Rejection reasons on the wire: `invalid`, `notMapped`, `beforeMapping`, `inFuture`, `tooOld`.
- A SID, a start time, or a duration never reaches a log. A type with a SID overrides `ToString` to return its type name.
- Every row has `FamilyId` and its type implements `IFamilyOwned`. No cross-schema access, no `ExecuteDelete` in handlers.
- Migrations are additive and generated with `dotnet ef migrations add` (docs/operations/server-development.md, line 309).
- No new package and no new setting. Never mention the spec or this plan in code, ADRs, or the backlog.
- Module `Api` and `Infrastructure` projects never use a type from another module's `Contracts`.

## Review Focus

- `startedAt` arrives with an offset such as `+02:00`: it is stored as UTC and does not fail in Npgsql, which accepts only UTC (Task 3, Task 5).
- `startedAt` near `DateTimeOffset.MaxValue`: rejected as `inFuture`, no overflow exception for the batch (Task 3).
- `sid` is an empty string: only this interval is rejected, the batch goes on (Task 5).
- The child was removed, but Devices has not unmapped the account yet: the account is left out of the response and its intervals are rejected (Task 5).
- An account that is missing from the last account report still syncs (Task 1).

---

### Task 1: Start of a mapping and mapped accounts of a device

**Files:**
- Modify: `server/modules/devices/Brushka.Devices.Domain/Accounts/DeviceAccount.cs`, `.../Brushka.Devices.Application/Accounts/MapAccount/MapAccountHandler.cs` (inject `TimeProvider`), `.../Bootstrap/DevicesApplicationBootstrap.cs`
- Create: `.../Brushka.Devices.Contracts/Accounts/IMappedAccounts.cs`, `MappedAccountsModel.cs`, `.../Brushka.Devices.Application/Accounts/MappedAccounts.cs`, `MappedAccountsOfDevice.cs` (projection specification)
- Create: migration `AddAccountMappedSince` (column `mapped_since`, nullable, no backfill)
- Modify: every caller of `MapTo` in tests
- Test: `tests/unit/Brushka.Devices.UnitTests/Accounts/DeviceAccountTests.cs`, `MapAccountHandlerTests.cs`, `tests/integration/Brushka.Host.IntegrationTests/Devices/MappedAccountsTests.cs`

**Interfaces:**
- Produces:

```csharp
// DeviceAccount
public DateTimeOffset? MappedSince { get; private set; }
public void MapTo(Guid childId, DateTimeOffset now);

// Brushka.Devices.Contracts.Accounts
public interface IMappedAccounts
{
    /// <summary>Accounts of the device with a child, also those currently removed from the PC.</summary>
    Task<MappedAccountsResult> Find(Guid deviceId, CancellationToken cancellationToken);
}
public sealed record MappedAccountsModel(Guid FamilyId, IReadOnlyList<MappedAccount> Accounts);
public sealed record MappedAccount(Guid AccountId, string Sid, Guid ChildId, DateTimeOffset? MappedSince);
public union MappedAccountsResult(MappedAccountsModel, NotFoundError);
```

- [ ] **Step 1: Write failing unit tests** in `DeviceAccountTests`:
  - `MapTo_SetsMappedSince_WhenAccountWasUnmapped` (`MappedSince == now`)
  - `MapTo_RestartsMappedSince_WhenChildChanges` (second `now` one hour later wins)
  - `MapTo_KeepsMappedSince_WhenChildIsSame` (first `now` stays)
  - `Unmap_ClearsMappedSince_WhenAccountIsMapped` (null)
  - `MapTo_RestartsMappedSince_WhenChildIsMappedBack` (child A, child B, child A: the third time wins)

  In `MapAccountHandlerTests`: `Handle_SetsMappedSinceFromClock_WhenAccountIsMapped`, with a `FakeTimeProvider`.
- [ ] **Step 2: Run** `dotnet test --project tests/unit/Brushka.Devices.UnitTests/Brushka.Devices.UnitTests.csproj`. Expected: build fails, `MapTo` has no second parameter.
- [ ] **Step 3: Implement** the domain change and the handler; update the callers. Run again. Expected: pass.
- [ ] **Step 4: Write failing tests** for the contract.

  Unit, `tests/unit/Brushka.Devices.UnitTests/Accounts/MappedAccountsTests.cs`:
  - `IsSatisfiedBy_MatchesMappedAccountsOfDevice_WhenAccountsDiffer` (`MappedAccountsOfDevice`: mapped yes, mapped and removed from the PC yes, unmapped no, other device no)
  - `Find_ReturnsNotFound_WhenDeviceRowIsMissing` (substituted repositories)
  - `ToString_HidesSid_WhenAccountIsPrinted`

  Integration, `MappedAccountsTests` (resolve `IMappedAccounts` in a `FamilyScopes` scope):
  - `Find_ReturnsStoredMapping_WhenAccountIsMapped` (family ID and all four fields read back from the database)
  - `Find_ReturnsNotFound_WhenDeviceIsOfOtherFamily` (query filter)
- [ ] **Step 5: Implement** `MappedAccounts` (internal, scoped; loads the `Device` row first) and the migration. Run the fixture. Expected: pass.

### Task 2: Time zone of a family and limits of its children

**Files:**
- Create: `server/modules/families/Brushka.Families.Contracts/Families/IFamilyTimeZones.cs`, `.../Brushka.Families.Application/Families/FamilyTimeZones.cs`; register in `FamiliesApplicationBootstrap`
- Create: `server/modules/policies/Brushka.Policies.Contracts/Limits/IChildLimits.cs`, `ChildLimits.cs`, `.../Brushka.Policies.Application/Limits/ChildLimitsReader.cs`, `PoliciesOfChildren.cs` (specification), `WeekdayLimitsMapper.cs`; register in `PoliciesApplicationBootstrap`
- Modify: `.../Brushka.Policies.Api/Limits/PolicyResponseMapper.cs` (uses `WeekdayLimitsMapper`, its own `ToWeekdays` is deleted)
- Test: `tests/unit/Brushka.Policies.UnitTests/Limits/WeekdayLimitsMapperTests.cs`, `ChildLimitsReaderTests.cs`, `tests/integration/Brushka.Host.IntegrationTests/Families/FamilyTimeZonesTests.cs`

**Interfaces:**
- Produces:

```csharp
// Brushka.Families.Contracts.Families
public interface IFamilyTimeZones
{
    /// <summary>IANA ID. Null also for a family outside the caller's family scope.</summary>
    Task<string?> Find(Guid familyId, CancellationToken cancellationToken);
}

// Brushka.Policies.Contracts.Limits
public interface IChildLimits
{
    /// <summary>One entry per child ID, in the order given. Version 0 and unlimited without a stored policy.</summary>
    Task<IReadOnlyList<ChildLimits>> List(
        Guid familyId, Guid deviceId, IReadOnlyList<Guid> childIds, CancellationToken cancellationToken);
}
public sealed record ChildLimits(Guid ChildId, int PolicyVersion, WeekdayLimits Device, WeekdayLimits Shared);

// Brushka.Policies.Application.Limits
public static class WeekdayLimitsMapper { public static WeekdayLimits ToWeekdays(DailyLimits limits); }
```

- [ ] **Step 1: Write failing unit tests**
  - `ToWeekdays_KeepsEveryDay_WhenDaysDiffer` (Monday 1 to Saturday 6, Sunday null)
  - `List_ReturnsUnlimitedVersionZero_WhenChildHasNoPolicy`
  - `List_ReturnsLimitsOfDevice_WhenPolicyHasSeveralDevices` (policy with two PCs and a shared limit: the asked PC's limit, the shared limit, the version)
  - `List_ReturnsUnlimitedDevice_WhenPolicyDoesNotNameDevice`
  - `List_KeepsOrder_WhenSeveralChildrenAreGiven`
- [ ] **Step 2: Implement** both Policies types. Run `dotnet test --project tests/unit/Brushka.Policies.UnitTests/Brushka.Policies.UnitTests.csproj`. Expected: pass.
- [ ] **Step 3: Write failing integration tests** `FamilyTimeZonesTests`: `Find_ReturnsTimeZone_WhenFamilyIsInScope` (`Europe/Berlin`, family from `FamilyApi.CreateFamily`), `Find_ReturnsNull_WhenFamilyIsOutOfScope`.
- [ ] **Step 4: Implement** `FamilyTimeZones` with a projection specification. Run the fixture and `Policies/GetPolicyTests`. Expected: pass.

### Task 3: Decide about intervals and divide them by day

**Files:**
- Create in `server/modules/usage/Brushka.Usage.Domain/Intervals/`: `ReportedInterval.cs`, `UsageDevice.cs`, `UsageInterval.cs`, `UsageIntake.cs`, `RejectedInterval.cs`, `RejectionReason.cs`
- Create in `.../Brushka.Usage.Domain/Days/`: `DailyUsage.cs`, `DayShares.cs`
- Modify: `Brushka.Usage.Domain.csproj` (reference `Brushka.Shared.Policy`)
- Test: `tests/unit/Brushka.Usage.UnitTests/Intervals/UsageIntakeTests.cs`, `Days/DaySharesTests.cs`, `Days/DailyUsageTests.cs`

**Interfaces:**
- Produces:

```csharp
public sealed record ReportedInterval(Guid Id, string Sid, DateTimeOffset StartedAt, long DurationMilliseconds);
public sealed record UsageAccount(Guid AccountId, string Sid, Guid ChildId, DateTimeOffset? MappedSince);
public sealed record UsageDevice(Guid FamilyId, Guid DeviceId, IReadOnlyList<UsageAccount> Accounts);
public enum RejectionReason { Invalid, NotMapped, BeforeMapping, InFuture, TooOld }
public sealed record RejectedInterval(Guid Id, RejectionReason Reason);
public sealed record UsageDecision(
    IReadOnlyList<UsageInterval> Accepted, int RepeatedCount, IReadOnlyList<RejectedInterval> Rejected);

public static class UsageIntake
{
    public static UsageDecision Decide(
        UsageDevice device, IReadOnlyList<ReportedInterval> reported, IReadOnlySet<Guid> storedIds, DateTimeOffset now);
}

// UsageInterval : AggregateRoot, IFamilyOwned
// FamilyId, DeviceId, DeviceAccountId, ChildId, IntervalId, StartedAt (UTC, whole milliseconds), DurationMilliseconds (long)

// DailyUsage : AggregateRoot, IFamilyOwned
// FamilyId, DeviceId, DeviceAccountId, ChildId, Date (DateOnly), DurationMilliseconds (long)
public static DailyUsage Create(UsageInterval interval, DateOnly date);   // starts at 0
public void Add(long milliseconds);                                       // throws below 1

public sealed record DayShare(DateOnly Date, long Milliseconds);
public sealed record DayShareList(IReadOnlyList<DayShare> Shares);
public union DaySharesResult(DayShareList, UnknownTimeZoneError);
public static class DayShares { public static DaySharesResult Of(UsageInterval interval, string timeZoneId); }
```

- [ ] **Step 1: Write failing tests** `UsageIntakeTests`, `now` = 2027-01-04T12:00Z, account mapped since 2027-01-01T00:00Z:
  - `Decide_AcceptsInterval_WhenItIsValid` (all fields, account and child of the mapping)
  - `Decide_StoresUtcMilliseconds_WhenStartHasOffsetAndTicks` (`10:00:00.1234567+02:00` becomes `08:00:00.123Z`)
  - `Decide_RejectsInvalid_WhenIdOrDurationIsOutOfRange` (cases: empty ID; duration 0, -1, 900001, `long.MaxValue`)
  - `Decide_AcceptsInterval_WhenDurationIsAtLimit` (1, 900000)
  - `Decide_RejectsNotMapped_WhenSidIsUnknown`, `..._WhenSidDiffersInCase`
  - `Decide_RejectsBeforeMapping_WhenStartIsEarlier` (one tick before; exactly at `MappedSince` is accepted)
  - `Decide_AcceptsInterval_WhenMappedSinceIsNull`
  - `Decide_RejectsInFuture_WhenEndIsAfterTolerance` (end at `now` + 5 min accepted, 1 ms later rejected)
  - `Decide_RejectsInFuture_WhenStartIsNearMaxValue` (`DateTimeOffset.MaxValue`, no exception)
  - `Decide_RejectsTooOld_WhenStartIsBeforeRetention` (`MappedSince` null; exactly 90 days accepted, 1 ms earlier rejected)
  - `Decide_CountsRepeated_WhenIdIsStored` (also with an unmapped SID: not rejected)
  - `Decide_KeepsFirstOutcome_WhenIdRepeatsInBatch` (first accepted: one accepted, one repeated; first rejected: one rejected, one repeated)
  - `Decide_AcceptsOthers_WhenOneIsRejected`
  - `ToString_HidesSid_WhenIntervalIsPrinted` (also `UsageAccount`)
- [ ] **Step 2: Write failing tests** `DaySharesTests` in `Europe/Berlin`:
  - `Of_ReturnsOneDay_WhenIntervalIsInside`
  - `Of_SplitsAtFamilyMidnight_WhenIntervalCrossesIt` (2027-01-03T22:58Z, 5 min: 120000 on 2027-01-03, 180000 on 2027-01-04)
  - `Of_ReturnsOneDay_WhenIntervalEndsAtMidnight`
  - `Of_AddsUpToDuration_WhenClocksChange` (2027-03-28T00:58Z, 5 min: one share of 300000)
  - `Of_ReturnsUnknownTimeZone_WhenIdIsUnknown`

  `DailyUsageTests`: `Add_SumsMilliseconds_WhenCalledTwice`, `Add_Throws_WhenValueIsNotPositive`.
- [ ] **Step 3: Implement.** `Decide` checks in the order of the spec table and compares SIDs ordinally. Compare `StartedAt` with the limit before adding the duration to it. `DayShares` walks from `FamilyCalendar.Day(start)` to the day at its `End`, using `FamilyDay.Overlap`.
- [ ] **Step 4: Run** `dotnet test --project tests/unit/Brushka.Usage.UnitTests/Brushka.Usage.UnitTests.csproj`. Expected: pass.

### Task 4: Store usage and daily totals

**Files:**
- Create in `server/modules/usage/Brushka.Usage.Application/Intervals/`: `IUsageLock.cs`, `IUsageRecorder.cs`, `UsageRecorder.cs`, `StoredIntervalIds.cs`, `DailyUsageOfAccounts.cs`; register in `UsageApplicationBootstrap`
- Create in `.../Brushka.Usage.Infrastructure/`: `Data/UsageIntervalConfiguration.cs`, `Data/DailyUsageConfiguration.cs`, `Intervals/AdvisoryUsageLock.cs`, migration `AddUsageIntervals`; modify `UsageDbContext`, `UsageInfrastructureBootstrap` (`AddRepositories` for both aggregates, the lock)
- Modify: `Brushka.Usage.Application.csproj` (`stbychkov.AutoLoggerMessage`; `InternalsVisibleTo` for `DynamicProxyGenAssembly2`, `Brushka.Usage.UnitTests`, `Brushka.Host.IntegrationTests`)
- Test: `tests/unit/Brushka.Usage.UnitTests/Intervals/UsageRecorderTests.cs`; helper `tests/integration/Brushka.Host.IntegrationTests/Usage/StoredUsage.cs`; `Usage/UsagePersistenceTests.cs`

**Interfaces:**
- Consumes: Task 3 types.
- Produces:

```csharp
public interface IUsageLock { Task Acquire(Guid familyId, CancellationToken cancellationToken); }  // key usage:{familyId:D}

public interface IUsageRecorder  // public: the constructor of the public handler takes it
{
    // Adds to the repositories and never saves. The caller holds IUsageLock.
    Task<UsageDecision> Record(
        UsageDevice device, IReadOnlyList<ReportedInterval> reported, string timeZoneId, CancellationToken cancellationToken);
}

// test helper
StoredUsage.Intervals(services, familyId, childId); StoredUsage.Days(services, familyId, childId);
```

- [ ] **Step 1: Write failing unit tests** `UsageRecorderTests` with substituted repositories and a `FakeTimeProvider`:
  - `Record_AddsIntervalAndDay_WhenDayIsNew`
  - `Record_AddsToOneDay_WhenSeveralIntervalsShareIt` (one `DailyUsage` added, sum of both)
  - `Record_ChangesStoredDay_WhenDayExists` (no new `DailyUsage`)
  - `Record_StoresIntervalWithoutDay_WhenTimeZoneIsUnknown` (one log record at `Error` with the family ID)
- [ ] **Step 2: Implement** the recorder: read the stored IDs of this device, decide with the clock's time, add intervals, load the days of the affected accounts and dates once, add shares. Day key: (`DeviceAccountId`, `ChildId`, `Date`). Run the unit tests. Expected: pass.
- [ ] **Step 3: Map the tables** as in the spec, Modules, Usage: unique (`device_id`, `interval_id`), index (`child_id`, `started_at`), unique (`device_account_id`, `child_id`, `date`), index (`child_id`, `date`). Generate the migration.
- [ ] **Step 4: Write integration tests** `UsagePersistenceTests`:
  - `SaveChanges_Throws_WhenDeviceRepeatsIntervalId` (`DbUpdateException`)
  - `SaveChanges_StoresBoth_WhenDevicesUseSameIntervalId`
  - `SaveChanges_Throws_WhenDayOfAccountAndChildRepeats` (`DbUpdateException` from the unique index on `daily_usage`)
  - `List_ReturnsNothing_WhenFamilyIsOutOfScope`

  Run them. Expected: pass.

### Task 5: The endpoint

**Files:**
- Create in `shared/contracts/Brushka.Shared.Contracts/Sync/`: `SyncFields.cs`, `SyncRequest.cs`, `SyncResponse.cs`
- Create: `server/building-blocks/Brushka.BuildingBlocks.Api/RateLimiting/FixedWindow.cs` (moved from `Devices.Api`, public), `DeviceRateLimitPartition.cs`; modify `Devices.Api/RateLimiting/DeviceRateLimits.cs` and `PairingAttemptLimits.cs`
- Create in `server/modules/usage/Brushka.Usage.Application/`: `UsageAccessPolicies.cs` (`DeviceToken`, re-exported from Identity `Contracts`), `Sync/SyncDevice/SyncDeviceCommand.cs`, `SyncDeviceHandler.cs`, `Sync/Models/SyncDeviceModel.cs`
- Create in `.../Brushka.Usage.Api/`: `Sync/SyncEndpoints.cs`, `Sync/SyncResponseMapper.cs`, `RateLimiting/UsageRateLimits.cs`; modify `Bootstrap/UsageModuleBootstrap.cs` (`AddValidation()`, rate limits, `MapGroup(ApiRoutes.V1)`)
- Modify: `Brushka.Usage.Application.csproj` (reference the `Contracts` of Devices, Families, Policies, Identity)
- Modify: `server/host/openapi/brushka-api-v1.json` (generated by the host build); create `bruno/Devices/sync.yml`
- Test: `tests/unit/Brushka.Usage.UnitTests/Sync/SyncDeviceHandlerTests.cs`; `tests/integration/Brushka.Host.IntegrationTests/Usage/SyncApi.cs` (path, request and interval builders), `Usage/SyncTests.cs`, `Usage/SyncRefusalTests.cs`

**Interfaces:**
- Consumes: `IMappedAccounts`, `IFamilyTimeZones`, `IChildLimits`, `IChildProfiles.Exists`, `IUsageLock`, `IUsageRecorder`.
- Produces:

```csharp
public static class SyncFields { public const int MaxIntervals = 500; }

public sealed record SyncRequest(
    [property: JsonRequired, Required, MaxLength(SyncFields.MaxIntervals)] IReadOnlyList<SyncInterval> Intervals);
public sealed record SyncInterval(
    [property: JsonRequired] Guid Id,
    [property: JsonRequired, Required(AllowEmptyStrings = true)] string Sid,
    [property: JsonRequired] DateTimeOffset StartedAt,
    [property: JsonRequired] long DurationMilliseconds);

public sealed record SyncResponse(
    DateTimeOffset ServerTime, string TimeZone, IReadOnlyList<SyncAccount> Accounts,
    IReadOnlyList<SyncChild> Children, IReadOnlyList<SyncRejectedInterval> RejectedIntervals);
public sealed record SyncAccount(string Sid, Guid ChildId, DateTimeOffset? MappedSince);
public sealed record SyncChild(
    Guid ChildId, int PolicyVersion, WeekdayLimits DeviceLimits, WeekdayLimits SharedLimits, IReadOnlyList<SyncGrant> Grants);
public sealed record SyncGrant(DateOnly Date, int Minutes, Guid? DeviceId);
public sealed record SyncRejectedInterval(Guid Id, string Reason);

// Application
public sealed record SyncDeviceCommand(IReadOnlyList<ReportedInterval> Intervals) : ICommand<SyncDeviceResult>;
public sealed record SyncDeviceModel(
    DateTimeOffset ServerTime, string TimeZone, IReadOnlyList<UsageAccount> Accounts,
    IReadOnlyList<ChildLimitsModel> Children, IReadOnlyList<RejectedInterval> Rejected);
public sealed record ChildLimitsModel(Guid ChildId, int PolicyVersion, WeekdayLimits Device, WeekdayLimits Shared);
public union SyncDeviceResult(SyncDeviceModel, NotFoundError);

// BuildingBlocks.Api
public static class DeviceRateLimitPartition
{
    public static RateLimitPartition<Guid> Of(HttpContext context, int permitLimit, TimeSpan window);
}
```

`SyncRequest`, `SyncInterval`, `SyncResponse`, `SyncAccount`, `SyncDeviceCommand`, and `SyncDeviceModel` override `ToString`.

- [ ] **Step 1: Move the rate limit code.** Run `dotnet test --project tests/unit/Brushka.Devices.UnitTests/Brushka.Devices.UnitTests.csproj` and `Devices/ReportAccountsTests`. Expected: pass without a test change except `using` lines.
- [ ] **Step 2: Write failing unit tests** `SyncDeviceHandlerTests` with substitutes:
  - `Handle_ReturnsNotFound_WhenDeviceIsMissing`, `..._WhenTimeZoneIsMissing` (no lock taken)
  - `Handle_TakesNoLock_WhenNothingIsUploaded`
  - `Handle_TakesLockBeforeCheckingChildren_WhenIntervalsAreUploaded` (`Received.InOrder`)
  - `Handle_LeavesOutAccount_WhenChildNoLongerExists` (not in the model and not in the `UsageDevice` given to the recorder)
  - `Handle_ListsChildOnce_WhenItHasTwoAccounts`
  - `Handle_LogsCountsOnly_WhenIntervalsAreDecided` (device ID, accepted, repeated, and the number per reason; no SID)
- [ ] **Step 3: Implement** the command and handler in the order of the spec, Flow and concurrency. `ServerTime` is read last. The transaction behavior commits; the handler never saves.
- [ ] **Step 4: Write failing integration tests** `SyncTests`. Arrange with `PolicyApi.CreateChild`, `RegisteredDevices.Register`, and `StoredAccounts` with `MapTo(childId, now - 1 day)`; use times relative to the current time and compare the sum over all days, so that midnight does not break a test:
  - `PostSync_StoresUsageAndReturnsState_WhenIntervalIsValid` (interval with offset `+02:00`; `200`; time zone `Europe/Berlin`; account; policy version 1 and saved limits; empty grants; server time within 1 minute; one stored interval; total equals its duration)
  - `PostSync_ReturnsUnlimited_WhenChildHasNoPolicyAndNothingIsUploaded`
  - `PostSync_CountsOnce_WhenRequestIsRepeated`
  - `PostSync_CountsOnce_WhenEqualRequestsRunInParallel` (both `200`)
  - `PostSync_AddsToTotal_WhenSecondIntervalFollows`
  - `PostSync_RejectsOnlyBadIntervals_WhenBatchIsMixed` (raw JSON: one valid, one empty SID, one duration 0, one in the future, one older than 90 days; exact reason strings; the valid one is stored). The oldest needs an account with `MappedSince` null, stored through SQL or a second account.
  - `PostSync_RejectsSid_WhenAccountIsOfOtherPc` (cases: same family, other family; the same SID mapped there; nothing stored for either child)
  - `PostSync_RejectsEarlierUsage_WhenAccountIsMappedToOtherChild` (map to a second child through `PUT` of the account; usage from 10 minutes ago: `beforeMapping`, nothing stored for either child, `mappedSince` in the response is after it)
- [ ] **Step 5: Write failing integration tests** `SyncRefusalTests`:
  - `PostSync_ReturnsBadRequest_WhenBodyIsInvalid` (no `intervals`; null item; item without `startedAt`; 501 items; the body does not contain the SID)
  - `PostSync_ReturnsNotFound_WhenDeviceRowIsMissing` (`AssertNotFoundForOtherFamilyDevice`)
  - `PostSync_IsRefused_WhenCallerIsParent` (same status as `ReportAccountsTests` expects for a parent token)
  - `PostSync_ReturnsPayloadTooLarge_WhenBodyExceedsLimit` (131073 bytes; follow the body limit test in `ReportAccountsTests`)
  - `PostSync_ReturnsTooManyRequests_WhenLimitIsExceeded` (13th request, `Retry-After`; a second device still gets `200`)
  - `PostSync_LogsNoPersonalData_WhenIntervalsAreStoredAndRejected` (`ShouldNotLogAny` with both SIDs and the start time as sent)
- [ ] **Step 6: Implement** the endpoint: policy `UsageAccessPolicies.DeviceToken`, tag `Devices`, `RequestSizeLimitAttribute(131072)`, produces `401`, `413`, `429`; a null item gives `400` as in `AccountEndpoints.Report`. The mapper turns `RejectionReason` into the wire strings with an exhaustive `switch`. `Grants` is an empty list.
- [ ] **Step 7: Run** the `Usage` tests of `Brushka.Host.IntegrationTests`, `OpenApiTests`, and `EndpointAuthorizationTests`. Expected: pass, and `brushka-api-v1.json` shows only additions.

### Task 6: Delete usage of a removed child

**Files:**
- Create in `server/modules/usage/Brushka.Usage.Application/Intervals/RemoveChildUsage/`: `RemoveChildUsageHandler.cs` (internal sealed, `IIntegrationEventHandler<ChildProfileRemoved>`), `IntervalsOfChild.cs`, `DaysOfChild.cs`; register with `AddIntegrationEventHandler`
- Test: `tests/integration/Brushka.Host.IntegrationTests/Usage/RemovedChildUsageTests.cs`

**Interfaces:**
- Consumes: `IUsageLock.Acquire`, repositories, the keyed `IUnitOfWork` of `UsageModule.Key`.

- [ ] **Step 1: Write failing integration tests**
  - `DeleteChild_RemovesOnlyItsUsage_WhenTwoChildrenShareOnePc` (intervals and days of the first child are gone, those of the second stay)
  - `Handle_ChangesNothing_WhenEventIsDeliveredTwice` (store the event again with `StoredOutbox.Add`, make it older than 5 minutes, run `families-outbox`; the sibling's usage stays and the job reports no failure)
  - `DeleteChild_LeavesNoUsage_WhenSyncWaitsForLock`: hold `IUsageLock` of the family in a scope, start the sync, `WaitUntilBlocked(1)`, start the `DELETE` of the child, `WaitUntilBlocked(2)`, dispose the scope, await both. Sync answers `200` with `notMapped`; no interval and no day of the child is stored.
- [ ] **Step 2: Implement** the handler: lock, list, remove through the repositories, `SaveChanges`; log the child ID and the number of deleted intervals.
- [ ] **Step 3: Run** the fixture and `IntegrationEventRegistrationTests`. Expected: pass.

### Task 7: E2e scenarios, documentation, and gates

**Files:**
- Create: `docs/operations/test-scenarios/e2e/server/sync.md`, `tests/e2e/Brushka.Server.E2ETests/Scenarios/SyncTests.cs`, `Api/Models/SyncResponse.cs`; modify `Api/ApiPaths.cs`
- Modify: `docs/architecture/decisions/0010-offline-first-sync.md`, `docs/architecture/overview.md`, `docs/architecture/security-and-privacy.md`, `.agents/rules/tests.md`, `docs/backlog/epics/E05-policies.md`, `E06-windows-service.md`, `E13-privacy.md`

- [ ] **Step 1: Write the scenarios** (format of the catalog README) and automate them:
  - `SRV-SYN-01` A paired PC uploads usage and gets the limits of its child (mapped account, policy of 120 minutes; `200`, no rejected interval, limits 120)
  - `SRV-SYN-02` A repeated upload is accepted again (same request twice, both `200` without rejected intervals)
  - `SRV-SYN-03` Usage from before a new mapping counts for nobody (interval started before the mapping: `beforeMapping`)

  E2e runs only with the dev stack; run the project's checks without `E2E_RUN` and report whether the scenarios were run.
- [ ] **Step 2: Update ADR-0010** with "Update 2026-12-27: sync on the server": the owner decisions, the rejection table, approaches A to C with outcomes, the lock per family, and the accepted limits (a PC can report wrong usage of its own accounts; usage of an unknown time zone has no daily total). In Decision, replace "client-generated IDs and sequence numbers" with "client-generated IDs". In Consequences, say that the one sync endpoint is a `POST` that takes the usage and returns the full state, without a cursor.
- [ ] **Step 3: Update the other documents** as listed in the spec, Documentation and other files. `overview.md` 8.2 step 3 becomes `POST` and says that totals of other PCs follow with E05-F04.
- [ ] **Step 4: Update the backlog** as listed in the spec: E06-F06-S01 (criteria without the cursor and with the reset, status `Done`), notes in E06-F06-S02, E05-F02-S02, and E13-F04.
- [ ] **Step 5: Run the gates** from `src/`, each without errors or warnings:

```
dotnet csharpier check .
dotnet build server.slnf
dotnet test --solution server.slnf
dotnet test --project tests/fitness/Brushka.ArchitectureTests/Brushka.ArchitectureTests.csproj
dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj
```
