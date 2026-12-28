# Panel Shell and Sign-in Implementation Plan

Story: E09-F01-S01
Communication: branch `comm/e09-f01-s01`, file `communication.md`, script `.agents/scripts/story-comm.sh` (local channel)

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Give the web panel its frame: sign-in, account creation, navigation, sign-out, both languages, a strict Content Security Policy, a link to its own source code, and tested folder borders.

**Architecture:** The panel is one Blazor WebAssembly project with the folders of ADR-0032. `Api` turns every HTTP answer into a union, `Session` holds one state for the whole panel, and `Shell` shows a page for each state. The panel host gets `/auth/register` and the full policy, the API host gets `/api/v1/version`.

**Tech Stack:** .NET 11, Blazor WebAssembly, `IStringLocalizer`, bUnit, ArchUnitNET, Playwright, Docker, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-28-panel-shell-sign-in-design.md`

## Global Constraints

- Read `.agents/rules/csharp.md`, `csharp-style.md`, `web.md`, `tests.md` before code, `backend.md` before the API host, `deploy.md` before `deploy/` and `.github/`.
- Run `dotnet` from `src/`. English only, no em-dashes, no hard-wrapped Markdown. Nothing outside `docs/superpowers/` mentions the spec or this plan.
- New packages, exactly: `Microsoft.Extensions.Localization` 11.0.1 and `Microsoft.Extensions.Http` 11.0.1 (panel), `bunit` 2.16.3 (panel unit tests). The second version is already in `Directory.Packages.props`. Any other new package: ask the designer.
- The panel references only `Brushka.Shared.Contracts`. Its error records end with `Error`, do not implement `IError` (it lives in a server project), and are listed in a union.
- The panel never navigates to `/auth/login` or `/auth/register` without a click, and never repeats a request by itself.
- No inline script or style, no style attribute in markup. Styles use theme tokens only; literal sizes are allowed only for the 768 px breakpoint and for border and outline widths.
- `index.html` has no fingerprint placeholders, import map, or preload link (ADR-0016, Panel files).
- No text in markup: `Text["Key"]` with a literal key. Exceptions: the product name and the error bar in `index.html`.
- Paths below: `PANEL` = `src/web/panel/Brushka.Web.Panel`, `HOST` = `src/web/host/Brushka.Web.Host`, `PUNIT` = `src/tests/unit/Brushka.Web.Panel.UnitTests`, `HUNIT` = `src/tests/unit/Brushka.Web.Host.UnitTests`, `INT` = `src/tests/integration/Brushka.Web.Host.IntegrationTests`, `API` = `src/server/host/Brushka.Host`, `APIINT` = `src/tests/integration/Brushka.Host.IntegrationTests`, `ARCH` = `src/tests/fitness/Brushka.Web.ArchitectureTests`.
- Run one project with `dotnet test --project <path to csproj>`, one class with `--filter "FullyQualifiedName~<Class>"`.

## Review Focus

1. The answer has status `200` but is not JSON, for example the page of a proxy or a hotel network: "Service not available", no crash (Task 4).
2. Several requests get `401` at the same moment: one change to "Session ended", one notification (Task 5).
3. A deep link with an escaped or non-ASCII query (`/devices?code=AB%26CD&name=Аня`) survives the sign-in unchanged (Task 5).
4. The identity provider sends no first name: the header shows no empty greeting or stray separator (Task 6).
5. Satellite assemblies are missing from the published image, so a Russian parent sees English although every test passes (Task 11, check of the image).

---

### Task 1: Registration endpoint of the panel host

**Files:**
- Create: `src/shared/contracts/Brushka.Shared.Contracts/Panel/AuthPaths.cs`
- Modify: `HOST/SignIn/AuthEndpoints.cs`, `HOST/Bootstrap/WebHostBootstrap.cs` (uses `AuthEndpoints.PathPrefix`), `INT/PanelBrowser.cs`
- Test: `INT/SignIn/RegistrationTests.cs`, `INT/SignIn/SignInTests.cs`, `INT/Csrf/CsrfEndpointTests.cs`

**Interfaces:**
- Produces: `public static class AuthPaths` with `const string` members `Prefix = "/auth"`, `Login = "/auth/login"`, `Register = "/auth/register"`, `User = "/auth/user"`, `Logout = "/auth/logout"`, `ReturnUrl = "returnUrl"`. The host maps its endpoints with them; `AuthEndpoints.PathPrefix` is removed.
- Produces: `PanelBrowser.StartRegistration(string returnUrl = "/")`, the counterpart of `StartSignIn`. Both share one private method.

- [ ] **Step 1: Write the failing tests** in `RegistrationTests` with a shared `PanelTestHost`, except where the provider changes:
  - `GetRegister_AsksProviderForRegistration_WhenOpened`: `302` to `{Provider.Address}/authorize`, `prompt` is `create`, `code_challenge_method` is `S256`, `state` is not empty, and `Cache-Control` has `no-store`.
  - `GetRegister_CreatesSession_WhenProviderAccepts`: registration with `returnUrl=/family`, the callback answers `302` to `/family`, and `AssertSignedIn` passes.
  - `GetRegister_ReturnsToStart_WhenAddressIsForeign`: `returnUrl=https://evil.test/`, the callback answers `302` to `/`.
  - `GetRegister_ReturnsToPanel_WhenProviderIsUnavailable`: own host with `Provider.DiscoveryAvailable = false`, `302` to `/?signIn=failed`.
  - `GetRegister_LogsNoPersonalDataOrTokens_WhenItSucceeds`: `AssertLogsArePrivate`.
- [ ] **Step 2: Extend existing tests.** `GetLogin_RedirectsToProvider_WhenHostHeaderIsForged` also asserts `query.ShouldNotContainKey("prompt")`. The list in `Endpoints_DeclareCsrfCheck_WhenHostIsBuilt` gains `"/auth/register"`.
- [ ] **Step 3: Run both classes and `CsrfEndpointTests`.** Expected: the registration tests fail with `403` or `404`, the list differs.
- [ ] **Step 4: Implement.** Both endpoints use one private method that takes the prompt (`null` for the login). Use `OpenIdConnectChallengeProperties` with `Prompt = "create"` and `RedirectUri = ReturnAddress.Normalize(returnUrl)`; the handler reads the prompt from it. `CsrfCheck.None` as for `/auth/login`.
- [ ] **Step 5: Run the whole integration project of the panel host.** Expected: pass.

### Task 2: Content Security Policy

**Files:**
- Create: `HOST/PanelFiles/ContentSecurityPolicy.cs`
- Modify: `HOST/Bootstrap/WebHostBootstrap.cs` (`AddSecurityHeaders`)
- Test: `HUNIT/PanelFiles/ContentSecurityPolicyTests.cs`, `INT/SecurityHeaderTests.cs`

**Interfaces:**
- Produces: `internal static class ContentSecurityPolicy` with `static string Create(string authority, bool isDevelopment)`. It is called once when the pipeline is built, not per request.

- [ ] **Step 1: Write the failing unit tests.**
  - `Create_ReturnsPolicy_WhenHostIsDeployed`: for `https://id.example/tenant` and `false`, exactly:

```
default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self'; img-src 'self'; connect-src 'self'; form-action 'self' https://id.example; base-uri 'self'; object-src 'none'; frame-ancestors 'none'
```

  - `Create_KeepsPort_WhenAuthorityHasOne`: `http://localhost:8080` gives `form-action 'self' http://localhost:8080`.
  - `Create_AllowsLocalConnections_WhenEnvironmentIsDevelopment`: the only difference is `connect-src 'self' http://localhost:* ws://localhost:*`.
- [ ] **Step 2: Change `GetPath_SetsSecurityHeaders_WhenRequested`** to expect the exact policy with `https://issuer.test`. Add a test in `INT/ErrorHandlingTests.cs` or extend its existing one, so that a `500` answer carries the same single header.
- [ ] **Step 3: Run them.** Expected: the unit tests do not compile, the integration tests report the old value.
- [ ] **Step 4: Implement** `Create` with `Uri.GetLeftPart(UriPartial.Authority)`, and use it in `AddSecurityHeaders`. There is still exactly one policy header.
- [ ] **Step 5: Run both projects.** Expected: pass.

### Task 3: Version of the API and commit in the images

**Files:**
- Create: `src/shared/contracts/Brushka.Shared.Contracts/Versions/VersionResponse.cs`, `API/Builds/BuildCommit.cs`, `API/Builds/VersionEndpoint.cs`, `bruno/Health/version.yml`
- Modify: `API/Bootstrap/HostBootstrap.cs` (`MapBrushkaEndpoints`), `APIINT/Authorization/EndpointAuthorization.cs` (allowlist), `src/server/host/openapi/brushka-api-v1.json` (generated by the build), `deploy/docker/api.Dockerfile`, `deploy/docker/web.Dockerfile`, `.github/actions/build-and-scan-image/action.yml`, `.github/actions/push-image/action.yml`
- Test: `APIINT/Builds/BuildCommitTests.cs`, `APIINT/Builds/VersionEndpointTests.cs`

**Interfaces:**
- Produces: `public sealed record VersionResponse(string? Commit)`; `internal static class BuildCommit` with `static string? Parse(string? informationalVersion)`; `endpoints.MapVersionEndpoint()`.

- [ ] **Step 1: Write the failing tests.** Two deviations from `tests.md`, decided in the design; name both in the PR: `BuildCommitTests` starts no host but is in the integration project, because the API host has no unit test project and one small parser does not pay for one; `GetVersion` runs without the real database, because the endpoint uses none.
  - `Parse_ReturnsCommit_WhenVersionHasOne`: `1.0.0+` followed by 40 characters `0` to `9` and `a` to `f`.
  - `Parse_ReturnsNull_WhenCommitIsMissingOrMalformed`: `null`, `""`, `1.0.0`, `1.0.0+`, 39 characters, 41 characters, uppercase letters, a `g` in the text.
  - `GetVersion_ReturnsCommit_WhenCallerIsAnonymous`: `GET /api/v1/version` without a token answers `200`; `commit` equals `BuildCommit.Parse` of the informational version of the host assembly; the JSON object has only this property. The host gets a connection string to a closed port, which proves that no database is used.
- [ ] **Step 2: Run them.** Expected: do not compile.
- [ ] **Step 3: Implement.** Read `AssemblyInformationalVersionAttribute` of the host assembly once. `.AllowAnonymous()`, route under `ApiRoutes.V1`. Add `/api/v1/version` to `_anonymousEndpoints`.
- [ ] **Step 4: Run the two classes and `EndpointAuthorizationTests`, then build the host.** Expected: pass, and `git diff` shows only the new path and schema in the OpenAPI document.
- [ ] **Step 5: Pass the commit into the images.** In both Dockerfiles, directly before the `dotnet publish` step: `ARG SOURCE_COMMIT=` and `-p:SourceRevisionId=$SOURCE_COMMIT` in the command. In all three `docker/build-push-action` steps of the two actions: `build-args: SOURCE_COMMIT=${{ github.sha }}`.
- [ ] **Step 6: Check the API image by hand.** Build it with `--build-arg SOURCE_COMMIT=$(git rev-parse HEAD)` and once without. Read the informational version of `Brushka.Host.dll` in both images. Expected: `+<commit>` in the first, no `+` in the second. Then run each image in the compose profile `api` and call `/api/v1/version` without a token. Expected: the commit from the first, `null` from the second. The web image is checked in Task 11.
- [ ] **Step 7: Add the Bruno request** in the format of `bruno/Health/live.yml` and run it against the API.

### Task 4: `Api` folder of the panel

**Files:**
- Create in `PANEL/Api/`: `IApiClient.cs`, `ApiClient.cs`, `ApiAnswer.cs`, `ISessionLossListener.cs`, `CsrfHandler.cs`
- Create: `PANEL/Bootstrap/PanelBootstrap.cs`
- Modify: `src/Directory.Packages.props`, `PANEL/Brushka.Web.Panel.csproj` (packages, `InternalsVisibleTo` for `Brushka.Web.Panel.UnitTests` and `DynamicProxyGenAssembly2`), `PANEL/Program.cs`
- Test: `PUNIT/Api/ApiClientTests.cs`, `PUNIT/Api/ScriptedHandler.cs`

**Interfaces:**
- Produces:
  - `internal union ApiAnswer<T>(ApiContent<T>, SessionLostError, ServiceUnavailableError, RequestRefusedError)`, with the records `ApiContent<T>(T Value)`, `SessionLostError`, `ServiceUnavailableError`, `RequestRefusedError(HttpStatusCode Status, string? ProblemType)`.
  - `internal interface IApiClient` with `Task<ApiAnswer<T>> Get<T>(string path, CancellationToken cancellationToken)` and `Task<ApiAnswer<T>> Post<T>(string path, CancellationToken cancellationToken)` (no body; later stories add what they need).
  - `internal interface ISessionLossListener` with `void SessionLost()`.
  - `services.AddPanel(string baseAddress)` in `PanelBootstrap`, the one entry point that `Program.cs` calls.
- `ScriptedHandler` is an `HttpMessageHandler` that answers, throws, or hangs, and records requests. The one in `Brushka.BuildingBlocks.UnitTests` belongs to the server tests, which web tests do not reference.

- [ ] **Step 1: Write the failing tests.** Each also asserts that exactly one request was sent.

| Test | Answer | Result |
|---|---|---|
| `Get_ReturnsContent_WhenAnswerIsSuccessful` | `200 {"name":"Anna"}` | `ApiContent` with the value |
| `Get_ReportsLostSession_WhenAnswerIsUnauthorized` | `401` | `SessionLostError`, listener called once |
| `Get_ReturnsUnavailable_WhenServiceFails` | `500`, `502`, `503`, `504` | `ServiceUnavailableError`, listener not called |
| `Get_ReturnsUnavailable_WhenConnectionFails` | `HttpRequestException` | `ServiceUnavailableError` |
| `Get_ReturnsUnavailable_WhenTimeIsUp` | hangs, client timeout 50 ms | `ServiceUnavailableError` |
| `Get_ReturnsUnavailable_WhenContentIsUnreadable` | `200` with HTML, with an empty body, with `null` | `ServiceUnavailableError` |
| `Get_ReturnsRefusal_WhenRequestIsInvalid` | `409` with `{"type":"urn:test:limit"}` | `RequestRefusedError(Conflict, "urn:test:limit")` |
| `Get_ReturnsRefusalWithoutType_WhenBodyIsNotAProblem` | `403` with HTML | `RequestRefusedError(Forbidden, null)` |
| `Get_Throws_WhenCallerCancels` | hangs, caller cancels | `OperationCanceledException` |

  Two more go through the services that `AddPanel` registers, with the primary handler replaced: `Post_SendsCsrfHeader_WhenCalled` (`X-CSRF: 1`, method `POST`, address on the base address) and `Get_WaitsThirtySeconds_WhenClientIsConfigured` (`HttpClient.Timeout`).
- [ ] **Step 2: Run them.** Expected: do not compile.
- [ ] **Step 3: Implement.** `ApiClient` is a typed client of `IHttpClientFactory`. A cancellation counts as a timeout only when the caller's token is not cancelled. Both constants of the header come from `CsrfHeader`.
- [ ] **Step 4: Run the project.** Expected: pass.

### Task 5: `Session` folder of the panel

**Files:**
- Create in `PANEL/Session/`: `SessionStatus.cs`, `ISessionState.cs`, `SessionState.cs`, `ISessionStarter.cs`, `SessionStarter.cs`, `ISignInPages.cs`, `SignInPages.cs`, `ReturnAddress.cs`
- Modify: `PANEL/Bootstrap/PanelBootstrap.cs`
- Test: `PUNIT/Session/SessionStateTests.cs`, `SessionStarterTests.cs`, `SignInPagesTests.cs`, `ReturnAddressTests.cs`

**Interfaces:**
- Consumes: `IApiClient`, `ApiAnswer<T>`, `ISessionLossListener` (Task 4), `AuthPaths` (Task 1), `SignedInParentResponse`, `ParentResponse`.
- Produces:
  - `internal closed record SessionStatus` with the cases `SessionStarting`, `SignedOut`, `SessionEnded`, `ServiceUnavailable`, `SignedIn(string? Name)`.
  - `internal interface ISessionState` with `SessionStatus Status { get; }`, `event EventHandler? Changed`, `void Set(SessionStatus status)`.
  - `internal interface ISessionStarter` with `Task Start(CancellationToken cancellationToken)`.
  - `internal interface ISignInPages` with `void OpenSignIn()` and `void OpenRegistration()`.
  - `internal static class ReturnAddress` with `static string From(string address)` (absolute address in, local path and query out).
- `SessionState` implements `ISessionState` and `ISessionLossListener` and has no dependencies; `SessionStarter` uses it and `IApiClient`. One class for both would be a circle in the container, because `ApiClient` needs the listener. Both interfaces resolve to the same instance.

- [ ] **Step 1: Write the failing tests.**
  - `SessionStateTests`: `SessionLost_EndsSession_WhenParentIsSignedIn`; `SessionLost_NotifiesOnce_WhenSeveralRequestsFail` (three calls, one `Changed`); `SessionLost_ChangesNothing_WhenNobodyIsSignedIn` for the other four states. During the start the starter decides, not the listener.
  - `SessionStarterTests` with a substituted `IApiClient` and the real `SessionState`:

| `GET /auth/user` | `POST /api/v1/parents` | Final state |
|---|---|---|
| name `Anna` | content | `SignedIn("Anna")` |
| name `null` | content | `SignedIn(null)` |
| `SessionLostError` | not sent | `SignedOut` |
| `ServiceUnavailableError`, `RequestRefusedError` | not sent | `ServiceUnavailable` |
| name | `SessionLostError` | `SessionEnded` |
| name | `ServiceUnavailableError`, `RequestRefusedError` | `ServiceUnavailable` |

  Also `Start_ShowsStarting_WhenRepeated`: after `ServiceUnavailable` a second `Start` passes `SessionStarting` and ends at `SignedIn`. `Start_StaysStarting_WhenAccountIsNotReady`: while the `POST` is open, the state is not `SignedIn`.
  - `ReturnAddressTests`: `https://panel.test/` gives `/`; `/devices?code=AB%26CD&name=%D0%90%D0%BD%D1%8F` stays unchanged; `/?signIn=failed` gives `/`; `/family?signOut=incomplete&x=1` gives `/family?x=1`; `/family?signInX=1` stays; a fragment is dropped.
  - `SignInPagesTests` with a fake `NavigationManager`: `OpenSignIn_LoadsLoginPage_WhenCalled` opens `/auth/login?returnUrl=%2Fdevices%3Fcode%3DAB%2526CD` for the address `/devices?code=AB%26CD` with `ForceLoad`; the same for `/auth/register`.
- [ ] **Step 2: Run them.** Expected: do not compile.
- [ ] **Step 3: Implement** and register everything in `AddPanel`. Branch over `ApiAnswer` and `SessionStatus` with `switch` expressions without a default arm.
- [ ] **Step 4: Run the project.** Expected: pass.

### Task 6: Shell, screens, and texts

**Files:**
- Create in `PANEL/Shell/`: `SessionGate.razor`, `PanelFrame.razor`, `Navigation.razor`, `WelcomePage.razor`, `UnavailablePage.razor`, `NotFoundPage.razor`, `StartPage.razor`, `SourceLink.cs`, `PanelLanguage.cs`, `ShellText.cs`, `ShellText.resx`, `ShellText.ru.resx`
- Create: `PANEL/Ui/ErrorMessage.razor`; per feature `PANEL/Features/Family/FamilyScreen.razor`, `Devices/DevicesScreen.razor`, `Rules/RulesScreen.razor`, each with `<Feature>Text.cs`, `.resx`, `.ru.resx`
- Modify: `PANEL/App.razor`, `_Imports.razor`, `Brushka.Web.Panel.csproj` (`AssemblyMetadata` `RepositoryUrl` = `https://github.com/CoffeeNova/brushka`), `PanelBootstrap.cs` (`AddLocalization()`), `PUNIT` project file (`bunit`)
- Delete: `PANEL/Pages/`, `PANEL/Layout/`
- Test: `PUNIT/Shell/*Tests.cs`, `PUNIT/Ui/ErrorMessageTests.cs`, `PUNIT/Texts/TextFileTests.cs`, `PUNIT/PanelContext.cs`

**Interfaces:**
- Consumes: Task 5.
- Produces:
  - `App.razor` renders `SessionGate` around the `Router`. `SessionGate` starts the session, subscribes to `Changed`, unsubscribes on dispose, and shows one page per state inside `PanelFrame`. The router exists only when the state is `SignedIn`.
  - `ErrorMessage` with the parameters `Title`, `Description`, `RetryLabel` (`string?`), `OnRetry` (`EventCallback`). No button without `RetryLabel`.
  - `internal static class SourceLink` with `static Uri Create(string? informationalVersion, string repositoryUrl)`; `internal static class PanelLanguage` with `static string Of(CultureInfo culture)` (`"ru"` or `"en"`).
  - `PanelContext`: a bUnit context with the panel's services, a substituted `ISessionStarter` and `ISignInPages`, the real `SessionState`, and bUnit's navigation. Add it to `.agents/rules/tests.md`.
- Marker classes (`ShellText`) are empty and stand next to their `.resx`, so the resource name equals the type name. No `ResourcesPath`.
- Screen names end with `Screen`, because a component named `Family` would clash with its namespace.

- [ ] **Step 1: Write the failing component tests.** Fixtures set `[SetUICulture("en")]`.
  - `SessionGate`: each of the five states shows its page and only it; the source link is there in all five; navigation, name, and sign-out only in `SignedIn`; `SessionEnded` keeps the address; no state change causes a navigation.
  - `WelcomePage`: both buttons call `ISignInPages`; `?signIn=failed`, `?signOut=incomplete`, and `SessionEnded` show their message with `role="alert"` or `role="status"`; `?signIn=other` shows none. A signed-in parent at `/?signIn=failed` sees no message and lands on `/family`.
  - `UnavailablePage`: "Try again" calls `ISessionStarter.Start` once; the text says that the PCs keep following the rules (assert the English sentence).
  - `PanelFrame`: name `Anna` is shown; with `null` the element is absent; the sign-out form has `method="post"` and `action="/auth/logout"`, no input, and no submit handler; the source link has `rel="noreferrer"`.
  - `Navigation`: links `/family`, `/devices`, `/rules`; at `/devices/abc` only "Devices" has `aria-current="page"`.
  - `StartPage`: `/` navigates to `/family` with `ReplaceHistoryEntry`.
  - `NotFoundPage`: shown for `/nope` when signed in, with a link to `/`.
  - Screens: one test case per screen with its route and heading.
  - `ErrorMessage`: title and text; the button only with a label.
- [ ] **Step 2: Write the failing unit tests.**
  - `SourceLinkTests`: a 40-character commit gives `<repository>/tree/<commit>`; `null`, `1.0.0`, and a malformed commit give the repository address.
  - `PanelLanguageTests`: `ru`, `ru-KZ` give `ru`; `en-GB`, `fr`, the invariant culture give `en`. For each of these cultures a localized shell text is in the expected language.
  - `TextFileTests`: finds `src/` by walking up to `Brushka.slnx`. For every `*Text.resx` of the panel: the Russian file has the same keys and the same placeholders (`{0}`), no value is empty. For every `Text["..."]` in the `.razor` and `.cs` files of a folder, the key exists in that folder's file. A use of `Text[` without a literal fails. Both scans fail when they find nothing.
- [ ] **Step 3: Run them.** Expected: do not compile.
- [ ] **Step 4: Implement.** `NavLink` sets `aria-current` itself. Every page has one `h1` and a `PageTitle`; the router keeps `FocusOnNavigate` on `h1`. `SessionGate` sets `<html lang>` once with `IJSRuntime.InvokeVoidAsync("document.documentElement.setAttribute", "lang", ...)`. The parent's name is rendered as text, never as markup.
- [ ] **Step 5: Run the project.** Expected: pass. `git grep -n "Pages\|Layout" -- src/web/panel` finds no folder or namespace of that name.

### Task 7: Page, styles, and error bar

**Files:**
- Modify: `PANEL/wwwroot/index.html`
- Create: `PANEL/wwwroot/css/panel.css` (page-wide rules and the error bar), `*.razor.css` next to the components that need styles
- Create only if Step 4 shows the need: `PANEL/wwwroot/js/start.js`
- Test: `INT/PanelFileTests.cs`

- [ ] **Step 1: Write the failing tests.**
  - `GetPage_LinksServedFiles_WhenIndexIsServed`: every `src` and stylesheet `href` of the page answers `200` with a body that is not empty; the list contains `themes/light.css`, `css/panel.css`, `Brushka.Web.Panel.styles.css`, and a script under `_framework/`.
  - `GetPage_HasNoInlineCode_WhenIndexIsServed`: no `<script>` with a body, no `<style>`, no `style=` and no `on...=` attribute.
  - `GetPage_SelectsTheme_WhenIndexIsServed`: `<html` has `data-theme="light"`.
- [ ] **Step 2: Run `PanelFileTests`.** Expected: the new tests fail.
- [ ] **Step 3: Implement.** `#app` holds only the product name. `#blazor-error-ui` has the text in English and Russian (each part with its `lang`) and a reload link, and `panel.css` hides it by default. Navigation is fixed at the bottom below 768 px, with `env(safe-area-inset-bottom)`, and at the side from 768 px; the content is never under it. Targets are at least 44 px high through a theme token or a sum of tokens. If no token fits, ask the designer. The current section differs by more than color, for example a bar or a heavier font. Every link, button, and field has a visible `:focus-visible` outline.
- [ ] **Step 4: Check a failed start by hand.** Block `_framework/dotnet*.js` in the browser and reload. If the bar does not appear, add `js/start.js` with `autostart="false"` on the Blazor script: it calls `Blazor.start()` and shows the bar when the promise fails. Repeat the check, also with an exception thrown in a component.
- [ ] **Step 5: Run the integration project.** Expected: pass.

### Task 8: Border tests

**Files:**
- Create: `ARCH/Brushka.Web.ArchitectureTests.csproj` (`Microsoft.NET.Sdk.Razor`, so that planted components can use markup), `ARCH/FolderTable.cs`, `ARCH/FolderRules.cs`, `ARCH/PanelFolderTests.cs`, `ARCH/HostFolderTests.cs`, `ARCH/PlantedViolationTests.cs`, `ARCH/Fixtures/`
- Modify: `src/Brushka.slnx`, `src/web.slnf`, `src/linux.slnf`, `.github/workflows/ci.yml` (own step after "Architecture tests" with `--no-build`)

**Interfaces:**
- Produces: `FolderTable` (root namespace, rows `folder -> allowed folders`, types allowed in the root) and `static IReadOnlyList<string> FolderRules.Violations(Architecture architecture, FolderTable table)`, one readable line per violation (`<type> in <folder> uses <type> in <folder>`).

- [ ] **Step 1: Verify first** that ArchUnitNET sees a component that is used only in markup: two planted features, where `Alpha/AlphaScreen.razor` contains `<BetaCard />` and nothing else of `Beta`. If the dependency is missing, read the compiled code another way (for example `System.Reflection.Metadata`, no new package) and record the reason in ADR-0014. Tell the designer.
- [ ] **Step 2: Write the failing tests.**
  - `Violations_ReportsUse_WhenFeatureUsesOtherFeatureInCode`, `..._WhenFeatureUsesOtherFeatureInMarkup`, `..._WhenHostFolderUsesForbiddenFolder`, `..._WhenUiUsesContracts`.
  - `Violations_ReportsType_WhenFolderIsUnknown` and `..._WhenTypeIsInTheRoot`.
  - `Violations_ReportsNothing_WhenDependenciesAreAllowed`.
  - `Violations_Throws_WhenTableMatchesNoType`.
  - `Violations_ReportsNothing_WhenPanelIsScanned` and `..._WhenHostIsScanned` on the real assemblies.
- [ ] **Step 3: Run them.** Expected: do not compile.
- [ ] **Step 4: Implement.** The panel's rows are the table of ADR-0032, including `Live`, which may be empty. Each folder below `Features` is a row of its own. Allowed in the panel's root: `App`, `Program`, `_Imports`. The host's rows are the table of ADR-0016 with `PanelFiles` using `Csrf` and `Configuration`; allowed in its root: `Program`. Exempt generated types by exact name, as `CodeRules.IsGeneratedLoggingType` does. `Ui` may not use `Brushka.Shared.Contracts`.
- [ ] **Step 5: Run the project, then `Brushka.ArchitectureTests`**, whose project graph rules cover the changed panel project. Expected: pass. When the real panel or host violates a table, fix the code; when that is not possible, ask the designer.
- [ ] **Step 6: Run `dotnet build web.slnf` and `dotnet build linux.slnf`.** Expected: no warnings.

### Task 9: `.razor` files in the inspection gate

- [ ] **Step 1: Plant a violation** in the `@code` block of a component that only InspectCode reports, for example `PossibleMultipleEnumeration` (an `IEnumerable` parameter enumerated twice), and an unused `@using` in the markup. First run `dotnet build web.slnf`: it must pass. A violation that the compiler already refuses, such as an unused private field, proves nothing about the inspection, because warnings are errors.
- [ ] **Step 2: Run the inspection gate.** Expected: it fails, and the report names the `.razor` file and the InspectCode rule of the `@code` violation. If it does not, stop and ask the designer.
- [ ] **Step 3: Remove both, run the gate again.** Expected: pass.
- [ ] **Step 4: Record in ADR-0015** what is reported in `.razor` files and what is not, with the date.

### Task 10: Documentation and scenarios

- [ ] **Step 1: Change the documents** listed in the spec under "Documentation to change". In addition:
  - `csharp-style.md` and ADR-0013: the exception for error records without `IError` also covers the panel.
  - ADR-0016, Session: the provider ends a session after its own limit, by default 90 days in Zitadel v4.22.0 (link to `defaults.yaml`), also with daily use; that a renewal does not extend it was not tested.
  - `src/web` in the layout of `AGENTS.md` stays; the list of commands gains the new test project.
- [ ] **Step 2: Write the scenarios** in `docs/operations/test-scenarios/e2e/web/` in the catalog's format, status `Planned: E15-F03-S01`. `sign-in.md`: remove the paragraph about missing buttons, use the buttons in `WEB-SIG-01` and `WEB-SIG-04`, add creating an account, a cancelled sign-in, and an ended session. New `shell.md`: language by browser, navigation at both widths, source link, service not available and "Try again", unknown address. Add it to the README of the catalog if that lists files.
- [ ] **Step 3: Check** that no changed file contains an em-dash or mentions `docs/superpowers`.

### Task 11: Checks in a browser

Scripts and screenshots go to `.scratch/e09-f01-s01/`. Dev stack, API, and panel host run as in `docs/operations/server-development.md`. Use test accounts only.

- [ ] **Step 1: Chromium**, 360 x 800 with touch and 1440 x 900, `en-US` and `ru-RU`: all five states, the three sections, "Page not found", the error bar. For each: `document.documentElement.scrollWidth` is not larger than the window, no text cut off, no console error, no policy message. With the keyboard only, go through the welcome page and one section: every control is reachable and shows its focus. In a grayscale screenshot the current section is still recognizable.
- [ ] **Step 2: WebKit** with an iPhone profile: the same pages with scripted answers of `/auth/user` and `/api/v1/parents`. WebKit is installed for this check only and is not added to CI.
- [ ] **Step 3: The whole path in Chromium** with real services: create an account (registration page of Zitadel v4.22.0, emailed code from Mailpit, signed in at the panel), sign out, sign in, `WEB-SIG-01` to `WEB-SIG-04`. If the registration page does not open or does not end signed in, stop and ask the designer.
- [ ] **Step 4: The image.** Build `web.Dockerfile` with and without `SOURCE_COMMIT`, run it in the compose profile `web`, open it in English and Russian. Expected: Russian texts for `ru-RU`, no console error, the footer links to `/tree/<commit>` in the first image and to the repository in the second.
- [ ] **Step 5: `dotnet watch`** on the panel host: change a component, the browser shows it.
- [ ] **Step 6: Write the results** into the notes of the story: what was checked, that real Safari stays unverified until the deployment to `dev`, the time of the first load.

### Task 12: Check on the owner's phone and completion

The story is not done without this check. Ask the owner in the developer's session and wait.

- [ ] **Step 1: Ask the owner** to connect the Android phone by USB, turn on USB debugging, accept the PC, and agree to the installation of Google's platform tools (`adb`).
- [ ] **Step 2: Forward the ports:** `adb reverse tcp:5090 tcp:5090`, the same for `8080` and `8025`; `adb forward tcp:9222 localabstract:chrome_devtools_remote`.
- [ ] **Step 3: Open a new tab** at `http://localhost:5090` and work only in it. Never list, read, or close the owner's other tabs. Check loading, welcome page, creating a test account (address in Mailpit, never the owner's), sign-in, the three sections, turning the phone, sign-out, and the time of the first load. Screenshots of this tab only, to `.scratch/`.
- [ ] **Step 4: The owner looks at the panel on the phone** and confirms. Fix what they report and repeat.
- [ ] **Step 5: Clean up:** sign out, close the tab, `adb reverse --remove-all`, `adb forward --remove-all`.
- [ ] **Step 6: Write the section** "Check the panel on an Android phone" in `docs/operations/server-development.md` from what really worked, and the result into the story's notes, without personal data or the phone's serial number.
- [ ] **Step 7: Definition of done** (`.agents/workflow.md`): `dotnet build Brushka.slnx`, tests of `web.slnf` and `server.slnf`, both architecture test projects, the inspection gate, `dotnet csharpier check .`, the license check of `docs/operations/local-development.md`. Set the story to `Done`. Name in the PR why the commit is parsed in three places.
