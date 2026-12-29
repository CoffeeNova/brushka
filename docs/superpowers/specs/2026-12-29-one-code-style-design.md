# One code style across the four parts of the product: design

Story: E01-F01-S14
Communication: comm/e01-f01-s14

The channel is local (`story-comm.sh init --local`): the developer works in this clone or one of its worktrees.

## Intent

The server, the Windows client, the panel host, and the panel should read as if one person wrote them. The rules left a few names and shapes open, so the code drifted. This story writes the choices into the rules and applies them once.

- Goal: the rules answer these questions for new code, and the API clients of the Windows client and the panel use the same words before more callers exist.
- Non-goals: new architecture tests, shared libraries, startup code, options validation, moving files, where a union is declared.
- Anti-goal: a bug. Nothing here is worth a change in behavior.

## Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| All four parts of the original story, with architecture tests | Most uniform, but it reorders startup code with few tests on the order and adds tests that cost more than the drift they prevent | Rejected by the owner on 2026-12-29 |
| Rules, one cleanup, and the API client names, in one pull request without a change in behavior | Later drift is found only in review | Chosen by the owner |
| Cancel the story | No cost now, but the client renames grow with each new caller | Rejected by the owner |

## Conventions

These go into `.agents/rules/csharp-style.md`, next to the existing rules on the same topic.

| Convention | Section |
|---|---|
| A `TimeProvider` field is `_time`, a `DbContext` field `_context`, an `IServiceScopeFactory` field `_scopes`. The constructor parameter has the same name without the underscore | Naming |
| A constructor that assigns a field has a block body | Types and members |
| Member order: constants, `static readonly` fields, instance fields, constructors, and so on. `MemberOrderViolations` does not check the order of the two kinds of fields; review does | Types and members |
| A log message ends with a period, except when a stack trace is its last value | Logging |
| Error records of the Windows client do not implement `IError`, because it references no server project | Expected errors are values |

Clarifications (designer's calls):

- Subclasses such as `FakeTimeProvider` follow the `TimeProvider` rule, in tests too. `IUnbiasedClock`, `IUptimeClock`, and `IServiceClock` are other types and keep their names.
- An expression-bodied constructor that assigns only a property stays (`ControlledAccount`, `ClockState`, `TestIssuer`, `ScopedItem`, `FakeMachineUser`, `UnitOfWorkTests.Second`).
- The architecture test code does not change. Its tests stay green.

## Violations to fix

Found by a text scan on commit `1ccb6177`. The developer repeats the scan, because it can have missed unusual forms.

- `TimeProvider` fields: 17 in production (`_clock` in Devices and Usage; `_timeProvider` in `AuditInterceptor`, `OutboxStore`, `OutboxRetryJob`, `EmailSenderWorker`, and `ServerReachability`), 7 in tests.
- `DbContext` fields named `_database`: `AdvisoryUsageLock`, `ExpiredPairingsCleanupJob`, `AdvisoryDeviceAccountsLock`, `RemovedAccountsCleanupJob`.
- `IServiceScopeFactory` fields named `_scopeFactory`: `OutboxDelivery`, `IntegrationEventDispatcher`, and `TestItemCreatedHandler` in tests.
- Expression-bodied constructors that assign a field: 7 in production (`SingleInstanceLock`, `FamilyMemberships`, `UnitOfWork`, `EfRepository`, and `LocalDatabaseMigration` of the Windows client, `DataRootProtection`, `FamilyScopeMiddleware`), 4 in tests (`ParentDatabase`, `UserInfoHandler`, `ProviderHandler`, `ThrowingBackgroundService`).
- Log messages without a final period: 14 (`LoggingBehavior` twice, both `UnhandledExceptionHandler`, `MigrateCommand` twice, `CleanupCommand` "Running cleanup", `ProviderTokenClient` five times, `SessionTokenStore`, `SignInEvents`). The four messages that end with `{ExceptionStackTrace}` stay.
- `static readonly` after an instance field: `SessionTracker`, `LocalDatabaseMigration`, `ServerReachability`, and 4 test files (`StartPairingHandlerTests`, `ProviderTokenClientTests`, `SessionEndTests`, `SessionTokenStoreTests`). Before moving a field, check that no initializer reads another field that would then come later.

## Renames

| Where | Old | New |
|---|---|---|
| Panel `Api` | `ApiAnswer<T>` | `ApiResponse<T>` |
| Panel `Api` | `ApiContent<T>` | `ApiReplied<T>` |
| Windows `Http` | `ApiUnavailable` | `ApiUnavailableError` |
| Windows `Server` | `ServerUnreachable` | `ServerUnreachableError` |
| Windows `Security` | `RedirectionGuardUnavailable` | `RedirectionGuardUnavailableError` |
| Agent `Connection` | `ServiceUnavailable` | `ServiceUnavailableError` |
| Usage | `UnknownTimeZoneOfFamilyError` | `UnknownFamilyTimeZoneError` |

- `ApiAnswer.cs` becomes `ApiResponse.cs`. The reason enums `ApiUnavailableReason` and `ServerUnreachableReason` keep their names: they are not failures in a union.
- `ServiceUnavailable` of the panel's `SessionStatus` stays. It is a state, not a failure in a union.
- The agent's failure was not in the original story. The rule covers it, so it is renamed with the others.
- Usage and Policies then have an error with the same name. They cannot share one, because `Usage.Api` must not reference `Policies.Contracts` (ADR-0014). `GetChildStatusHandler` names the Policies error through a `using` alias, since the Usage type in its own namespace would win otherwise.
- `ApiReplied` of the Windows client becomes `ApiReplied(HttpStatusCode StatusCode)`, and `IsSuccess` stays. `ServerReachability` converts the status to `int`, so `ServerReachable`, `ServerUnreachableError`, and the log records keep a number.
- Documents that name the old types: ADR-0029 (decision 1) and the example in `.agents/rules/csharp.md`. ADR-0032 names none of them. ADR-0013 lists the parts whose errors do not implement `IError`; add the Windows client.

## Acceptance criteria and tests

No behavior changes, so the existing tests are the proof. They change only in names, except for the type of the status in `ApiReplied`.

| Criterion | Proof | Level |
|---|---|---|
| Behavior is unchanged | All existing tests pass with only names edited | Unit and integration |
| The logged status stays a number | `ServerReachabilityCheckTests` asserts that the `StatusCode` value of the record is the text of a number. Add the assertion for the reachable and the unreachable record if it is missing, first, on the old code | Integration project, no Docker |
| `ApiReplied` carries the status of the answer | The cases of `ApiClientTests` of the Windows client. Their expected number becomes the `HttpStatusCode` of the same value, because the type changed | Integration project, no Docker |
| A family with an unknown time zone still gives the same error | `GetChildStatusHandlerTests`, both cases | Unit |
| No migration and no contract change | Existing pending-model tests; `git diff` shows no change of `brushka-api-v1.json` | Existing |
| The conventions hold | The text scans of the plan return nothing. The result goes into the pull request | Scan, not a test |

## Constraints

- One pull request. Renames of types, renames of fields, moved fields and constructor bodies, and log messages have their own commits.
- The whole solution passes the definition of done on Windows, because all parts change.
- No new dependency, data about children, or hosting cost. No new ADR; ADR-0013 and ADR-0029 get the edits above, and ADR-0014 (Enforcement) says that the member order test does not check the order of the two kinds of fields.

## Left to the developer

The order of the work inside a commit and the exact wording of the rules.
