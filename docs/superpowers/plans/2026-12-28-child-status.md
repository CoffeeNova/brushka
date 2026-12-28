# Child status Implementation Plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Story: E05-F02-S02
Communication: comm/e05-f02-s02, file `communication.md`, script `.agents/scripts/story-comm.sh`. The channel is local: `send` and `wait` find it on their own in this clone and its worktrees.

**Goal:** `GET /api/v1/children/{childId}/status` returns, per PC of a child, today's usage, the time left, whether use is allowed now, and when that changes by itself.

**Architecture:** The Usage module owns the endpoint and sums today's usage per PC from stored intervals. It asks the Policies module through a new contract what that means; Policies runs `DailyLimitEngine`. Devices lists the mapped accounts of the child.

**Tech Stack:** .NET 11, minimal APIs, Mediator, EF Core with Npgsql, Ardalis.Specification, Mapperly, `Brushka.Shared.Policy`, NUnit, Shouldly, NSubstitute, Testcontainers.

**Spec:** `docs/superpowers/specs/2026-12-28-child-status-design.md`

## Global Constraints

- Paths are relative to `src/` unless they start with `docs/`, `bruno/`, or `.agents/`. Run `dotnet` from `src/`.
- Read-only feature: no table, migration, setting, package, lock, or rate limit.
- Field names on the wire: `localDate`, `usedSeconds`, `devices`, `deviceId`, `usedSeconds`, `isUnlimited`, `secondsLeft`, `allowedNow`, `nextChangeAt`.
- `secondsLeft` is null exactly when `isUnlimited` is true.
- One `now` per request, passed on to Policies.
- The shared limit counts the usage of all PCs in the answer.
- No SID is read, and no usage, date, or time reaches a log.
- `Api` projects never use a type of another module's `Contracts`; `Policies.Contracts` never uses a type of `Brushka.Shared.Policy`.
- Never mention the spec or this plan in code, ADRs, or the backlog.

## Review Focus

- The child has two Windows accounts on one PC: the PC appears once with the sum of both, and the engine does not throw on a repeated PC (Task 3).
- The stored interval was cut to milliseconds, `mappedSince` was not: an interval that starts in the millisecond of the mapping still counts (Task 3).
- An interval began yesterday at 23:58 and runs into today: only today's part counts, and the query still finds it (Task 3, Task 4).
- The PC of an unlinked account has usage of today: it appears neither in `devices` nor in the sum of the child (Task 3).
- The family has no PC yet: `200` with an empty list, not `404` or an error (Task 4).

---

### Task 1: Mapped accounts of a child (Devices)

**Files:**
- Modify: `server/modules/devices/Brushka.Devices.Contracts/Accounts/IMappedAccounts.cs`, `server/modules/devices/Brushka.Devices.Application/Accounts/MappedAccounts.cs`
- Create: `server/modules/devices/Brushka.Devices.Contracts/Accounts/ChildAccount.cs`, `server/modules/devices/Brushka.Devices.Application/Accounts/MappedAccountsOfChild.cs`
- Test: `tests/unit/Brushka.Devices.UnitTests/Accounts/MappedAccountsTests.cs`, `tests/integration/Brushka.Host.IntegrationTests/Devices/MappedAccountsTests.cs`

**Interfaces:**
- Produces:

```csharp
// IMappedAccounts, new member. Includes accounts currently removed from the PC.
Task<IReadOnlyList<ChildAccount>> ListOfChild(Guid familyId, Guid childId, CancellationToken cancellationToken);

/// <summary>MappedSince is null when the account was mapped before this time was recorded.</summary>
public sealed record ChildAccount(Guid AccountId, Guid DeviceId, DateTimeOffset? MappedSince);

internal sealed class MappedAccountsOfChild : Specification<DeviceAccount, ChildAccount> // (Guid familyId, Guid childId)
```

- [ ] **Step 1: Write failing tests.**
  - Unit `IsSatisfiedBy_MatchesMappedAccountsOfChild_WhenAccountsDiffer`: `MappedAccountsOfChild(familyId, childId)` matches the child's account and the child's account marked removed; not an unmapped one, not one of another child, not one with the same child ID in another family.
  - Integration `ListOfChild_ReturnsStoredMapping_WhenAccountIsMapped`: `result.ShouldBe([new ChildAccount(account.Id, account.DeviceId, _mappedSince)])`.
  - Integration `ListOfChild_ReturnsNothing_WhenChildIsOfOtherFamily`: the scope belongs to another family, the arguments name the family and child of the account; result empty (query filter).
- [ ] **Step 2: Run** `dotnet test --project tests/unit/Brushka.Devices.UnitTests/Brushka.Devices.UnitTests.csproj`. Expected: build fails, `MappedAccountsOfChild` is missing.
- [ ] **Step 3: Implement.** The projection selects no SID and no name. `ListOfChild` only passes the specification to the account repository.
- [ ] **Step 4: Run** both test projects, the integration one with `--filter "FullyQualifiedName~MappedAccountsTests"` (or the filter syntax of the configured runner). Expected: pass.

### Task 2: Time left of a child (Policies)

**Files:**
- Create: `server/modules/policies/Brushka.Policies.Contracts/Limits/IChildTimeLeft.cs`, `ChildUsage.cs`, `ChildTimeLeft.cs`; `server/modules/policies/Brushka.Policies.Application/Limits/ChildTimeLeftEvaluator.cs`
- Modify: `server/modules/policies/Brushka.Policies.Application/Bootstrap/PoliciesApplicationBootstrap.cs`
- Test: `tests/unit/Brushka.Policies.UnitTests/Limits/ChildTimeLeftEvaluatorTests.cs`

**Interfaces:**
- Consumes: `PolicyOfChild(familyId, childId)`, `ChildPolicy.Create`, `ChildPolicy.For(deviceId)`, `ChildPolicy.Shared`, `DailyLimitEngine.Evaluate(DailyLimitInput)`.
- Produces (namespace `Brushka.Policies.Contracts.Limits`):

```csharp
public interface IChildTimeLeft
{
    /// <summary>One entry per PC in usage, in the same order.</summary>
    Task<ChildTimeLeftResult> Evaluate(ChildUsage usage, CancellationToken cancellationToken);
}

/// <summary>Devices holds every PC of the child once, also one without usage today.</summary>
public sealed record ChildUsage(
    Guid FamilyId,
    Guid ChildId,
    DateTimeOffset Now,
    string TimeZoneId,
    IReadOnlyList<DeviceUsedSeconds> Devices
);

public sealed record DeviceUsedSeconds(Guid DeviceId, long Seconds);

public sealed record ChildTimeLeft(IReadOnlyList<DeviceTimeLeft> Devices);

/// <summary>SecondsLeft is null when no limit applies. NextChangeAt: when the answer changes also if nobody plays, in UTC.</summary>
public sealed record DeviceTimeLeft(Guid DeviceId, long? SecondsLeft, bool AllowedNow, DateTimeOffset NextChangeAt);

public sealed record UnknownFamilyTimeZoneError : IError;

public union ChildTimeLeftResult(ChildTimeLeft, UnknownFamilyTimeZoneError);
```

- [ ] **Step 1: Write failing unit tests** in `ChildTimeLeftEvaluatorTests`, with a substituted `IReadRepository<ChildPolicy>`, `TestLimits.EveryDay`, `now` = 2027-01-04T11:00:00Z, zone `Europe/Berlin`, PCs laptop and desktop. `NextChangeAt` is always 2027-01-04T23:00:00Z.

| Test | Policy (shared; laptop; desktop) | Used (laptop, desktop) | Seconds left, allowed (laptop; desktop) |
|---|---|---|---|
| `Evaluate_CountsAllPcsForSharedLimit_WhenOtherPcWasUsed` | 120; none; none | 5400, 0 | 1800, true; 1800, true |
| `Evaluate_ReturnsSmallerRemainder_WhenBothLimitsApply` | 120; 60; none | 600, 0 | 3000, true; 6600, true |
| `Evaluate_ReturnsZero_WhenLimitIsUsedUp` | none; 60; none | 4000, 0 | 0, false; null, true |
| `Evaluate_ReturnsNull_WhenChildHasNoPolicy` | no stored policy | 600, 0 | null, true; null, true |

  Further tests:
  - `Evaluate_EqualsEngine_WhenInputIsSame`: shared 120, laptop 60, used 600 and 1200; for each PC the result equals `DailyLimitEngine.Evaluate` called in the test with the same policy, usage of both PCs, and no grants (`SecondsLeft`, `AllowedNow`, `NextDayStart`).
  - `Evaluate_KeepsOrder_WhenSeveralPcsAreGiven`: desktop before laptop in, desktop before laptop out.
  - `Evaluate_ReturnsError_WhenTimeZoneIsUnknown`: zone `Mars/Base`, `result.Value.ShouldBeOfType<UnknownFamilyTimeZoneError>()`.
- [ ] **Step 2: Run** `dotnet test --project tests/unit/Brushka.Policies.UnitTests/Brushka.Policies.UnitTests.csproj`. Expected: build fails, the types are missing.
- [ ] **Step 3: Implement** `internal sealed class ChildTimeLeftEvaluator : IChildTimeLeft` with one policy read, and register it as scoped. Grants are an empty list.
- [ ] **Step 4: Run** the project again. Expected: pass.

### Task 3: Today's usage per PC (Usage domain)

**Files:**
- Create: `server/modules/usage/Brushka.Usage.Domain/Days/DeviceDayUsage.cs`
- Modify: `server/modules/usage/Brushka.Usage.Domain/Intervals/UsageInterval.cs`, `UsageIntake.cs`
- Test: `tests/unit/Brushka.Usage.UnitTests/Days/DeviceDayUsageTests.cs`

**Interfaces:**
- Consumes: `FamilyDay.Overlap`.
- Produces:

```csharp
// UsageInterval: moved from UsageIntake, which uses it from here.
public const long MaxDurationMilliseconds = 15 * TimeSpan.MillisecondsPerMinute;
internal static DateTimeOffset ToWholeMilliseconds(DateTimeOffset time); // was private

// Brushka.Usage.Domain.Days
public static class DeviceDayUsage
{
    /// <summary>One entry per PC of the accounts, ordered by ID, also for a PC without usage.</summary>
    public static IReadOnlyList<DeviceSeconds> Of(
        IReadOnlyList<CountedAccount> accounts,
        IReadOnlyList<UsageSpan> spans,
        FamilyDay day
    );
}
public sealed record CountedAccount(Guid AccountId, Guid DeviceId, DateTimeOffset? MappedSince);
public sealed record UsageSpan(Guid AccountId, DateTimeOffset StartedAt, long DurationMilliseconds);
public sealed record DeviceSeconds(Guid DeviceId, long Seconds);
```

- [ ] **Step 1: Write failing unit tests** in `DeviceDayUsageTests`. The day comes from `FamilyCalendar.Day` for 2027-01-04 in `Europe/Berlin`: start 2027-01-03T23:00:00Z, end 2027-01-04T23:00:00Z.
  - `Of_CountsOnlyPartOfDay_WhenIntervalCrossesMidnight`, two cases: start 22:58:00Z on 3 January, 300000 ms: 180 seconds; start 22:58:00Z on 4 January, 300000 ms: 120 seconds.
  - `Of_CountsNothing_WhenIntervalIsOfYesterday`: start 2027-01-03T20:00:00Z, 60000 ms: 0.
  - `Of_CountsWholeDay_WhenDayHas23Hours`: day 2027-03-28 (start 2027-03-27T23:00:00Z, end 2027-03-28T22:00:00Z), one interval of 60000 ms at 21:59:30Z: 30 seconds.
  - `Of_SumsAccounts_WhenPcHasTwoOfChild`: two accounts of one PC with 1600 ms each: one entry with 3 seconds (milliseconds are summed before rounding down).
  - `Of_ReturnsZero_WhenPcHasNoUsage`: entry with 0.
  - `Of_OrdersByDevice_WhenSeveralPcsAreGiven`.
  - `Of_LeavesOutSpan_WhenAccountIsNotGiven`: span of an unknown account changes nothing.
  - `Of_CountsFromMapping_WhenMappedSinceIsSet`: `mappedSince` 12:00:00.0005Z (5000 ticks after the full second); a span at 12:00:00.000Z counts, a span at 11:59:59.999Z does not.
  - `Of_CountsAll_WhenMappedSinceIsNull`.
- [ ] **Step 2: Run** `dotnet test --project tests/unit/Brushka.Usage.UnitTests/Brushka.Usage.UnitTests.csproj`. Expected: build fails, `DeviceDayUsage` is missing.
- [ ] **Step 3: Implement.** `mappedSince` goes through `UsageInterval.ToWholeMilliseconds` before the comparison `StartedAt >= mappedSince`.
- [ ] **Step 4: Run** the project again. Expected: pass, the tests of `UsageIntake` included.

### Task 4: Query and handler (Usage application)

**Files (under `server/modules/usage/Brushka.Usage.Application/`):**
- Create: `Status/GetChildStatus/GetChildStatusQuery.cs`, `GetChildStatusHandler.cs`, `UsageOfChildOnDay.cs`; `Status/Models/ChildStatusModel.cs`; a mapper where Mapperly fits
- Modify: `UsageAccessPolicies.cs` (`public const string ParentAccount = ParentPolicies.ParentAccount;`)
- Test: `tests/unit/Brushka.Usage.UnitTests/Status/GetChildStatusHandlerTests.cs`, `UsageOfChildOnDayTests.cs`

**Interfaces:**
- Consumes: `IChildProfiles.FindFamily`, `IFamilyTimeZones.Find`, `IMappedAccounts.ListOfChild` (Task 1), `IChildTimeLeft.Evaluate` (Task 2), `DeviceDayUsage.Of` (Task 3), `IReadRepository<UsageInterval>`, `TimeProvider`.
- Produces:

```csharp
public sealed record GetChildStatusQuery(Guid ChildId) : IQuery<GetChildStatusResult>;
public sealed record UnknownTimeZoneOfFamilyError : IError;
public union GetChildStatusResult(ChildStatusModel, NotFoundError, UnknownTimeZoneOfFamilyError);

public sealed record ChildStatusModel(DateOnly LocalDate, long UsedSeconds, IReadOnlyList<DeviceStatusModel> Devices);
public sealed record DeviceStatusModel(
    Guid DeviceId,
    long UsedSeconds,
    long? SecondsLeft,
    bool AllowedNow,
    DateTimeOffset NextChangeAt
)
{
    public bool IsUnlimited => SecondsLeft is null;
}

internal sealed class UsageOfChildOnDay : Specification<UsageInterval, UsageSpan> // (Guid familyId, Guid childId, FamilyDay day)
```

- [ ] **Step 1: Write failing tests** for the specification: `IsSatisfiedBy_MatchesIntervalsThatTouchDay_WhenIntervalsDiffer`. Matches: start one millisecond after `day.Start` minus 15 minutes, and one millisecond before `day.End`. No match: start exactly 15 minutes before `day.Start`, start at `day.End`, another child, another family. Extend `TestIntervals.Of` with an optional start instead of writing a second builder.
- [ ] **Step 2: Write failing handler tests** (substitutes, `FakeTimeProvider` at 2027-01-04T11:00:00Z, `FakeLogger`):
  - `Handle_ReturnsStatus_WhenChildHasTwoPcs`: used 5400 s on the laptop in several spans, `IChildTimeLeft` returns 1800 for both; `LocalDate` 2027-01-04, `UsedSeconds` 5400, two devices with 5400 and 0 used, `IsUnlimited` false.
  - `Handle_PassesNowAndUsageOfAllPcs_WhenStatusIsEvaluated`: `Evaluate` received once with family ID, child ID, the clock's now, `Europe/Berlin`, and the seconds of both PCs.
  - `Handle_ReturnsUnlimited_WhenNoLimitApplies`: `SecondsLeft` null gives `IsUnlimited` true.
  - `Handle_ReturnsLimited_WhenTimeIsUsedUp`: `SecondsLeft` 0 gives `IsUnlimited` false and `AllowedNow` false.
  - `Handle_ReturnsNoDevices_WhenChildHasNoPc`: empty list, `UsedSeconds` 0.
  - `Handle_ReturnsNotFound_WhenChildIsUnknown` and `Handle_ReturnsNotFound_WhenTimeZoneIsMissing`.
  - `Handle_ReturnsErrorAndLogsFamily_WhenTimeZoneIsUnknown`: zone `Mars/Base`; `UnknownTimeZoneOfFamilyError`; exactly one log record, level Error, containing the family ID.
  - `Handle_ReturnsErrorAndLogsFamily_WhenPoliciesDoesNotKnowTimeZone`: `Evaluate` returns `UnknownFamilyTimeZoneError`; same assertions.
- [ ] **Step 3: Run** the unit project. Expected: build fails, the types are missing.
- [ ] **Step 4: Implement** in the order family, time zone, day, accounts, intervals, evaluation. `UsedSeconds` of the child is the sum of the rounded seconds of its PCs. Read `now` once.
- [ ] **Step 5: Run** the unit project. Expected: pass.

### Task 5: Endpoint

**Files:**
- Create: `shared/contracts/Brushka.Shared.Contracts/Usage/ChildStatusResponse.cs`; `server/modules/usage/Brushka.Usage.Api/Status/ChildStatusEndpoints.cs`, `ChildStatusResponseMapper.cs`; `bruno/Policies/get-status.yml` (seq 3, modeled on `get-policy.yml` without the script)
- Modify: `server/modules/usage/Brushka.Usage.Api/Bootstrap/UsageModuleBootstrap.cs`, `server/host/openapi/brushka-api-v1.json` (regenerated by the host build)
- Test: `tests/integration/Brushka.Host.IntegrationTests/Usage/ChildStatusTests.cs`

**Interfaces:**
- Consumes: `GetChildStatusQuery` and its result (Task 4).
- Produces:

```csharp
// Namespace Brushka.Shared.Contracts.Usage
public sealed record ChildStatusResponse(
    DateOnly LocalDate,
    long UsedSeconds,
    IReadOnlyList<DeviceStatusResponse> Devices
);

/// <summary>SecondsLeft is null exactly when IsUnlimited is true. NextChangeAt: when the answer changes also if nobody plays.</summary>
public sealed record DeviceStatusResponse(
    Guid DeviceId,
    long UsedSeconds,
    bool IsUnlimited,
    long? SecondsLeft,
    bool AllowedNow,
    DateTimeOffset NextChangeAt
);
```

- [ ] **Step 1: Write failing integration tests** in `ChildStatusTests` (host setup as in `SyncTests`, children from `PolicyApi.CreateChild`, PCs from `SyncApi.CreatePc`, usage through `SyncApi.Sync`). An interval of "today" starts at `FamilyCalendar.Day(UtcNow, "Europe/Berlin").Start` and lasts at most 5 minutes: the server accepts it at any time of day, so the tests do not depend on the hour.
  - `GetStatus_ReturnsTimeLeft_WhenOnePcWasUsed`: laptop with 90000 ms today, desktop (another SID) without usage, policy shared 120, laptop 60, desktop unlimited. Compare the JSON body: `usedSeconds` 90; laptop `usedSeconds` 90, `isUnlimited` false, `secondsLeft` 3510, `allowedNow` true; desktop 0, false, 7110, true; `localDate` and `nextChangeAt` from the family day; devices ordered by ID.
  - `GetStatus_ReturnsUnlimited_WhenChildHasNoPolicy`: `isUnlimited` true and `secondsLeft` present as JSON null. Called with an Admin from `CrossFamily.CreateMemberParent`.
  - `GetStatus_CountsNothing_WhenAccountIsMappedToSiblingAndBack`: sync one interval, map to a sibling and back with `AccountApi.MapRequest`; `usedSeconds` 0 on the PC and for the child.
  - `GetStatus_ReturnsServerError_WhenTimeZoneIsUnknown`: set `families.families.time_zone` of the family to `Mars/Base` with SQL; `500` with a problem body, and one Error log of the handler's category with the family ID.
  - Access, as in `GetPolicyTests` (the unknown child is a unit test in Task 4): `..._ReturnsNotFound_WhenParentIsOfOtherFamily` (`AssertNotFoundForOtherFamilyParent`), `..._ReturnsUnauthorized_WhenCallerIsDevice`, `..._ReturnsUnauthorized_WhenNoToken`, `..._ReturnsForbidden_WhenParentHasNoAccount`.
- [ ] **Step 2: Run** the fixture. Expected: build fails, `ChildStatusResponse` or the route is missing.
- [ ] **Step 3: Implement** `GET /children/{childId:guid}/status` with `RequireAuthorization(UsageAccessPolicies.ParentAccount)`, tag `Children`, `ProducesAuthErrors()`, `Produces(404)`, and `ProducesProblem(500)`. Return type `Results<Ok<ChildStatusResponse>, NotFound, ProblemHttpResult>`; `UnknownTimeZoneOfFamilyError` becomes `TypedResults.Problem(statusCode: 500)`.
- [ ] **Step 4: Run** the fixture, then `dotnet build server.slnf`, and check that the diff of the OpenAPI document only adds the endpoint and its two schemas.
- [ ] **Step 5: Write the Bruno request** and its `docs` text: what it returns, that `secondsLeft` is null only with `isUnlimited: true`, `404` for an unknown or foreign child.

### Task 6: E2e scenarios

**Files:**
- Create: `docs/operations/test-scenarios/e2e/server/child-status.md`, `tests/e2e/Brushka.Server.E2ETests/Scenarios/ChildStatusTests.cs`, `Scenarios/SyncSteps.cs`, `Api/Models/ChildStatusResponse.cs`
- Modify: `Api/ApiPaths.cs` (`ChildStatus(Guid childId)`), `Scenarios/SyncTests.cs`, `Scenarios/FamilyApiTest.cs`, `docs/operations/test-scenarios/e2e/server/sync.md`, `.agents/rules/tests.md`

**Interfaces:**
- Produces: `SyncSteps.Interval(startedAt)`, `SyncSteps.Sync(paired, cancellationToken, intervals)`, `SyncSteps.ReadMappedSince(paired, cancellationToken)`; `FamilyApiTest.NewMappedPc(cancellationToken)` and `LimitChild(MappedPc pc, cancellationToken)` as protected members, with the record `MappedPc`. All move out of `SyncTests`; only `LimitChild` changes.

- [ ] **Step 1: Move the helpers** and build `linux.slnf`. Fix `LimitChild` on the way: it sends an empty `devices` list for a child with a linked PC, which `SavePolicyHandler.AreSameDevices` refuses, so `SRV_SYN_01` cannot pass as it is (read from the code, not run). Send `Body(120, (pc.Paired.DeviceId, 1440))`: the shared limit stays the smaller one. Name the fix in the PR. Expected: no warnings; `SyncTests` holds only its tests and `AssertOnlyAccount`.
- [ ] **Step 2: Write the scenarios** in the catalog format, with the preconditions of `sync.md`:
  - `SRV-CST-01` The parent sees the usage and the time left: shared limit 120 and limit of the PC 1440 for every weekday, the PC uploads one interval of 1000 ms; the parent gets `200`, `usedSeconds: 1`, one device with `usedSeconds: 1`, `isUnlimited: false`, `secondsLeft: 7199`, `allowedNow: true`.
  - `SRV-CST-02` A repeated upload counts once: no limit; the same interval twice; `usedSeconds: 1`, `isUnlimited: true`, `secondsLeft: null`.

  A run in which the family's midnight falls between the upload and the read can fail; say so in the preconditions of the file.
- [ ] **Step 3: Automate them** as `SRV_CST_01_GetStatus_ReturnsTimeLeft_WhenUsageIsUploaded` and `SRV_CST_02_GetStatus_CountsOnce_WhenUploadIsRepeated`, and name the tests in `Status`.
- [ ] **Step 4: Fix the observation of `SRV-SYN-02`**: the count is checked by `SRV-CST-02`.
- [ ] **Step 5: Run** `ChildStatusTests` and `SyncTests` against the dev stack as described in `docs/operations/server-development.md`, section on server e2e tests. Expected: pass. If the stack cannot run on this PC, say so in the PR instead of claiming it.
- [ ] **Step 6: Update `.agents/rules/tests.md`**: `SyncSteps`, the new members of `FamilyApiTest`, the start parameter of `TestIntervals.Of`.

### Task 7: Documentation and backlog

**Files:**
- Modify: `docs/architecture/decisions/0027-device-and-shared-daily-limits.md`, `docs/architecture/overview.md`, `docs/backlog/README.md`, `docs/backlog/epics/E04-devices.md`, `E05-policies.md`, `E09-web-panel.md`

- [ ] **Step 1: ADR-0027**, section "Update 2026-12-28: child status": Usage sums today's usage per PC and Policies evaluates it, so a new rule is added only in Policies; the table of approaches A to C from the spec; what counts as today's usage (current mapping, unlinked PCs not at all); known limit: until PCs get the totals of other PCs, the server can show less time than a PC gives.
- [ ] **Step 2: `overview.md`**, section 7, after the paragraph on device and shared limits: one or two sentences on `GET /api/v1/children/{childId}/status` with a link to ADR-0027.
- [ ] **Step 3: `E05-policies.md`.** E05-F02-S02: status `Done`; criteria name `localDate` and `usedSeconds` for the child, and `usedSeconds`, `isUnlimited`, `secondsLeft`, `allowedNow`, `nextChangeAt` for each PC; the shared limit counts all PCs; note on the known limit. Below the feature table, notes: E05-F04 needs a test that PC and server give the same result for a child with two PCs; E05-F03, E05-F05, and E05-F07 add their rule in the Policies evaluation (`IChildTimeLeft`), not in Usage.
- [ ] **Step 4: `E04-devices.md`**, new story after E04-F02-S02:

```
### E04-F03-S01 Store the last sync time of a PC
Milestone: M1 | Status: Todo | Depends on: E06-F06-S01

The panel shows how old the numbers of a PC are. A PC that is off or offline sends nothing, so its usage and time left are those of its last sync.

Acceptance criteria:
- Every successful `POST /api/v1/devices/me/sync` stores the server time as the last sync time of the PC, also without intervals (test).
- `GET /api/v1/families/{familyId}/devices` returns it for each PC, null before the first sync (test).
- [Security and privacy](../../architecture/security-and-privacy.md) section 7 names the stored time.

Notes: owner decision of 2026-12-28. Online state, renaming, and the current active child stay in later stories of E04-F03. The end of the last usage interval is no substitute: it does not tell "did not play" from "no connection".
```

- [ ] **Step 5: `docs/backlog/README.md`**: E04-F03-S01 in the M1 server track after E05-F02-S02; "60 stories" becomes "61 stories".
- [ ] **Step 6: `E09-web-panel.md`**: E09-F06-S02 and E09-F03-S01 also depend on E04-F03-S01. Note in E09-F03-S01: show when each PC synced last, because the numbers are from then; "unlimited" comes from `isUnlimited`; show several PCs with the child's total `usedSeconds`.

### Task 8: Final checks

- [ ] Run `dotnet csharpier check .`, `dotnet build linux.slnf`, `dotnet test --solution server.slnf`, the architecture tests, and the inspection gate `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: no warnings, no failures.
- [ ] Review every added comment line (`git diff origin/main`) against `.agents/rules/csharp-style.md`, Comments.
