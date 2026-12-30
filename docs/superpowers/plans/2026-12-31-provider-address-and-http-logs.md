# Provider Address and HTTP Logs Implementation Plan

Story: E09-F11-S03
Communication: branch `comm/e09-f11-s03` (local to this clone, never pushed), file `communication.md`, script `.agents/scripts/story-comm.sh`

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** The panel host refuses the same identity provider addresses as the API and logs its calls to the provider the same way as the API.

**Architecture:** One more check in `OidcOptionsValidator`. A new `ProviderHttpLogger` in the folder `Provider` replaces the default logging of the named client `identity-provider`; it repeats the server's `ApiHttpLogger`, because the host references no server project.

**Tech Stack:** .NET 11, `Microsoft.Extensions.Http` (`IHttpClientLogger`), NUnit, Shouldly, `Microsoft.Extensions.Diagnostics.Testing`.

**Spec:** `docs/superpowers/specs/2026-12-31-provider-address-and-http-logs-design.md`

## Global Constraints

- Read `.agents/rules/csharp.md`, `csharp-style.md`, `web.md`, and `tests.md` before code.
- Run `dotnet` from `src/`. English only, no em-dashes, no hard-wrapped Markdown. Nothing outside `docs/superpowers/` mentions the spec or this plan.
- No new package. The panel host references no server project. No change in `src/server/`.
- Never logged: query, fragment, user information, headers, bodies.
- Paths below: `HOST` = `src/web/host/Brushka.Web.Host`, `UNIT` = `src/tests/unit/Brushka.Web.Host.UnitTests`, `INT` = `src/tests/integration/Brushka.Web.Host.IntegrationTests`.
- Test commands: `dotnet test --project tests/unit/Brushka.Web.Host.UnitTests/Brushka.Web.Host.UnitTests.csproj` and `dotnet test --project tests/integration/Brushka.Web.Host.IntegrationTests/Brushka.Web.Host.IntegrationTests.csproj`, with `--filter "FullyQualifiedName~<Class>"` for one class.

## Review Focus

1. The refused authority holds a password as user information: the startup error must not print it (Task 1).
2. An authority with a path, as some providers use, must still start the host (Task 1).
3. The provider's address has a query: the log shows only the path (Task 2).
4. The provider cannot be reached at all: one warning with the exception and no status (Task 2).
5. A status of exactly 400, the provider's answer to an old refresh token, is a warning, and 399 is not (Task 2).

---

### Task 1: Stricter `Oidc:Authority`

**Files:**
- Modify: `HOST/Configuration/OidcOptionsValidator.cs` (`CheckAuthority`), `docs/operations/server-development.md` (row `Oidc__Authority`)
- Test: `UNIT/Configuration/OidcOptionsValidatorTests.cs`

**Interfaces:**
- Consumes: `HttpAddress.TryParse(string?, out Uri?)`, the test helpers `Validate(...)` and `AssertFails(result, key)`.
- Produces: nothing for Task 2.

- [ ] **Step 1: Write the tests**

```csharp
[TestCase("https://id.test?tenant=private-value")]
[TestCase("https://id.test#private-value")]
[TestCase("https://user:private-value@id.test")]
public void Validate_Fails_WhenAuthorityHasQueryFragmentOrUserInfo(string authority)
{
    // Act
    var result = Validate(authority: authority);

    // Assert
    AssertFails(result, "Oidc:Authority");
    result.FailureMessage.ShouldNotBeNull().ShouldNotContain("private-value");
}
```

`Validate_Succeeds_WhenAuthorityHasPath`: `Validate(authority: "https://id.test/tenant", allowInsecureHttp: false)` succeeds. It passes already and guards against a check that is too strict.

- [ ] **Step 2: Run `OidcOptionsValidatorTests`.** Expected: the three new failure cases fail, because `Failures` is null. Everything else passes.

- [ ] **Step 3: Extend `CheckAuthority`.** For an address that parses, the `https` check and the new check are independent, so both can report. The new failure is exactly `Oidc:Authority must not contain a query, fragment, or user information.`, built with `Key(...)`. An address that does not parse still gives only the existing message.

- [ ] **Step 4: Run `OidcOptionsValidatorTests`.** Expected: all pass, `Validate_Succeeds_WhenValuesAreLocal` included.

- [ ] **Step 5: Documentation.** In the row `Oidc__Authority`, after the `https` rule, say that a query, a fragment, or user information is refused.

### Task 2: `ProviderHttpLogger`

**Files:**
- Create: `HOST/Provider/ProviderHttpLogger.cs`
- Modify: `HOST/Bootstrap/SignInBootstrap.cs` (`AddProviderClient`), `docs/architecture/decisions/0016-web-panel-bff.md` (Token renewal)
- Test: create `UNIT/Provider/ProviderHttpLoggerTests.cs`; modify `INT/SignIn/SignInTests.cs`, `INT/SignIn/SignOutTests.cs`

**Interfaces:**
- Consumes: nothing from Task 1.
- Produces: `internal sealed class ProviderHttpLogger : IHttpClientLogger` with the constructor `ProviderHttpLogger(ILogger<ProviderHttpLogger> logger)`.

- [ ] **Step 1: Create `ProviderHttpLogger` with empty methods** (`LogRequestStart` returns `null`), so that the tests compile.

- [ ] **Step 2: Write `ProviderHttpLoggerTests`.** Call the logger directly with a `FakeLogger<ProviderHttpLogger>` and `TimeSpan.FromMilliseconds(12)`. The request is `POST https://user:secret-user@id.test/oauth/v2/token?code=secret-query#secret-fragment` with the header `Authorization: Bearer secret-token` and the body `secret-body`; responses have the body `secret-response`.

| Test | Assertions on the single record |
|---|---|
| `LogRequestStart_LogsDebug_WhenRequestIsSent` | `Debug`, message `Outbound POST /oauth/v2/token to id.test started.` |
| `LogRequestStop_LogsInformation_WhenStatusIsBelow400` (cases 200, 399) | `Information`, message `Outbound POST /oauth/v2/token to id.test returned {status} in 12 ms.` |
| `LogRequestStop_LogsWarning_WhenStatusIs400OrHigher` (cases 400, 503) | `Warning`, the same message |
| `LogRequestFailed_LogsWarningWithException_WhenProviderDoesNotAnswer` (`HttpRequestException`) | `Warning`, message `Outbound POST /oauth/v2/token to id.test failed after 12 ms.`, `Exception` is the same instance |
| `LogRequestStop_LogsNoSecrets_WhenRequestHasThem` | the message and every structured value contain no `secret-` |

The test for `LogRequestStart` also asserts that the structured value `Operation` is `/oauth/v2/token`.

- [ ] **Step 3: Run `ProviderHttpLoggerTests`.** Expected: all fail, because nothing is logged. The secrets test must fail too: assert that there is a record before looking for secrets.

- [ ] **Step 4: Implement `ProviderHttpLogger`** with the levels and templates of `src/server/building-blocks/Brushka.BuildingBlocks.Infrastructure/Http/ApiHttpLogger.cs`. The placeholder `{Operation}` always gets `request.RequestUri?.AbsolutePath`; there is no `ApiRequestOptions` in the host. At most one short comment, and only for what ADR-0016 does not say after Step 8.

- [ ] **Step 5: Run `ProviderHttpLoggerTests`.** Expected: all pass.

- [ ] **Step 6: Write the wiring test** `SignIn_LogsProviderCallsWithoutDefaultLogging_WhenItSucceeds` in `SignInTests`. After `_host.SignedInBrowser()`: no record of `_host.Logs()` is from `System.Net.Http.HttpClient` (`LogCapture.IsFrom`), and a record from `Brushka.Web.Host.Provider.ProviderHttpLogger` contains `/token` and `200`. Run it. Expected: it fails on the default logging.

- [ ] **Step 7: Register the logger** in `AddProviderClient`: `services.AddSingleton<ProviderHttpLogger>()`, and on the client `.RemoveAllLoggers().AddLogger<ProviderHttpLogger>()`. Keep the default of `wrapHandlersPipeline`, so that the logger runs after `BackchannelHandler`, as on the server. Add no entry to `_categoryLimits` in `WebHostBootstrap` (reason in the spec, Log of the provider calls). In `SignOutTests.PostLogout_StillSignsOut_WhenRevocationFails` replace the category `Brushka.` with `Brushka.Web.Host.Provider.ProviderTokenClient`: the failed call now has a second warning from the HTTP logger. Run the whole panel host integration project. Expected: all pass, except possibly `SessionKeyStorageTests` when Docker is not running; start Docker, do not skip them.

- [ ] **Step 8: ADR-0016.** After the paragraph that begins "The host calls the provider's token and revocation endpoints with its own named `HttpClient`", add one paragraph: all calls of this client (discovery and keys, token, userinfo, revocation) are logged as [ADR-0025](../../architecture/decisions/0025-outbound-http-api-client.md) does it on the server, instead of the default `HttpClient` logging: method, host, path, status, and duration, a failure as Warning, never a query, header, or body. The path takes the place of the operation name. A failed call therefore has two records, this one with the status and the host's own one with the meaning. Write the link as `0025-outbound-http-api-client.md`, relative to the ADR. In Consequences, add the HTTP logger to the list of small pieces that are written again in the panel host.

### Task 3: Backlog and definition of done

**Files:**
- Modify: `docs/backlog/epics/E09-web-panel.md` (E09-F11-S03), `docs/backlog/README.md`

- [ ] **Step 1: Backlog.** Status `Done`. Replace "Notes: check first what the default logging writes today. No leak is known." with the result, measured on 2026-12-31 with every log level on: four `Information` records per call with the full address and, on `Trace`, header names with hidden values; no token, code, or secret in a sign-in and a sign-out; no provider address had a query. Add that the host's own record of a failed sign-in has no status, so a logger like the server's replaces the default one. In `docs/backlog/README.md` remove the line "Next, before E09-F07-S01 and E04-F01-S03: E09-F11-S03." with one of the blank lines around it.

- [ ] **Step 2: Definition of done**, from `src/`, reading the output:

```
dotnet build web.slnf
dotnet test --solution web.slnf
dotnet csharpier check .
dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj
```

Expected: no warnings, no failures. `web.slnf` includes `Brushka.Web.ArchitectureTests`; if it does not, run that project as well.
