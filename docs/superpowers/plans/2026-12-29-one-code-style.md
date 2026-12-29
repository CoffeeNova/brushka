# One code style across the four parts of the product: implementation plan

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:executing-plans (recommended) or superpowers:subagent-driven-development to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Story: E01-F01-S14
Communication: branch `comm/e01-f01-s14` (local, never pushed), file `communication.md`, script `.agents/scripts/story-comm.sh`

**Goal:** the style rules answer the open questions, and the code follows them once, without a change in behavior.

**Architecture:** rules first, then one kind of mechanical change per task. No new types, no new architecture tests, no change in startup code.

**Tech Stack:** C# 15, .NET 11, NUnit, Shouldly, CSharpier.

**Spec:** `docs/superpowers/specs/2026-12-29-one-code-style-design.md`

## Global Constraints

- Existing tests change only in names, never in what they expect. The one exception is the type of the status in `ApiReplied` (Task 5).
- Not changed: configuration keys and defaults, log levels and placeholder names, operation names, the order of service registrations and middleware, `brushka-api-v1.json`, the agent channel messages, the database models.
- The architecture test code in `src/tests/fitness/` does not change.
- Do not touch code next to a violation, even if it looks improvable.
- Each task is one kind of change with its own commit, so that a reviewer can read them apart.
- Run `dotnet` commands from `src/`. Format changed files with CSharpier: shorter or longer names can rewrap lines.
- Rename types and fields with the IDE or a word-boundary replacement limited to the listed files, and read the diff.

## Review Focus

- A status that has no name in `HttpStatusCode` (199, 299) still counts as before: covered by the cases of `ServerReachabilityTests`, kept in Task 5.
- The unreachable record logs the status as a number, not as `ServiceUnavailable`: new assertion in Task 5.
- `UnknownFamilyTimeZoneError` in `GetChildStatusHandler` means the Policies type in the `switch` and the Usage type in the result: both cases of `GetChildStatusHandlerTests`, Task 7.
- A moved `static readonly` field reads another field that is not set yet: none of the listed initializers reads a field. Check it again in the diff (Task 3).
- A tool that searches the log text for an exact line end: the tests search by substring, and nothing in `deploy/` or `docs/` reads these messages.

---

### Task 1: Rules and decision records

**Files:**
- Modify: `.agents/rules/csharp-style.md`, `docs/architecture/decisions/0013-expected-errors-as-unions.md`, `docs/architecture/decisions/0014-clean-architecture-modules.md`

- [ ] **Step 1:** In `csharp-style.md`, section "Expected errors are values", add the Windows client to the exception for `IError` (line 16): its error records do not implement `IError` either, because it references no server project (ADR-0014, Windows client).
- [ ] **Step 2:** Section "Types and members": the bullet on services gets "A constructor that assigns a field has a block body, never `=>`." The member order becomes: constants, `static readonly` fields, instance fields, constructors, public members, private members, nested types. The bullet on `MemberOrderViolations` says that the test does not check the order of the two kinds of fields, so review does.
- [ ] **Step 3:** Section "Naming": a `TimeProvider` field (subclasses such as `FakeTimeProvider` too) is `_time`, a `DbContext` field `_context`, an `IServiceScopeFactory` field `_scopes`. The constructor parameter has the same name without the underscore.
- [ ] **Step 4:** Section "Logging": a message ends with a period, except when a stack trace is its last value.
- [ ] **Step 5:** In ADR-0013, Decision, add the error records of the Windows client to the ones that do not implement `IError`, with the same reason.
- [ ] **Step 6:** In ADR-0014, Enforcement, the bullet on `MemberOrderViolations` says that the test does not check the order of `static readonly` and instance fields, and that review does. The test itself does not change.
- [ ] **Step 7:** Check: no em-dash, no hard-wrapped paragraph, and no other rule or ADR contradicts the new text (`git grep -n "static readonly" -- .agents docs/architecture`).

### Task 2: Field names

**Files:** every file that these commands list, and its uses in the same class.

- [ ] **Step 1: List the violations** (from `src/`). Expected: 24, 4, and 3 lines.

```
git grep -nP '\b\w*TimeProvider\??\s+_(?!time\b)\w+' -- '*.cs'
git grep -nP '\b(\w*DbContext|TContext)\??\s+_(?!context\b)\w+' -- '*.cs'
git grep -nP 'IServiceScopeFactory\??\s+_(?!scopes\b)\w+' -- '*.cs'
```

- [ ] **Step 2: Rename** the fields to `_time`, `_context`, and `_scopes`, and the constructor parameter that sets each one to `time`, `context`, and `scopes`. When a method of the class already has a local with that name, rename nothing else and ask on the channel only if it does not compile. The parameter `clock` of static test helpers (`PanelTestHost.Start(clock: ...)`, `PairingTestHost`) stays.
- [ ] **Step 3: Verify.** The three commands return nothing. `dotnet build Brushka.slnx` succeeds without warnings. These pass: `Brushka.Devices.UnitTests`, `Brushka.Usage.UnitTests`, `Brushka.Notifications.UnitTests`, `Brushka.BuildingBlocks.UnitTests`, `Brushka.BuildingBlocks.IntegrationTests`.

### Task 3: Constructor bodies and field order

**Files:**
- Constructors: `FamilyScopeMiddleware.cs`, `FamilyMemberships.cs`; in `src/windows/`: `DataRootProtection.cs`, `EfRepository.cs`, `LocalDatabaseMigration.cs`, `UnitOfWork.cs`, `SingleInstanceLock.cs`; in tests: `ParentDatabase.cs`, `OidcUserInfoClientTests.cs` (`UserInfoHandler`), `TestIssuer.cs` (`ProviderHandler`), `ServiceRunnerTests.cs` (`ThrowingBackgroundService`)
- Field order: `SessionTracker.cs`, `LocalDatabaseMigration.cs`, `ServerReachability.cs`; in tests: `StartPairingHandlerTests.cs`, `ProviderTokenClientTests.cs`, `SessionEndTests.cs`, `SessionTokenStoreTests.cs`

- [ ] **Step 1: List the constructors.** Expected: 11 lines, the files above.

```
git grep -nP '^\s*(public|private|internal|protected)\s+\w+\([^)]*\)\s*=>\s*_' -- '*.cs'
```

- [ ] **Step 2:** Give each of them a block body. Constructors that assign only a property stay.
- [ ] **Step 3:** In the seven files, move the `static readonly` fields, with their comments, directly after the constants and before the first instance field. Separate the two groups with an empty line. Change nothing inside the declarations.
- [ ] **Step 4: Verify.** The command returns nothing. The build succeeds. `Brushka.ArchitectureTests`, `Brushka.Windows.UnitTests`, `Brushka.Windows.IntegrationTests`, `Brushka.Web.Host.UnitTests`, and `Brushka.Devices.UnitTests` pass.

### Task 4: Final period of log messages

**Files:**
- `LoggingBehavior.cs` (2), `ErrorHandling/UnhandledExceptionHandler.cs` of `Brushka.Host` and of `Brushka.Web.Host`, `MigrateCommand.cs` (2), `CleanupCommand.cs` (only "Running cleanup {JobName}"), `ProviderTokenClient.cs` (5), `SessionTokenStore.cs`, `SignInEvents.cs`

- [ ] **Step 1:** Add the period at the end of these 14 templates. Change nothing else in them. The four templates that end with `{ExceptionStackTrace}` stay.
- [ ] **Step 2: Verify.** This multiline search returns only those four:

```
rg -nUP 'Log(Trace|Debug|Information|Warning|Error|Critical)\((?:[^"();]|\([^)]*\))*?"[^"]*[^."]"\s*[,)]' -g '*.cs' .
```

It reads only the first string of a call, so also look through the calls whose template is joined from several strings. `Brushka.BuildingBlocks.UnitTests`, `Brushka.Web.Host.UnitTests`, and `Brushka.Host.IntegrationTests` pass without an edit.

### Task 5: Windows client and agent

**Files:**
- Modify: `Http/IApiClient.cs`, `Http/ApiClient.cs`, `Server/ServerReachability.cs`, `Security/RedirectionGuard.cs` (`Brushka.Windows.Infrastructure`); `Server/IServerReachability.cs`, `Security/IRedirectionGuard.cs` (`.Application`); `Hosting/ServerReachabilityCheck.cs`, `Hosting/StartupReport.cs` (`.Service`); `Connection/IPipeConnector.cs`, `Connection/PipeConnector.cs`, and users of `ServiceUnavailable` (`.Agent`)
- Modify: `docs/architecture/decisions/0029-windows-client-server-connection.md`, `.agents/rules/csharp.md`
- Test: `ServerReachabilityCheckTests.cs`, `ServerReachabilityTests.cs`, `ApiClientTests.cs`, `StartupReportTests.cs`, `PipeConnectorTests.cs`, `LinkFixture.cs`, `ServiceLinkTests.cs`

**Interfaces, after the task:**

```csharp
internal sealed record ApiReplied(HttpStatusCode StatusCode); // IsSuccess stays: 200 to 299
internal sealed record ApiUnavailableError(ApiUnavailableReason Reason);
internal union ApiResponse(ApiReplied, ApiUnavailableError);
public sealed record ServerUnreachableError(ServerUnreachableReason Reason, int? StatusCode);
public union ServerReachabilityResult(ServerReachable, ServerUnreachableError);
public sealed record RedirectionGuardUnavailableError(int Win32Error);
public union RedirectionGuardResult(RedirectionGuardEnabled, RedirectionGuardUnavailableError);
internal sealed record ServiceUnavailableError; // agent
internal union ConnectResult(ServiceConnected, ServiceUnavailableError);
```

- [ ] **Step 1: Pin the logged number on the old code.** Add to `ServerReachabilityCheckTests`: `ExecuteAsync_LogsStatusAsNumber_WhenServerAnswersWithUnexpectedStatus`. The substitute returns `new ServerUnreachable(ServerUnreachableReason.UnexpectedStatus, 503)`; assert that the single record has `StatusCode` with the value `"503"`. The reachable record already has this assertion (`"200"`). Run it: it passes before any rename.
- [ ] **Step 2: Rename** the four types. The enums `ApiUnavailableReason` and `ServerUnreachableReason` keep their names.
- [ ] **Step 3: Change `ApiReplied`** to carry `HttpStatusCode`. `ApiClient` passes `response.StatusCode` without a cast. `ServerReachability` casts to `int` for `ServerReachable` and `ServerUnreachableError`, which keep a number.
- [ ] **Step 4: Adapt the tests.** `ApiClientTests.Send_ReturnsReplied_WhenServerAnswers` keeps both cases; its second argument becomes unnecessary, so it asserts `new ApiReplied(statusCode)`. `ServerReachabilityTests` keeps its `int` cases (199, 200, 299, 302, 503) and builds `new ApiReplied((HttpStatusCode)statusCode)`. All expected results stay numbers.
- [ ] **Step 5: Documents.** Use the new names in ADR-0029, decision 1, and in the `Action` example of `csharp.md` (`ServerUnreachableError unreachable`).
- [ ] **Step 6: Verify.** `git grep -nE '\b(ApiUnavailable|ServerUnreachable|RedirectionGuardUnavailable)\b' -- src docs/architecture .agents` returns nothing. `\bServiceUnavailable\b` remains only as `HttpStatusCode.ServiceUnavailable` and in the panel's session status. `dotnet test --solution windows.slnf` passes.

### Task 6: Panel

**Files:**
- Rename: `src/web/panel/Brushka.Web.Panel/Api/ApiAnswer.cs` to `ApiResponse.cs`
- Modify: `Api/ApiClient.cs`, `Api/IApiClient.cs`, `CurrentFamily/ParentFamily.cs`, `Session/SessionStarter.cs`
- Test: `Api/ApiClientTests.cs`, `CurrentFamily/ParentFamilyTests.cs`, `Session/SessionStarterTests.cs`

**Interfaces, after the task:**

```csharp
internal union ApiResponse<T>(ApiReplied<T>, SessionLostError, ServiceUnavailableError, RequestRefusedError);
internal sealed record ApiReplied<T>(T Value); // ETag stays
Task<ApiResponse<NoContent>> Send(ApiRequest request, CancellationToken cancellationToken);
Task<ApiResponse<T>> Send<T>(ApiRequest request, CancellationToken cancellationToken);
```

- [ ] **Step 1: Rename** `ApiAnswer<T>` and `ApiContent<T>`. The property `ApiRequest.Content`, `NoContent`, the errors, and `ServiceUnavailable` of `SessionStatus` stay.
- [ ] **Step 2: Verify.** `git grep -nE '\bApiAnswer\b|\bApiContent<' -- src` returns nothing. `dotnet test --solution web.slnf` passes with only names edited.

### Task 7: The time zone error of Usage

**Files:**
- Modify: `GetChildStatusQuery.cs`, `GetChildStatusHandler.cs` (`Brushka.Usage.Application/Status/GetChildStatus/`), `Brushka.Usage.Api/Status/ChildStatusEndpoints.cs`
- Test: `Brushka.Usage.UnitTests/Status/GetChildStatusHandlerTests.cs`

- [ ] **Step 1: Rename** `UnknownTimeZoneOfFamilyError` to `UnknownFamilyTimeZoneError` in Usage.
- [ ] **Step 2:** `GetChildStatusHandler` and `GetChildStatusHandlerTests` use both types. Name the Policies one through an alias, and use it in the `switch` arm on `ChildTimeLeftResult` and in the substitute's `Returns`:

```csharp
using PoliciesTimeZoneError = Brushka.Policies.Contracts.Limits.UnknownFamilyTimeZoneError;
```

The handler sees the Usage type without an alias, because it is in its own namespace. The test file imports both namespaces, so there the plain name is ambiguous (CS0104). It gets a second alias for `ShouldBeOfType`:

```csharp
using UsageTimeZoneError = Brushka.Usage.Application.Status.GetChildStatus.UnknownFamilyTimeZoneError;
```

- [ ] **Step 3: Verify.** `git grep -n UnknownTimeZoneOfFamilyError -- src` returns nothing. `Brushka.Usage.UnitTests` passes, and its two time zone cases assert the Usage type. `Brushka.ArchitectureTests` passes (`Usage.Api` references no Policies type).

### Task 8: Definition of done

- [ ] **Step 1:** Run every scan of Tasks 2 to 7 again and keep the results for the pull request.
- [ ] **Step 2:** From `src/`, on Windows with Docker: `dotnet csharpier check .`, `dotnet build Brushka.slnx`, `dotnet test --solution linux.slnf`, `dotnet test --solution windows.slnf`, and the inspection gate `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. All pass without warnings.
- [ ] **Step 3:** `git diff origin/main --stat` shows no change of `brushka-api-v1.json`, `appsettings*.json`, `launchSettings.json`, `Data/Migrations/`, or `src/tests/fitness/`.
- [ ] **Step 4:** Set the story to `Done` in `docs/backlog/epics/E01-platform.md`. In `docs/backlog/README.md` the "Next" line then names only E09-F11-S03.
