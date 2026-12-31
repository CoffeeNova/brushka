# Web panel e2e harness Implementation Plan

Story: E15-F03-S01
Communication: branch `comm/e15-f03-s01` (local, not pushed), file `communication.md`, script `.agents/scripts/story-comm.sh`

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Run the web scenarios `WEB-SIG-01` to `07` and `WEB-SHL-01` to `05` every night in Chromium against the built panel host, API, and Zitadel.

**Architecture:** Helpers that both suites need move from `Brushka.Server.E2ETests` into the library `Brushka.E2ETests.Support`. A new project `Brushka.Web.E2ETests` drives the panel at `http://localhost:5090`. One workflow job with a matrix runs each suite on a runner and stack of its own.

**Tech Stack:** .NET 11, NUnit, Shouldly, NSubstitute, Playwright for .NET 1.66.0 (already referenced), Docker Compose, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-31-web-panel-e2e-harness-design.md`

## Global Constraints

- Start only when E09-F07-S01 and E09-F06-S01 are in `origin/main` (Task 1).
- No production code change, no limit or lifetime change for a test, no new package.
- The projects reference no product project.
- Scenario tests run only with `E2E_RUN=true`, one after another (`[assembly: NonParallelizable]`).
- Names: scenario ID, then `Method_Outcome_WhenCondition`. One act per test.
- Messages, logs, and exceptions never contain a token, a code, a cookie value, or an email. A record that holds one overrides `ToString`.
- The panel address is `http://localhost:5090` and has no setting.
- Read `.agents/rules/csharp.md`, `csharp-style.md`, `tests.md`, and `deploy.md` before the first edit. Run `dotnet` from `src/`.
- `docs/superpowers/` is never linked or mentioned outside itself.
- The dev stack on this PC is shared. Tell the owner before each run with `E2E_RUN=true`, and run one suite at a time.

## Review Focus

- The API does not come back after `WEB-SHL-04` fails or times out: every later test would fail for a wrong reason. Expected: it is always started again. Test in Task 2 (`ServiceOutage`).
- The early sign-in for `WEB-SIG-03` fails: only `WEB-SIG-03` fails, with that error, and the other tests run. Test in Task 6.
- Writing a screenshot or trace fails: the test's own failure stays visible and the browser context is closed. Test in Task 4.
- The panel host is not running, but the rest of the stack is: the message names `http://localhost:5090/health/ready`. Test in Task 3.
- The image was built without `SOURCE_COMMIT`: locally inconclusive with the reason, in GitHub Actions a failure. Test in Task 7.

## File Structure

```
src/tests/e2e/Brushka.E2ETests.Support/
  Login/    LoginV2, LoginPageState, PasswordPacer, SecondResponseWatch, ClientPageWatch, ClientNavigationWatch, TestAccounts
  Mail/     Mailpit, MailMessage
  Stack/    ComposeStack, ProcessRunner, Polling, RepositoryPaths, ServiceOutage, StackRequirement, Reachability, StackAddresses, ClientAddress, Chromium, Cleanup
src/tests/e2e/Brushka.Web.E2ETests/
  Browsing/   PanelBrowser, PanelPage, PanelReply, FailureEvidence
  Parents/    PanelParent
  Checks/     tests of the helpers, need no stack
  Scenarios/  PanelStack, PanelStackProbe, PanelTest, AgedSession, SourceCommit, SignInTests, SessionTests, SignOutTests, ShellTests, ApiOutageTests
```

---

### Task 1: Take over the merged panel stories

**Files:** none, except merge results.

- [ ] **Step 1:** Run `git fetch origin` and `gh pr list --state merged --search "E09-F07-S01"`, the same for `E09-F06-S01`. Expected: a merged PR for each. If one is missing, stop and tell the owner.
- [ ] **Step 2:** Merge `origin/main` into `test/e15-f03-s01-web-panel-e2e-harness`.
- [ ] **Step 3:** Read `docs/operations/test-scenarios/e2e/web/sign-in.md` and `shell.md` again. Their merged wording wins over the expectations written in Tasks 5 to 7. Known: a new text in `WEB-SHL-04`, and `WEB-SIG-07` deletes the session cookie and uses a screen. Check what `/family` and `/devices` show for a parent without a family. When a scenario needs a family, add `PanelPage.CreateFamily(string name, CancellationToken cancellationToken)`, which fills the panel's own form. A contradiction with the spec goes to the channel.
- [ ] **Step 4:** Run `dotnet build linux.slnf`. Expected: no warnings, no errors.

### Task 2: Shared library

**Files:**
- Create: `src/tests/e2e/Brushka.E2ETests.Support/Brushka.E2ETests.Support.csproj` and the files listed under File Structure
- Modify: `src/tests/e2e/Brushka.Server.E2ETests/**` (moved types leave, `using` lines change), `src/Brushka.slnx`, `src/linux.slnf`
- Test: existing helper tests in `Brushka.Server.E2ETests` (`Login/*Tests.cs`, `Mail/MailpitTests.cs`, `Checks/*`)

**Interfaces (Produces):** all types `internal`, namespaces `Brushka.E2ETests.Support.Login`, `.Mail`, `.Stack`; `InternalsVisibleTo` for `Brushka.Server.E2ETests`, `Brushka.Web.E2ETests`, and `DynamicProxyGenAssembly2`.
- `LoginV2(IPage page, PasswordPacer pacer, TimeSpan? secondPostTimeout = null)`: members as today without `Open(AuthorizationRequest, ...)`; callers use `Navigate(request.Url, cancellationToken)`.
- `TestAccounts.Password` (`"Maple7tree"`) and `TestAccounts.NewEmail()`, moved out of `Accounts`.
- `ServiceOutage.Begin(Func<CancellationToken, Task> stop, Func<CancellationToken, Task> start)`: `ProviderOutage` renamed, same behavior.
- `ComposeStack.Stop`, `Start`, `ReadFile` as today, and `Task<string> ReadLogs(string service, CancellationToken cancellationToken)`.
- `Reachability.FindProblem(Uri uri, HttpClient http, CancellationToken cancellationToken)` returns `Task<string?>`: today's private `StackProbe.Unavailable`. `Reachability.Discovery(Uri authority)` returns `Uri`.
- `StackAddresses(Uri Authority, Uri Mailpit, Uri Api)` with `static StackAddresses Read(IConfiguration configuration)`: keys and defaults of `E2ESettings`. `E2ESettings` gets its addresses from it.
- `ClientAddress.Origin` (`"http://localhost:5090"`) and `ClientAddress.IsClientUrl(string url)`, moved out of `E2ESettings`.
- `Chromium.Install()`: today's `E2EStack.StartBrowserInstall`.
- `StackRequirement.Require(string? unavailableReason)`: the branching of today's `E2EStack.Require()` (inconclusive, or a failure when `GITHUB_ACTIONS` is `true`), moved here; `E2EStack.Require()` calls it. `static void Apply(StackDecision decision, string reason)` is its part that acts on a decision.
- `StackRequirement` (the rest) with `StackDecision`, `Polling`, `ProcessRunner`, `RepositoryPaths`, `Cleanup`: moved unchanged.

- [ ] **Step 1:** Record the baseline: `dotnet test --project tests/e2e/Brushka.Server.E2ETests/Brushka.Server.E2ETests.csproj` without `E2E_RUN`. Note the numbers of passed and inconclusive tests.
- [ ] **Step 2:** Create the project. It sets `IsTestProject`, `EnableNUnitRunner`, and `IsTestingPlatformApplication` to `false` and `OutputType` to `Library`. Packages: `Microsoft.Playwright`, `Microsoft.Extensions.Configuration.EnvironmentVariables`. Add it to `Brushka.slnx` (folder `/tests/e2e/`) and `linux.slnf`, not to `server.slnf` or `web.slnf`.
- [ ] **Step 3:** Move the types with `git mv`, so that the history stays. Rename `ProviderOutageCheckTests` to `ServiceOutageTests` and its `StartsProvider` test names to `StartsService`. The four tests keep their assertions.
- [ ] **Step 4:** `ComposeStack` passes `--profile web` before each command, because `api` and `web` belong to profiles and compose does not know them otherwise. `ReadLogs` runs `logs --no-color <service>`.
- [ ] **Step 5:** Run the command of Step 1. Expected: the same numbers as the baseline.
- [ ] **Step 6:** Run `dotnet test --solution linux.slnf --list-tests`. Expected: no error, and `Brushka.E2ETests.Support` is not run as a test application.

### Task 3: Web project and stack check

**Files:**
- Create: `src/tests/e2e/Brushka.Web.E2ETests/Brushka.Web.E2ETests.csproj`, `Scenarios/PanelStack.cs`, `Scenarios/PanelStackProbe.cs`
- Modify: `src/Brushka.slnx`, `src/linux.slnf`
- Test: `Checks/PanelStackProbeTests.cs`

**Interfaces:**
- Consumes: `Reachability`, `StackAddresses`, `StackRequirement`, `Chromium`, `PasswordPacer`, `Mailpit`, `ComposeStack`, `ServiceOutage`.
- Produces: `PanelStackProbe.FindUnavailableReason(StackAddresses addresses, HttpClient http, CancellationToken cancellationToken)` returns `Task<string?>`. `PanelStack` (public `[SetUpFixture]` in the namespace `Brushka.Web.E2ETests.Scenarios`) with internal static `Require()`, `Playwright`, `Browser`, `Pacer`, `Mail`, and `Task<ServiceOutage> StopApi()`.

- [ ] **Step 1: Write the failing tests** with a scripted `HttpMessageHandler`, as `StackProbeTests` does:

```csharp
FindUnavailableReason_NamesPanelHost_WhenPanelHostIsNotReady      // port 5090 answers 503: reason contains "http://localhost:5090/health/ready"
FindUnavailableReason_NamesApi_WhenApiIsNotReady                  // port 5081 answers 503: reason contains "http://localhost:5081/health/ready"
FindUnavailableReason_ReturnsNull_WhenServicesAreAvailable
```

- [ ] **Step 2:** Run them. Expected: they fail to compile, because the type is missing.
- [ ] **Step 3:** Implement. Order of the checks: provider, Mailpit, API, panel host. No client secret is read. `PanelStack.Require()` calls `StackRequirement.Require` with its reason. `StopApi` stops `api`; the start waits until `/health/ready` answers. The project goes into the same solution files as in Task 2.
- [ ] **Step 4:** Run the tests. Expected: PASS.

### Task 4: Browser, evidence, and panel page

**Files:**
- Create: `Browsing/PanelBrowser.cs`, `Browsing/PanelPage.cs`, `Browsing/PanelReply.cs`, `Browsing/FailureEvidence.cs`, `Scenarios/PanelTest.cs`
- Test: `Checks/FailureEvidenceTests.cs`

**Interfaces (Produces):**
- `FailureEvidence(string? folder, string testName)`: `Task Start(IBrowserContext context)`, `Task Save(IBrowserContext context, IPage page, TestOutcome outcome)` with `enum TestOutcome { Passed, Failed }`. `const string FolderVariable = "E2E_EVIDENCE_DIR"`.
- `PanelBrowser : IAsyncDisposable`: `static Task<PanelBrowser> Open(IBrowser browser, PasswordPacer pacer, FailureEvidence evidence, BrowserNewContextOptions? options = null)`, `static Task<PanelBrowser> OpenProfile(string profileFolder, PasswordPacer pacer, FailureEvidence evidence)`, properties `PanelPage Panel`, `LoginV2 Login`, `IBrowserContext Context`. Defaults: `Locale = "en-US"`, `ViewportSize` 1440 x 900.
- `PanelPage`: `Open(string path)`, `PressSignIn()`, `PressCreateAccount()`, `PressSignOut()`, `WaitForAddress(string pathAndQuery)`, `Task<PanelReply> Send(HttpMethod method, string path)`, `Task<IReadOnlyList<PanelReply>> SendTogether(IReadOnlyList<string> paths)`, `Task<IReadOnlyList<BrowserContextCookiesResult>> SessionCookies()`, `IPage Page`.
- `PanelReply(int Status, string Content)`; `ToString` returns the type name.
- `PanelTest` (abstract, public): `[SetUp]` calls `PanelStack.Require()`; `Task<PanelBrowser> NewBrowser(BrowserNewContextOptions? options = null)`; `Task<PanelBrowser> NewProfileBrowser(string profileFolder)` does the same over `PanelBrowser.OpenProfile`; `void Adopt(PanelBrowser browser)` takes over a browser that the test did not open; `[TearDown]` saves the evidence of every browser that is still open, adopted ones too, and disposes them with `Cleanup.DisposeAll`. `PanelBrowser.DisposeAsync` does nothing the second time.

- [ ] **Step 1: Write the failing tests** with substitutes for `IBrowserContext`, `ITracing`, and `IPage`:

```csharp
Save_WritesTraceAndScreenshot_WhenTestFailed       // StopAsync gets a Path below the folder that contains the test name; ScreenshotAsync gets FullPage = true
Save_WritesNothing_WhenTestPassed                  // StopAsync without a Path, no ScreenshotAsync
Start_RecordsNothing_WhenFolderIsNotSet            // no StartAsync
Save_StillWritesTrace_WhenScreenshotFails          // ScreenshotAsync throws PlaywrightException: no exception, StopAsync with a Path
Save_DoesNotThrow_WhenTraceFails                   // StopAsync throws PlaywrightException: no exception
Save_ReplacesInvalidCharacters_WhenTestHasArguments  // name `X("ru-RU","ru")`: file name without quotes
```

- [ ] **Step 2:** Run them. Expected: they fail to compile.
- [ ] **Step 3:** Implement. Tracing options: `Screenshots = true`, `Snapshots = true`, `Sources = false`. Two browsers of one test get different file names (a counter). A failed write is reported with `TestContext.Out` by exception type only. `Send` and `SendTogether` run `fetch` in the page with `X-CSRF: 1`; `SendTogether` starts all requests before it awaits one, `/api/v1/parents` as `POST` and `/auth/user` as `GET`. `SessionCookies` returns the cookies whose name starts with `__Host-Http-brushka`. Elements are found with `GetByRole` and their English names.
- [ ] **Step 4:** Run the tests. Expected: PASS.

### Task 5: Parents and sign-in scenarios

**Files:**
- Create: `Parents/PanelParent.cs`, `Scenarios/SignInTests.cs`, `Scenarios/SignOutTests.cs`

**Interfaces:**
- Consumes: Task 4, `LoginV2.TryRegister`, `EnterCode`, `EnterLoginName`, `SubmitPassword`, `ChooseAccount`, `ReadState`, `Mailpit`, `TestAccounts`.
- Produces: `PanelParent(string Email)` (`ToString` returns the type name) with `static Task<PanelParent> SignUp(PanelBrowser browser, string path, CancellationToken cancellationToken)`, which leaves the browser signed in at `path`, and `Task SignIn(PanelBrowser browser, CancellationToken cancellationToken)`, which continues on the provider's page after `PressSignIn`.

- [ ] **Step 1:** Write the tests. `SignInTests`:

```csharp
WEB_SIG_01_GetUser_Returns401_WhenSignedOut
WEB_SIG_01_OpenSection_ShowsWelcomePage_WhenSignedOut            // "/devices" stays, heading "Welcome to Brushka"
WEB_SIG_01_SignIn_ReturnsToSection_WhenPasswordIsCorrect
WEB_SIG_05_CreateAccount_ReturnsToSection_WhenCodeIsEntered      // "/rules", name E2E; LoginV2.Register, not the tolerant setup
WEB_SIG_06_GoBack_ShowsWelcomePage_WhenSignInIsLeft              // no element with role alert or class message
WEB_SIG_06_ProviderRefusal_ShowsMessage_WhenSignInFails          // open "/signin-oidc?error=access_denied": "/?signIn=failed", "The sign-in did not work. Try again."
WEB_SIG_06_SignIn_OpensFamily_WhenEarlierSignInFailed            // "/family", no message
```

  Assertions of the sign-in test of `WEB-SIG-01`, after the parent was created in another browser:

```csharp
user.Status.ShouldBe(200);
user.Content.ShouldBe("""{"name":"E2E"}""");
account.Status.ShouldBeInRange(200, 299);                 // POST /api/v1/parents
cookies.ShouldNotBeEmpty();
cookies.ShouldAllBe(cookie => cookie.HttpOnly && cookie.Secure && cookie.SameSite == SameSiteAttribute.Strict);
// Expires of every cookie is 14 days after now, tolerance 5 minutes
hasTokenInScriptStorage.ShouldBeFalse();                  // document.cookie, localStorage, sessionStorage: no "__Host-Http-brushka", no "eyJ"
```

  `SignOutTests`:

```csharp
WEB_SIG_04_SignOut_EndsSession_WhenSignedIn                      // "/", welcome page without message, no session cookie, GET /auth/user 401
WEB_SIG_04_SignIn_AsksForPassword_WhenParentSignedOut            // ReadState path "/ui/v2/login/accounts"; after ChooseAccount "/ui/v2/login/password"
```

- [ ] **Step 2:** Implement `PanelParent`. `SignUp` opens `path`, presses "Create account", and registers with the first name `E2E`. When `TryRegister` returns `false`, it opens `path` again, signs in with the created user, and continues on the code page (the reason is in the notes of E15-F02-S01).
- [ ] **Step 3:** Start the stack from `src/` (tell the owner first), then copy the main checkout's `deploy/compose/.env` into this worktree:

```
dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs -- init
docker compose --env-file <main checkout>/deploy/compose/.env -f ../deploy/compose/docker-compose.dev.yml -f ../deploy/compose/docker-compose.e2e.yml up -d --wait --build
dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs -- apply
docker compose --env-file <main checkout>/deploy/compose/.env -f ../deploy/compose/docker-compose.dev.yml -f ../deploy/compose/docker-compose.e2e.yml --profile web up -d --wait --build
```

- [ ] **Step 4:** Run `dotnet test --project tests/e2e/Brushka.Web.E2ETests/Brushka.Web.E2ETests.csproj -e E2E_RUN=true --filter "Name~WEB_SIG"`. Expected: PASS. To see that the tests can fail, stop `web`: they become inconclusive and name port 5090.

### Task 6: Session scenarios

**Files:**
- Create: `Scenarios/SessionTests.cs`, `Scenarios/AgedSession.cs`
- Modify: `Scenarios/PanelStack.cs`
- Test: `Checks/AgedSessionTests.cs`

**Interfaces (Produces):** `AgedSession(Func<CancellationToken, Task<PanelBrowser>> signIn, TimeProvider time)`: `Task Begin(CancellationToken cancellationToken)` signs in and remembers the time or the exception, and never throws; `Task<PanelBrowser> WaitUntilRenewalIsDue(CancellationToken cancellationToken)`. `PanelStack.AgedSession`, begun as the last step of the stack setup and disposed with it. Its browser has a `FailureEvidence` of its own, named `WEB_SIG_03`, so its trace starts with the sign-in.

- [ ] **Step 1: Write the failing helper tests** with `FakeTimeProvider`:

```csharp
Begin_DoesNotThrow_WhenSignInFails
WaitUntilRenewalIsDue_ThrowsSignInError_WhenSignInFailed     // the original exception is the inner exception
WaitUntilRenewalIsDue_Waits_WhenSessionIsYoung               // not completed at 10 min 29 s, completed at 10 min 30 s
WaitUntilRenewalIsDue_Throws_WhenSessionIsTooOld             // age over 14 min: the message says that the run took too long
```

- [ ] **Step 2:** Run them, expected: they fail to compile. Implement, run again, expected: PASS.
- [ ] **Step 3:** Write the scenario tests:

```csharp
WEB_SIG_02_OpenPanel_KeepsSession_WhenBrowserRestarted           // NewProfileBrowser twice on one temporary folder, the first one closed by the test, GET /auth/user 200; the folder is deleted afterwards
[CancelAfter(900_000)]
WEB_SIG_03_ParallelRequests_KeepSession_WhenRenewalIsDue
WEB_SIG_07_LostSession_ShowsWelcomePage_WhenPanelIsOpen          // merged wording of the scenario; "Your session has ended, sign in again.", "/devices", no request to localhost:8080
WEB_SIG_07_SignIn_ReturnsToSection_WhenSessionWasLost            // the provider session still exists, so no password step is expected
```

  `WEB_SIG_03`: `SendTogether` with 20 paths, ten times `/auth/user` and ten times `/api/v1/parents`, twice. No page load before it. The test calls `Adopt` with the browser as soon as `WaitUntilRenewalIsDue` returns it.

```csharp
first.ShouldAllBe(reply => reply.Status >= 200 && reply.Status < 300);
second.ShouldAllBe(reply => reply.Status >= 200 && reply.Status < 300);
isCookieChanged.ShouldBeTrue();                          // compared as Boolean, never printed
// Expires is 14 days after now, tolerance 5 minutes
(renewalsAfter - renewalsBefore).ShouldBe(1);            // matches of "Outbound POST /oauth/v2/token to .+ returned" in ComposeStack.ReadLogs("web")
```

- [ ] **Step 4:** Run the suite with `E2E_RUN=true` and `--filter "Name~WEB_SIG"`. Expected: PASS, with a wait of up to 10.5 minutes.

### Task 7: Shell scenarios

**Files:**
- Create: `Scenarios/ShellTests.cs`, `Scenarios/ApiOutageTests.cs`, `Scenarios/SourceCommit.cs`
- Modify: `deploy/compose/docker-compose.e2e.yml`
- Test: `Checks/SourceCommitTests.cs`

**Interfaces (Produces):** `SourceCommit.Decide(string? commit, string? gitHubActions)` returns `StackDecision`: `Run` for 40 lowercase hexadecimal characters, else `Fail` when `gitHubActions` is `"true"`, else `Skip`. The `WEB-SHL-03` tests pass the result to `StackRequirement.Apply`.

- [ ] **Step 1:** Write `SourceCommitTests` for the three results and for a short commit, run them (they fail to compile), implement, run again (PASS).
- [ ] **Step 2:** Add to the overlay, and name the web suite in its head comment:

```yaml
  web:
    build:
      args:
        SOURCE_COMMIT: ${SOURCE_COMMIT:-}
```

- [ ] **Step 3:** Write the scenario tests:

```csharp
[TestCase("ru-RU", "ru", "Войти")]
[TestCase("en-US", "en", "Sign in")]
[TestCase("fr-FR", "en", "Sign in")]
WEB_SHL_01_OpenPanel_UsesBrowserLanguage_WhenSignedOut            // <html lang> and the name of the sign-in button; take the Russian text from ShellText.ru.resx
WEB_SHL_02_OpenStart_ShowsBottomNavigation_WhenWindowIsPhone      // 360 x 800: "/family"; navigation box ends at the lower edge and is as wide as the window; links Family, Devices, Rules
WEB_SHL_02_OpenSection_MarksOnlyItsLink_WhenNavigating            // 360 x 800: "/devices", "/rules"; one link with aria-current="page"; scrollWidth <= clientWidth on all three
WEB_SHL_02_OpenSection_ShowsSideNavigation_WhenWindowIsWide       // 1440 x 900: navigation box is left of the content box
WEB_SHL_03_OpenPanel_LinksToBuiltCommit_WhenSignedOut             // https://github.com/CoffeeNova/brushka/tree/<SOURCE_COMMIT>
WEB_SHL_03_OpenSection_LinksToBuiltCommit_WhenSignedIn            // all three sections
WEB_SHL_04_OpenSection_ShowsUnavailablePage_WhenApiIsStopped      // merged text; "/devices"; no request to localhost:8080
WEB_SHL_04_TryAgain_ShowsSection_WhenApiRunsAgain                 // no password step
WEB_SHL_05_OpenUnknownAddress_ShowsNotFoundPage_WhenSignedIn      // "/no-such-page", "Page not found"
WEB_SHL_05_FollowStartLink_OpensFamily_WhenAddressIsUnknown       // "/family"
```

  The outage tests sign up before `StopApi`, hold it with `await using`, and have `[CancelAfter(300_000)]`. If `docker compose start api` refuses because of the finished `migrate`, ask on the channel.
- [ ] **Step 4:** Set `SOURCE_COMMIT` to `git rev-parse HEAD`, start the stack again with `--build` as in Task 5, and run the whole web suite with `E2E_RUN=true`. Expected: PASS, no inconclusive test.
- [ ] **Step 5:** Stop `web` (`--profile web stop web`) and run the whole server suite with `E2E_RUN=true`. Expected: PASS.

### Task 8: Workflow

**Files:** Modify `.github/workflows/e2e.yml`

- [ ] **Step 1:** Rename the workflow to `E2E`. Leave the cron line untouched. Turn the job into a matrix:

```yaml
jobs:
  suite:
    name: ${{ matrix.name }} e2e
    runs-on: ubuntu-latest
    timeout-minutes: 60
    strategy:
      fail-fast: false
      matrix:
        include:
          - name: Server
            suite: server
            project: Brushka.Server.E2ETests
            profile: api
            test-minutes: 45
          - name: Web
            suite: web
            project: Brushka.Web.E2ETests
            profile: web
            test-minutes: 30
    env:
      COMPOSE_FILE: deploy/compose/docker-compose.dev.yml:deploy/compose/docker-compose.e2e.yml
      SOURCE_COMMIT: ${{ github.sha }}
```

- [ ] **Step 2:** Use the matrix values in the build, Chromium, start (`Start the services under test`), and test steps. Add `Wait for the panel host` (`http://localhost:5090/health/ready`, same `curl` options) with `if: matrix.suite == 'web'`. Set `E2E_EVIDENCE_DIR: ${{ github.workspace }}/e2e-evidence` on the test step.
- [ ] **Step 3:** Collect logs with `--profile web`. The list of services gets `web`; for the server suite its file is empty. Artifact names: `service-logs-${{ matrix.suite }}` and, for the web suite only, `browser-evidence` from `e2e-evidence` with `if-no-files-found: ignore`, both 7 days, both on `failure() || cancelled()`, both with the pinned `upload-artifact` of the file. A comment says why traces may be public: the accounts and cookies in them belong to a stack that ends with the runner.
- [ ] **Step 4:** After the PR is open, add a temporary commit with a `pull_request` trigger and one deliberately failing web test. Expected: `Server e2e` is green, `Web e2e` is red, and `browser-evidence` has a screenshot and a trace that opens in the Trace Viewer. Remove the failing test, expected: both jobs are green. Then revert the trigger. The final diff contains neither.

### Task 9: Documentation and final checks

**Files:** Modify `docs/operations/test-scenarios/e2e/README.md`, `web/*.md`, `docs/operations/server-development.md`, `docs/architecture/deployment.md`, `docs/operations/test-scenarios/manual-regression.md` (only if its web row no longer fits), `docs/backlog/epics/E15-e2e-scenarios.md`, `docs/backlog/README.md`, `docs/architecture/decisions/0014-clean-architecture-modules.md`, `.agents/rules/tests.md`, `AGENTS.md`

- [ ] **Step 1: Scenarios.** Status `Automated: <test names>` for the 12. Every remaining `Planned: E15-F03-S01` becomes `Planned: E15-F03-S02`. The README names the web project and the job `Web e2e`, and its section "Environment" lists the panel host image and says that each suite has a stack of its own.
- [ ] **Step 2: Backlog.** E15-F03-S01: criterion 3 and the dependencies as in the spec's section Documentation, status `Done`, notes with the decisions that last: why the suites do not share a stack, evidence only for failures and why it may be public, the real wait of `WEB-SIG-03`. New story E15-F03-S02 "Family and device scenarios of the panel", M1, `Todo`, depends on E15-F03-S01, E09-F07-S01, E09-F06-S01; criterion: every scenario planned for it is automated and its status updated. README: the story after E15-F03-S01 in the web track, M1 count plus one.
- [ ] **Step 3: Guide.** `server-development.md`: section for the web suite with the commands of Task 5 (`SOURCE_COMMIT` in bash and PowerShell), run time as measured, `WEB-SHL-04` stops the API, `web` must be stopped for the server suite, one suite at a time, `E2E_EVIDENCE_DIR` and that it must never be set for a stack with real accounts. Section "Nightly run": the name `E2E`, both jobs, all artifacts. `docs/architecture/deployment.md`: its text about the workflow `Server e2e` gets the new name, both suites, and the browser evidence.
- [ ] **Step 4: Rules.** ADR-0014, Solution filters: `server.slnf` and `web.slnf` leave out both e2e projects and their library, `linux.slnf` keeps them. `tests.md`: a section for `e2e/Brushka.E2ETests.Support/` with the moved helpers, one for `e2e/Brushka.Web.E2ETests/`, and corrected names in the server section. `AGENTS.md`: the command of the web suite.
- [ ] **Step 5: Final checks** from `src/`, read the output of each: `dotnet csharpier check .`, `dotnet build linux.slnf`, `dotnet test --solution linux.slnf`, both architecture test projects, `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: no warning, no failure.
- [ ] **Step 6:** `git grep -n "Planned: E15-F03-S01" -- docs ':!docs/superpowers'` and `git grep -n "ProviderOutage\b" -- src .agents` show nothing outdated.
