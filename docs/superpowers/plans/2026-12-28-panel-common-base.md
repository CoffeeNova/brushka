# Common Base for the Panel's Screens: Implementation Plan

Story: E09-F01-S03
Communication: branch `comm/e09-f01-s03` (local channel, never pushed), file `communication.md`, script `.agents/scripts/story-comm.sh`

> **For agentic workers:** implement this plan task by task with superpowers:executing-plans or superpowers:subagent-driven-development. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One API client, one copy of the parent's family, one list of addresses, and one message for an unavailable service, which every panel screen uses.

**Architecture:** Everything stays in the project `Brushka.Web.Panel`. `Api` gets the request shape of the server and Windows clients; the new folders `CurrentFamily` and `Addresses` follow the table of ADR-0032, which already names them; architecture tests get the same rows.

**Tech Stack:** .NET 11, C# 15, Blazor WebAssembly, NUnit, Shouldly, NSubstitute, bUnit, ArchUnitNET.

**Spec:** `docs/superpowers/specs/2026-12-28-panel-common-base-design.md`

## Global Constraints

- Read `.agents/rules/csharp.md`, `csharp-style.md`, `web.md`, and `tests.md` first. Run every `dotnet` command from `src/`.
- No change in `src/server`, `src/windows`, `src/web/host`, or `src/shared`. No new package.
- No automatic retry. No request or response body, query string, or ETag in a log.
- Error records end with `Error` and do not implement `IError`.
- Every type is `internal`; test doubles only with `Substitute.For<T>()`, except the existing `ScriptedHandler`.
- Nothing outside `docs/superpowers/` mentions the spec or this plan.
- Test command for the panel, called PANEL TESTS below: `dotnet test --project tests/unit/Brushka.Web.Panel.UnitTests/Brushka.Web.Panel.UnitTests.csproj`. For the folder rules, called FOLDER TESTS: `dotnet test --project tests/fitness/Brushka.Web.ArchitectureTests/Brushka.Web.ArchitectureTests.csproj`.

## Review Focus

1. Problem details whose `errors` has an unexpected shape: the caller still gets the refusal with its status (Task 2).
2. Field names that differ only in case (`name`, `Name`): no exception, the texts of both stay (Task 2).
3. The parent leaves a screen while the family loads and the load then fails: the next screen loads again instead of getting the old failure (Task 3).
4. The family disappears between the two requests: "unavailable", and the next try starts from the list (Task 3).
5. Two reports of a change during one load: the next caller gets a fresh load (Task 3).

---

### Task 1: One `Send` for every request

**Files:**
- Create: `src/web/panel/Brushka.Web.Panel/Api/ApiRequest.cs`
- Modify: `Api/IApiClient.cs`, `Api/ApiClient.cs`, `Api/ApiAnswer.cs`, `Session/SessionStarter.cs`, `Bootstrap/PanelBootstrap.cs` (same project)
- Test: `src/tests/unit/Brushka.Web.Panel.UnitTests/Api/ApiClientTests.cs`, `Api/ScriptedHandler.cs`, `Session/SessionStarterTests.cs`

**Interfaces, produced:**

```csharp
internal interface IApiClient
{
    Task<ApiAnswer<NoContent>> Send(ApiRequest request, CancellationToken cancellationToken);
    Task<ApiAnswer<T>> Send<T>(ApiRequest request, CancellationToken cancellationToken);
}

internal sealed record ApiRequest
{
    public required HttpMethod Method { get; init; }
    public required Uri Uri { get; init; }
    public required string Operation { get; init; }
    public object? Content { get; init; }
    public string? IfMatch { get; init; }
}

// ApiAnswer.cs
internal sealed record ApiContent<T>(T Value) { public string? ETag { get; init; } }
internal sealed record NoContent;
```

- [ ] **Step 1: Let `ScriptedHandler` record bodies and answer with an ETag.** Add `IReadOnlyList<string?> Bodies` (read inside `SendAsync`, because the client disposes the content; `null` without content) and an optional parameter `string? eTag = null` of `Answers`, set with `TryAddWithoutValidation("ETag", eTag)`.

- [ ] **Step 2: Write the failing tests in `ApiClientTests`.** Turn the private helper `Get(handler)` into `Send(handler)`, which sends `GET` `/api/v1/x` with the operation `test.read`. Rename the `Get_...` and `Post_...` tests to `Send_...`, keep their assertions, except the ones named here. New or changed:

| Test | Assertions |
|---|---|
| `Send_SendsJson_WhenRequestHasContent` (cases `POST`, `PUT`, `DELETE`) | method; address `https://panel.test/api/v1/x`; body is `{"name":"Anna"}` for `new Person("Anna")`; content type `application/json` |
| `Send_SendsNoBody_WhenRequestHasNoContent` (cases `GET`, `POST`, `PUT`, `DELETE`) | method; address as above; `Bodies` is `[null]` |
| `Send_ReturnsNoContent_WhenAnswerHasNoBody` (cases `204`, `200`), without a type | `ApiContent<NoContent>` |
| `Send_IgnoresBody_WhenNoContentIsExpected`, without a type, answer `200` with an HTML page | `ApiContent<NoContent>`, nothing logged |
| `Send_ReturnsUnavailable_WhenExpectedContentIsMissing`, `Send<Person>`, answer `204` | `ServiceUnavailableError` |
| `Send_ReturnsETag_WhenAnswerHasOne` | `ETag` is `"\"7\""`, quotes included; also through `Send` without a type |
| `Send_ReturnsNoETag_WhenAnswerHasNone` | `ETag` is `null` |
| `Send_SendsIfMatch_WhenRequestHasATag` | header `If-Match` is `"7"` with its quotes |
| `Send_SendsNoIfMatch_WhenRequestHasNoTag` | the header is absent |
| `Send_ReturnsRefusal_WhenTagIsOutdated`, `PUT`, answer `412` | `RequestRefusedError` with `PreconditionFailed` |
| `Send_SendsOnce_WhenServiceFails` (each of `POST`, `PUT`, `DELETE` with a `503`, a lost connection, and a timeout) | one request; `ServiceUnavailableError` |
| `Send_LogsOperationWithoutBodyAndQuery_WhenContentDoesNotFit`, `POST` to `/api/v1/x?code=secret` with `new Person("Boris")`, answer `{"name":{"first":"Anna"}}` | one record; message `The answer of test.read is unreadable at $.name.`; no exception |
| `Send_LogsNoAddress_WhenRequestSucceeds`, through `NewServices` with `AddLogging(logging => logging.AddFakeLogging())`, `GET` to `/api/v1/families/11111111-1111-1111-1111-111111111111?code=secret` | no log record contains `11111111` or `secret` |

There is no `GET` with a body: a browser refuses to send one ([Fetch](https://fetch.spec.whatwg.org/#dom-request)).

- [ ] **Step 3: Change `SessionStarterTests`** to substitute `Send<T>` with `Arg.Is<ApiRequest>(...)` on method and `Uri.OriginalString`: `GET /auth/user` and `POST /api/v1/parents`. The assertions stay.

- [ ] **Step 4: Run PANEL TESTS.** Expected: the build fails, because `ApiRequest` does not exist.

- [ ] **Step 5: Implement.** JSON with `JsonContent.Create(content, content.GetType(), options: JsonSerializerOptions.Web)`. Add `If-Match` with `TryAddWithoutValidation`, so the tag goes back as it came. Read the tag with `response.Headers.ETag?.ToString()`. `Send` without a type does not read the body. The log names `{Operation}` instead of the path. Remove `Get` and `Post`. In `PanelBootstrap.AddApi` call `RemoveAllLoggers()` on the client builder, because the default logging of the client factory writes the address of every request. The browser's own tools show the requests, so no logger replaces it. In `SessionStarter` the operations are `session.user` and `parents.register`.

- [ ] **Step 6: Run PANEL TESTS.** Expected: all pass.

---

### Task 2: Details of refusals and of a `503`

**Files:**
- Modify: `Api/ApiAnswer.cs`, `Api/ApiClient.cs`
- Test: `Api/ApiClientTests.cs`

**Interfaces, produced:**

```csharp
internal sealed record ServiceUnavailableError
{
    public IReadOnlyDictionary<string, JsonElement> Extensions { get; init; } // default: shared empty instance
}

internal sealed record RequestRefusedError(HttpStatusCode Status, string? ProblemType)
{
    public IReadOnlyDictionary<string, IReadOnlyList<string>> FieldErrors { get; init; } // default: shared empty instance
}
```

- [ ] **Step 1: Write the failing tests.**

| Test | Answer | Assertions |
|---|---|---|
| `Send_ReturnsFieldErrors_WhenFieldsAreInvalid` | `400`, `{"errors":{"userCode":["Wrong code."],"name":["Too long.","Bad character."]}}` | `FieldErrors["userCode"]` and `FieldErrors["UserCode"]` are `["Wrong code."]`; `name` has both texts in order |
| `Send_KeepsErrorsWithoutField_WhenDomainRefuses` | `400`, `{"errors":{"":["The time zone is unknown."]}}` | `FieldErrors[""]` has the text |
| `Send_JoinsFieldErrors_WhenNamesDifferOnlyInCase` | `400`, `{"errors":{"name":["A"],"Name":["B"]}}` | one entry `["A", "B"]` |
| `Send_ReturnsRefusal_WhenFieldErrorsAreUnreadable` | `400`, `{"errors":"broken"}` | refusal with `BadRequest`, empty `FieldErrors` |
| `Send_KeepsExtensions_WhenServiceIsUnavailable` | `503`, `{"status":503,"remainingAttempts":2}` | `Extensions["remainingAttempts"].GetInt32()` is `2`; also through `Send` without a type |
| `Send_ReturnsNoExtensions_WhenServerFails` (cases `500`, `502`, `504`) | the same body | equal to `new ServiceUnavailableError()`, nothing logged |
| `Send_ReturnsNoExtensions_WhenProblemHasOnlyStandardMembers` | `503`, `{"type":"about:blank","title":"Service Unavailable","status":503,"detail":"x","instance":"/x"}` | equal to `new ServiceUnavailableError()` |
| `Send_ReturnsNoExtensions_WhenUnavailableAnswerHasNoProblem` (an HTML page, an empty body) | `503` | equal to `new ServiceUnavailableError()` |

The existing tests that compare with `new RequestRefusedError(status, null)` stay green because the empty default is one shared instance.

- [ ] **Step 2: Run PANEL TESTS.** Expected: the build fails on `FieldErrors` and `Extensions`.

- [ ] **Step 3: Implement.** Extend the private record `Problem` with the errors and a `[JsonExtensionData]` dictionary of `JsonElement`. The standard members `type`, `title`, `status`, `detail`, and `instance` are no extensions and never reach the caller as such. Read the body of a `503`, not of other `5xx`. The field dictionary uses `StringComparer.OrdinalIgnoreCase`.

- [ ] **Step 4: Run PANEL TESTS.** Expected: all pass.

---

### Task 3: `CurrentFamily`

**Files:**
- Create: `src/web/panel/Brushka.Web.Panel/CurrentFamily/IParentFamily.cs`, `ParentFamily.cs`, `ParentFamilyResult.cs`
- Modify: `Bootstrap/PanelBootstrap.cs` (a private `AddCurrentFamily`, `AddScoped<IParentFamily, ParentFamily>`: in WebAssembly one instance for the whole panel)
- Modify: `src/tests/fitness/Brushka.Web.ArchitectureTests/PanelFolderTests.cs`, `PlantedViolationTests.cs`
- Create fixtures in `src/tests/fitness/Brushka.Web.ArchitectureTests/Fixtures/`: `BadPanel/CurrentFamily/FamilyStore.cs`, `BadPanel/Session/Starter.cs`, `GoodPanel/CurrentFamily/Family.cs`; modify `GoodPanel/Features/Alpha/AlphaScreen.cs`
- Test: `src/tests/unit/Brushka.Web.Panel.UnitTests/CurrentFamily/ParentFamilyTests.cs`

**Interfaces:**
- Consumes: `IApiClient.Send<T>`, `ApiRequest`, `ApiAnswer<T>` of Tasks 1 and 2; `FamilySummaryResponse` and `FamilyResponse` of `Brushka.Shared.Contracts.Families`.
- Produces:

```csharp
internal interface IParentFamily
{
    Task<ParentFamilyResult> Get(CancellationToken cancellationToken);
    void ReportChange();
}

internal union ParentFamilyResult(FamilyResponse, NoFamilyYet, SessionLostError, ServiceUnavailableError);

internal sealed record NoFamilyYet;
```

- [ ] **Step 1: Write the failing tests** over a substituted `IApiClient`. Requests: `GET /api/v1/families` (operation `families.list`, `IReadOnlyList<FamilySummaryResponse>`), then `GET /api/v1/families/{id}` (operation `families.get`, `FamilyResponse`).

| Test | Assertions |
|---|---|
| `Get_ReturnsFamily_WhenParentHasOne` | the DTO as received, with its children |
| `Get_ReturnsFirstFamily_WhenListHasSeveral` | the second request has the ID of the first entry |
| `Get_ReturnsNoFamilyYet_WhenListIsEmpty` | `NoFamilyYet`; no second request |
| `Get_ReturnsLostSession_WhenSessionIsLost` (first request, second request) | `SessionLostError` |
| `Get_ReturnsUnavailable_WhenRequestFails` (first, second) | `ServiceUnavailableError` |
| `Get_ReturnsUnavailable_WhenRequestIsRefused` (first `403`, second `404`) | `ServiceUnavailableError` |
| `Get_LoadsFromTheListAgain_WhenLastLoadFailed` (unavailable, lost session, refused second request) | the second `Get` returns the family; the list was requested twice |
| `Get_LoadsOnce_WhenCalledAgain` (family, no family yet) | one list request |
| `Get_SharesLoad_WhenCallersAskTogether` | with a pending `TaskCompletionSource`: both get the family, one list request |
| `Get_AnswersOthers_WhenOneCallerCancels` | the cancelled call throws `OperationCanceledException`; the other gets the family; the token given to `IApiClient` was not cancelled |
| `Get_LoadsAgain_WhenLoadFailedAfterCallerLeft` | the only caller cancels, then the pending load ends unavailable; the next `Get` loads and returns the family |
| `ReportChange_MakesNextCallLoad_WhenFamilyIsKept` (family, no family yet) | the next `Get` returns the new answer |
| `ReportChange_HidesOldFamily_WhenReloadFails` | the next `Get` is `ServiceUnavailableError` |
| `ReportChange_DropsRunningLoad_WhenCalledDuringIt` (one report, two reports) | the running call gets the old family; the next `Get` loads again and returns the new one, also when the old load ends last |

- [ ] **Step 2: Extend the folder rules, failing first.** In `PlantedViolationTests` add `Violations_ReportsUse_WhenCurrentFamilyUsesFeature` and `Violations_ReportsUse_WhenSessionUsesCurrentFamily`, with these messages:
  - `{BadPanel}.CurrentFamily.FamilyStore in CurrentFamily uses {Beta}.BetaService in Features.Beta`
  - `{BadPanel}.Session.Starter in Session uses {BadPanel}.CurrentFamily.FamilyStore in CurrentFamily`

  `GoodPanel`'s `AlphaScreen` gets a property of the type `CurrentFamily.Family`.

- [ ] **Step 3: Run PANEL TESTS and FOLDER TESTS.** Expected: the panel tests do not build; `Violations_ReportsUse_WhenCurrentFamilyUsesFeature` and `Violations_ReportsNothing_WhenDependenciesAreAllowed` fail, because the table has no row `CurrentFamily`. `Violations_ReportsUse_WhenSessionUsesCurrentFamily` already passes, because the row `Session` allows only `Api`; it keeps the new row from loosening that.

- [ ] **Step 4: Add the row** `new("CurrentFamily", ["Session", "Api"])` to `PanelFolderTests.Table`, and `CurrentFamily` to the uses of `Features`.

- [ ] **Step 5: Implement `ParentFamily`.** The bodies are free except for the keeping of results, which the tests alone do not make obvious: keep the good result and the running load apart, and let a counter decide whether a finished load may still be kept.

```csharp
if (_kept is { } kept)
    return kept;
if (_load is null or { IsCompleted: true })
    _load = Load(_changes);
return await _load.WaitAsync(cancellationToken);
// Load(changes): requests with CancellationToken.None; sets _kept only for FamilyResponse or NoFamilyYet
// and only while changes == _changes.
// ReportChange: _changes++, _kept = null, _load = null.
```

No lock: the browser runs the panel on one thread.

- [ ] **Step 6: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 4: `Addresses`

**Files:**
- Create: `src/web/panel/Brushka.Web.Panel/Addresses/ScreenAddresses.cs`
- Delete: `Shell/PanelSections.cs`
- Modify: `Features/Family/FamilyScreen.razor`, `Features/Devices/DevicesScreen.razor`, `Features/Rules/RulesScreen.razor`, `Shell/StartPage.razor`, `Shell/NotFoundPage.razor`, `Shell/Navigation.razor`
- Modify: `PanelFolderTests.cs`; create `Fixtures/GoodPanel/Addresses/Address.cs`; modify `Fixtures/GoodPanel/Features/Alpha/AlphaScreen.cs`
- Test: existing `Shell/NavigationTests.cs`

**Interfaces, produced:** `internal static class ScreenAddresses` with `public const string` `Start = "/"`, `Family = "/family"`, `Devices = "/devices"`, `Rules = "/rules"`, `NotFound = "/not-found"`.

- [ ] **Step 1: Extend the fixture.** `AlphaScreen` of `GoodPanel` gets a property of the type `Addresses.Address` (an empty class, not a constant: the compiler removes the use of a constant). Run FOLDER TESTS. Expected: `Violations_ReportsNothing_WhenDependenciesAreAllowed` fails.
- [ ] **Step 2: Extend the table.** Add `new("Addresses", [])` and `Addresses` to the uses of `Shell` and `Features`. Compare every row with the table of ADR-0032. Run FOLDER TESTS. Expected: all pass.
- [ ] **Step 3: Replace the literals.** Each `@page "..."` becomes `@attribute [Route(ScreenAddresses.X)]`; the start page, the navigation, and the link of "Page not found" use the constants. Delete `PanelSections`.
- [ ] **Step 4: Run PANEL TESTS.** Expected: all pass without a change in `NavigationTests`, which keeps literal addresses. `git grep -n -E '@page|PanelSections' -- src/web` finds nothing.

---

### Task 5: Message for an unavailable service

**Files:**
- Create: `src/web/panel/Brushka.Web.Panel/Ui/ServiceUnavailableMessage.razor`, `Ui/UiText.cs`, `Ui/UiText.resx`, `Ui/UiText.ru.resx`
- Modify: `Shell/UnavailablePage.razor`, `Shell/ShellText.resx`, `Shell/ShellText.ru.resx`
- Test: `src/tests/unit/Brushka.Web.Panel.UnitTests/Ui/ServiceUnavailableMessageTests.cs`, `Shell/UnavailablePageTests.cs`

**Interfaces, produced:** the component `ServiceUnavailableMessage` with one parameter, `[Parameter, EditorRequired] public EventCallback OnRetry { get; set; }`.

- [ ] **Step 1: Write the failing tests** with a `BunitContext` and `Services.AddLocalization()`:
  - `Render_ShowsTextsInLanguage_WhenCultureIsSet`, cases `en` and `ru`: `[role=alert]` contains the title and the text, the button has the label. Expected values are literals: English `Service not available`, `The PCs keep following the rules. Check your connection and try again.`, `Try again`; Russian as in `ShellText.ru.resx` today. Set `CultureInfo.CurrentUICulture` as `PanelLanguageTests` does.
  - `Retry_CallsBack_WhenClicked`: one call.
- [ ] **Step 2: Run PANEL TESTS.** Expected: the build fails.
- [ ] **Step 3: Implement.** Move `UnavailableTitle`, `UnavailableText`, and `TryAgain` with unchanged texts from both `ShellText` files to both `UiText` files (UTF-8, same `resheader` entries). The component injects `IStringLocalizer<UiText>` as `Text` and renders `ErrorMessage`. `UnavailablePage` keeps `<h1>Brushka</h1>`, uses the component, has the page title `Brushka`, and injects no texts.
- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass, `UnavailablePageTests`, `SessionGateTests`, and `TextFileTests` included, without a change in them.

---

### Task 6: Documents and definition of done

**Files:** `docs/architecture/decisions/0032-web-panel-structure.md`, `.agents/rules/web.md`, `.agents/rules/tests.md`, `docs/backlog/epics/E09-web-panel.md`, `docs/backlog/epics/E11-realtime-notifications.md`

- [ ] **Step 1: ADR-0032.**
  - Components and API calls: `Api` takes an `ApiRequest`, the shape of ADR-0025 and ADR-0029 (owner decision of 2026-12-28). Its operation is what the log names, so no ID, query string, or body reaches the log. It is not shared code, because the panel references no server or Windows project.
  - A refusal carries the field errors of a `400`. The API reports errors of its domain validation under an empty name; a screen shows them next to the form.
  - `CurrentFamily`: a failure is never kept, and after a change the old family is never shown again. A feature reports a change also when its request ended as unavailable, because the API may have applied it. Accepted limit (owner decision of 2026-12-28): a change made elsewhere is visible only after a page load, until live updates exist.
  - Lost session and unavailable service: extension members can be missing, because the panel host also answers `503`.
  - Alternatives: one method per verb in `IApiClient`, rejected for the shape of the other two clients; loading the family at every opening of a screen, rejected because live updates replace it.
- [ ] **Step 2: `web.md`.** Add `CurrentFamily` and `Addresses` to the folder list. State tersely: routes come from `ScreenAddresses` through `@attribute [Route(...)]`; the family comes from `IParentFamily`, and `ReportChange` follows every changing request that succeeded or ended unavailable; a screen shows nothing for `SessionLostError`; it shows `ServiceUnavailableMessage` for `ServiceUnavailableError`; it shows field errors with an empty name next to the form.
- [ ] **Step 3: `tests.md`, Panel tests.** `ScriptedHandler` also records `Bodies` and can answer with an ETag; tests of a feature substitute `IParentFamily`.
- [ ] **Step 4: Backlog.** E09-F01-S03: status `Done`; in its first criterion name `Send` with an `ApiRequest`, and that a `GET` has no body; add the note that a change made elsewhere is visible only after a page load, and that E11-F01 changes this. In E11, after the other E11-F01 notes: `E11-F01 note (family in the panel, E09-F01-S03)`: until live updates exist, the panel loads the family once per page load, so a child added by the other parent stays invisible. On a nudge, `CurrentFamily` must load again and the open screen must update. This needs an event on `IParentFamily` and a change of ADR-0032, whose folder table does not connect `Live` and `CurrentFamily`.
- [ ] **Step 5: Verify from `src/`**, read each output:
  - `dotnet csharpier check .`
  - `dotnet build web.slnf`: no warnings
  - `dotnet test --solution web.slnf` (Docker for one fixture)
  - `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`: no findings
- [ ] **Step 6: Check the published panel.** Trimming can break JSON written by reflection, and unit tests do not see it. Run the panel host with the published panel as in `docs/operations/server-development.md`, sign in, and see that `/family`, `/devices`, `/rules`, and "Page not found" open, that `POST /api/v1/parents` succeeds, and that `/` with a stopped API shows "Service not available". No screen sends a JSON body yet, so write into the story notes that a body from the published panel is unverified until E09-F07-S01.
