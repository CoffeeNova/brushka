# Family, device, and rules scenarios of the panel: Implementation Plan

Story: E15-F03-S02
Communication: comm/e15-f03-s02

The channel is local (this clone and its worktrees), the file is `communication.md`, the script `.agents/scripts/story-comm.sh`.

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Automate `WEB-FAM-01` to `07`, `WEB-DEV-01` to `10`, and `WEB-RUL-01` to `04` in `Brushka.Web.E2ETests`.

**Architecture:** A fixture signs a parent up once and keeps the browser's session at the provider. Every test opens an empty browser with that state and signs in without a password. Setup that a scenario does not check goes through the panel host with `fetch` from the signed-in page. The API client and the simulated PC move from the server suite into `Brushka.E2ETests.Support`.

**Tech Stack:** NUnit, Shouldly, NSubstitute, Playwright for .NET, Docker Compose. No new package.

**Spec:** `docs/superpowers/specs/2027-01-02-web-family-and-device-e2e-design.md`

## Global Constraints

- Start only when E09-F03-S01 (PR #113) is in `origin/main`. Merge `origin/main` into the story branch, then read `web/family.md`, `web/devices.md`, and `web/rules.md` again. If the merged wording or texts contradict this plan, ask on the channel.
- No change of production code. If a scenario fails because the product is wrong, ask on the channel.
- Read `.agents/rules/csharp.md`, `csharp-style.md`, and `tests.md` before writing code.
- Test name: scenario ID with underscores, then `Method_Outcome_WhenCondition`. One act per test. No test depends on another or on the order.
- No pairing code, token, cookie, or email in any output. Compare them as Booleans with a neutral message.
- Wait for addresses only with `PanelPage.WaitForAddress`.
- Every test that stops a service has `[CancelAfter(300_000)]`.
- Run `dotnet` from `src/`. Tell the owner before a run against the dev stack; it is shared. Setup: `docs/operations/server-development.md`, Run the web e2e tests.
- Run one area with `dotnet test --project tests/e2e/Brushka.Web.E2ETests/Brushka.Web.E2ETests.csproj -e E2E_RUN=true --filter "Name~WEB_FAM"`.

## Review Focus

- Playwright fails while it types or opens a pairing code: the message must not hold the code (Task 2, `PanelPageTests`).
- A request with a body is printed by a failed assertion: the text must not hold the body (Task 2, `PanelRequestTests`).
- The saved provider session is used by a second and a third browser: each must sign in without a password (Task 3, step 1).
- A test fails during the outage of the provider: Zitadel must run again for the next test. `ServiceOutage` covers it and `ServiceOutageTests` prove it; Task 5 must use `await using`.
- The test runs when the day changes in the browser's time zone: `WEB-DEV-07` can fail around 15:00 UTC (midnight in Tokyo). Accepted without a test: the nightly run starts at 02:17 UTC.

---

### Task 1: Move the API client and the simulated PC into the shared library

**Files:**
- Move: `src/tests/e2e/Brushka.Server.E2ETests/Api/**` to `src/tests/e2e/Brushka.E2ETests.Support/Api/`, namespaces `Brushka.E2ETests.Support.Api` and `.Api.Models`
- Move: `Devices/SimulatedPc.cs`, `DeviceAssertion.cs`, `ProviderReply.cs`, `UserCodes.cs` to `Brushka.E2ETests.Support/Devices/`, namespace `Brushka.E2ETests.Support.Devices`
- Create: `Brushka.E2ETests.Support/Devices/ReportedAccount.cs`, `Brushka.E2ETests.Support/Api/PolicyBodies.cs`
- Modify: `Brushka.E2ETests.Support/Stack/ServiceOutage.cs`; in `Brushka.Server.E2ETests/Scenarios/`: `DeviceAccountSteps.cs`, `SyncSteps.cs`, `PolicySteps.cs`, `E2EStack.cs`, and the `using` lines of everything that used the moved types
- Stay in the server project: `AccessTokenClaims`, `ExpiringPairing`, and all tests in `Checks/`

**Interfaces, produced:**

```csharp
// SimulatedPc: both use AccessToken(cancellationToken) and return the reply as it is
public Task<ApiReply> ReportAccounts(object[] accounts, CancellationToken cancellationToken); // PUT ApiPaths.CurrentDeviceAccounts { accounts }
public Task<ApiReply> Sync(object[] intervals, CancellationToken cancellationToken);          // POST ApiPaths.CurrentDeviceSync { intervals }

internal sealed record ReportedAccount(string Sid, string DisplayName, bool IsAdmin = false); // ToString gives only the type name

internal static class PolicyBodies
{
    public const string Monday = "monday";
    public static object EveryDay(int? shared, params IEnumerable<(Guid DeviceId, int EveryDay)> devices);
}

// ServiceOutage: stops the service "zitadel", starts it again, and waits for the discovery document
public static Task<ServiceOutage> OfProvider(Uri authority, HttpClient http);
```

- [ ] **Step 1:** Merge `origin/main`. Run `git grep -n "^Status: Planned: E15-F03-S02" -- docs ':!docs/superpowers'`. Expected: 21 scenarios in `family.md`, `devices.md`, `rules.md`. More or fewer: ask on the channel.
- [ ] **Step 2:** Write the failing tests in `Brushka.Server.E2ETests/Checks/SimulatedPcTests.cs`. A scripted handler answers the start, the poll with an identity, the token request, and the device call:
  - `ReportAccounts_SendsAccountsWithDeviceToken_WhenPcIsPaired`: the recorded request is `PUT /api/v1/devices/me/accounts` with the bearer token of the scripted provider and the body `{"accounts":[{"sid":"S-1","displayName":"Masha","isAdmin":true}]}`.
  - `Sync_SendsIntervalsWithDeviceToken_WhenPcIsPaired`: `POST /api/v1/devices/me/sync`, body `{"intervals":[]}`.
  - Add `new ReportedAccount(Secret, Secret)` to `SecretRecordTests`.
- [ ] **Step 3:** Run `dotnet build linux.slnf`. Expected: fails, the members do not exist.
- [ ] **Step 4:** Move with `git mv`, add the members. `DeviceAccountSteps.Account` returns a `ReportedAccount`, `DeviceAccountSteps.Report` and `SyncSteps.Sync` call the PC, `PolicySteps.Body` and `PolicySteps.Monday` go away in favor of `PolicyBodies`, and `E2EStack.StopProvider` calls `ServiceOutage.OfProvider`.
- [ ] **Step 5:** Run `dotnet test --solution linux.slnf`. Expected: green, scenarios inconclusive. `git diff` shows no changed assertion in `Brushka.Server.E2ETests/Scenarios/`.
- [ ] **Step 6:** Commit: `refactor: Move the simulated PC and the API client into the e2e library`.

### Task 2: Requests, watches, and pairing codes in the browser

**Files:**
- Modify: `src/tests/e2e/Brushka.Web.E2ETests/Browsing/PanelRequest.cs`, `PanelPage.cs`
- Create: `Browsing/RequestWatch.cs`; `Checks/PanelRequestTests.cs`, `Checks/PanelPageTests.cs`
- Delete: `Browsing/PanelReply.cs`, `Checks/PanelReplyTests.cs` (covered by `ApiReplyTests`), `Browsing/ProviderRequestWatch.cs`
- Modify: every scenario that used the deleted types. Statuses become `HttpStatusCode`.

**Interfaces, produced:**

```csharp
internal sealed record PanelRequest(HttpMethod Method, string Path)
{
    public object? Body { get; init; }     // sent as JSON with the web defaults
    public string? IfMatch { get; init; }
    // ToString: "{Method} {Path}"
}

// PanelPage
public Task<ApiReply> Send(HttpMethod method, string path);
public Task<ApiReply> Send(PanelRequest request);
public Task<IReadOnlyList<ApiReply>> SendTogether(IReadOnlyList<PanelRequest> requests);
public Task WaitForHeading(string text, int level = 1); // exists; gets the level
public Task Press(string button);                  // by role and exact name
public Task Follow(string link);                   // by role and exact name
public Task Fill(string label, string value);      // by exact label
public Task<string> ReadField(string label);
public ILocator Section(string heading);           // the <section> whose level 2 heading has exactly this name
public Task EnterPairingCode(string code);
public Task OpenPairingLink(string code);          // /devices/add?code=
public Task<bool> ShowsPairingCode(string code);   // the element .code has exactly this text
public Task<bool> HasPairingCode(string code);     // the code field has exactly this value

// Replaces ProviderRequestWatch
internal sealed class RequestWatch : IDisposable
{
    public static RequestWatch ToProvider(IPage page, Uri authority);
    public static RequestWatch ToApi(IPage page);                                  // every path below /api/
    public static RequestWatch ToApi(IPage page, HttpMethod method, string path);  // exactly this path
    public IReadOnlyList<IRequest> Requests { get; }                               // a snapshot, oldest first
}
```

These headings have level 2: "1. Install Brushka", "Next: connect a device", and the name of an only device under Rules. The questions about an account on the page of a device have level 3. All others in this plan have level 1.

The code field has two labels, so find it with `GetByLabel("code from the computer's screen")`, which ignores the case and matches a part of the label. `EnterPairingCode` and `OpenPairingLink` catch `TimeoutException` and `PlaywrightException` and throw the same type with a text that names only the action and the type, as `LoginV2.Act` does. The script of `Send` also returns the headers `ETag` and `Retry-After`; an `ApiReply` from the browser has no `Location`.

- [ ] **Step 1:** Write the failing tests:
  - `PanelRequestTests.ToString_ShowsMethodAndPath_WhenBodyHoldsCode`: text is `POST /api/v1/devices/pairings`.
  - `PanelPageTests.EnterPairingCode_HidesCode_WhenPlaywrightFails`, with the cases `TimeoutException` and `PlaywrightException`: a substituted `IPage` whose locator throws with `BCDF-GHJK` in the text; the same exception type arrives, its message does not contain `BCDF-GHJK`, and `InnerException` is null.
  - `PanelPageTests.OpenPairingLink_HidesCode_WhenPlaywrightFails`: the same for `GotoAsync`.
- [ ] **Step 2:** Run the project with `--filter "FullyQualifiedName~Checks"`. Expected: does not compile.
- [ ] **Step 3:** Implement, and change the existing scenarios.
- [ ] **Step 4:** Run the same command. Expected: green.
- [ ] **Step 5:** Run `--filter "Name~WEB_SIG_0|Name~WEB_SHL"` with `E2E_RUN=true`. Expected: green.
- [ ] **Step 6:** Commit: `test: Send requests with a body from the panel's page`.

### Task 3: A shared parent, and the scenarios of a family without devices

**Files:**
- Create in `src/tests/e2e/Brushka.Web.E2ETests/`: `Parents/ProviderSession.cs`, `Scenarios/SetupBrowser.cs`, `Scenarios/FamilyPanelTest.cs`, `Scenarios/FamilySteps.cs`, `Scenarios/FamilyWithoutDevicesTests.cs`
- Modify: `Scenarios/PanelTest.cs`, `Scenarios/PanelStack.cs`, `Checks/` for `ProviderSession`

**Interfaces, produced:**

```csharp
// The state of a browser without the cookies of the panel. ToString gives only the type name.
internal sealed record ProviderSession(string StorageState)
{
    public static Task<ProviderSession> TakeFrom(PanelBrowser browser);  // deletes the panel's session cookies first
    public Task SignIn(PanelBrowser browser, string path, CancellationToken cancellationToken); // opens the path, presses "Sign in", waits for the path and "Sign out"
}

// A browser for setup outside of a test. Keeps the evidence when the step fails, and always closes the browser.
internal static class SetupBrowser
{
    public static Task<T> Run<T>(string name, Func<PanelBrowser, Task<T>> step);
}

// PanelTest
private protected Task<PanelBrowser> SignIn(ProviderSession session, CancellationToken cancellationToken, BrowserNewContextOptions? options = null); // at PanelPaths.Unknown
private protected SimulatedPc NewPc(); // disposed in the teardown

// FamilyPanelTest : PanelTest. One-time setup: PanelStack.Require(), sign-up, family "Smith" in Europe/Berlin
private protected Guid FamilyId { get; }
private protected Task<PanelBrowser> SignIn(CancellationToken cancellationToken, BrowserNewContextOptions? options = null);

// FamilySteps: requests through the panel host; every step requires its success status
public static Task<Guid> CreateFamily(PanelPage panel, string name, string timeZone);
public static Task<FamilyResponse> ReadFamily(PanelPage panel, Guid familyId);
public static Task<Guid> AddChild(PanelPage panel, Guid familyId, string name);
public static Task RemoveChildren(PanelPage panel, Guid familyId);
```

`PanelStack` also gets `internal static ApiClient Api` and `internal static HttpClient Http` for the PC.

- [ ] **Step 1: Prove the sharing.** With a temporary test: one sign-up, `TakeFrom`, then three browsers one after another that sign in with the same saved state. Expected: each is signed in at the path without a page of the provider that waits for input. If the second or third fails, use the approved fallback: `SignIn` saves the state again into the fixture after each sign-in, and `ProviderSession` becomes a class that holds the current state. Record the result for the story notes. Delete the temporary test, because every scenario below repeats it.
- [ ] **Step 2:** Add `ToString_HidesState_WhenStateHoldsCookies` in `Checks/ProviderSessionTests.cs`. Implement the types above. `PanelStack.SignUpEarly` keeps its browser open, so it does not use `SetupBrowser`.
- [ ] **Step 3: Write `FamilyWithoutDevicesTests : FamilyPanelTest`.** Each test signs in, calls `RemoveChildren`, adds `Mia` when the table says so, and opens the start page.

| Test | Start | Act | Assert |
|---|---|---|---|
| `WEB_FAM_04_AddChild_OpensForm_WhenFamilyIsEmpty` | `/family` | Follow "Add a child" | Address `/family/children/new`, heading "Add a child" |
| `WEB_FAM_04_SubmitChild_ShowsChildAndNextStep_WhenEnterIsPressed` | `/family/children/new`, name `Mia` | Press Enter in the field "Name" | Address `/family`; a link `Mia`; heading "Next: connect a device"; link "Go to devices" has the address `/devices` |
| `WEB_FAM_04_GoBack_DoesNotOpenForm_WhenChildWasAdded` | `/family`, follow "Add a child", add `Mia`, wait for `/family` | Browser back | Address `/family`, heading "Family Smith", no heading "Add a child" |
| `WEB_FAM_05_OpenChild_ShowsName_WhenChildIsInList` | Mia, `/family` | Follow `Mia` | Heading `Mia`, field "Name" has `Mia` |
| `WEB_FAM_05_SaveName_ShowsNewName_WhenNameIsChanged` | Mia, her page, name `Max` | Press "Save" | Address `/family`, link `Max`, no link `Mia` |
| `WEB_FAM_06_RemoveChild_AsksFirst_WhenButtonIsPressed` | Mia, her page | Press "Remove child" | Heading "Remove the profile of Mia?", text "This is deleted for good: the profile, the limits, the usage history." |
| `WEB_FAM_06_DoNotRemove_KeepsChild_WhenParentChangesMind` | The question of Mia | Press "Do not remove" | Field "Name" has `Mia` |
| `WEB_FAM_06_OpenList_StillShowsChild_WhenRemovalWasDeclined` | The question of Mia, then "Do not remove" | Follow "Back to the family" | Address `/family`, link `Mia` |
| `WEB_FAM_06_RemoveForGood_EmptiesList_WhenParentConfirms` | The question of Mia | Press "Remove for good" | Address `/family`, text "Nobody is here yet.", no link `Mia` |
| `WEB_FAM_06_OpenChild_SaysProfileIsGone_WhenChildWasRemoved` | Mia, then removed with `RemoveChildren` | Open her old address | Heading "This profile no longer exists." |
| `WEB_FAM_07_AddChild_SaysChildMayExist_WhenAnswerIsLost` | `/family/children/new`, route drops the answer | Add `Mia` | Texts "Service not available" and "The child may already be in the list."; field "Name" has `Mia`; the watch on `POST .../children` has one request |
| `WEB_FAM_07_OpenList_ShowsChildOnce_WhenAnswerWasLost` | The state after the act above | Follow "Open the list" | Address `/family`, exactly one link `Mia` |
| `WEB_DEV_07_OpenDevices_SaysNoDevices_WhenFamilyHasNone` | none | Open `/devices` | Text "No devices yet.", link "Add a device" |

  The route of `WEB-FAM-07`: `RouteAsync` for the path of the children; for `POST`, `await route.FetchAsync()`, then `await route.AbortAsync()`; other methods continue.
- [ ] **Step 4:** Run `--filter "FullyQualifiedName~FamilyWithoutDevicesTests"` with `E2E_RUN=true`, twice. Expected: 13 green both times.
- [ ] **Step 5:** Commit: `test: Automate the scenarios of a family without devices`.

### Task 4: Creating a family

**Files:** Create `src/tests/e2e/Brushka.Web.E2ETests/Scenarios/CreateFamilyTests.cs`.

**Interfaces, consumed:** `SetupBrowser.Run`, `ProviderSession`, `PanelTest.SignIn`, `FamilySteps`, `RequestWatch`.

The fixture derives from `PanelTest`. Its one-time setup signs up one parent without a family, for the tests marked "shared". The others sign up their own.

- [ ] **Step 1: Write the tests.** Every browser of `WEB-FAM-01` has `TimezoneId = "Asia/Tokyo"`.

| Test | Parent | Act | Assert |
|---|---|---|---|
| `WEB_FAM_01_OpenFamily_ShowsFormWithBrowserTimeZone_WhenParentHasNoFamily` | shared | Open `/family` | Heading "Create your family"; the select "Time zone" has the value `Asia/Tokyo` |
| `WEB_FAM_01_CreateFamily_AsksForName_WhenNameIsEmpty` | shared | Press "Create family" | Text "Enter a name."; the watch on `POST /api/v1/families` is empty |
| `WEB_FAM_01_CreateFamily_ShowsFamily_WhenNameIsEntered` | own | Enter `Smith`, press "Create family" | Heading "Family Smith", text "Nobody is here yet.", link "Add a child"; `GET /api/v1/families/{id}` has `Asia/Tokyo` (take the ID from `GET /api/v1/families`) |
| `WEB_FAM_01_Reload_ShowsSameFamily_WhenFamilyWasCreated` | own, family `Smith` through `CreateFamily`, `/family` open | Reload | Heading "Family Smith" |
| `WEB_FAM_02_CreateFamily_AsksToConfirmEmail_WhenEmailIsUnconfirmed` | shared; `POST /api/v1/families` is answered by the test: `403`, `application/problem+json`, `{"type":"email-verification-required","status":403}` | Enter `Smith`, press "Create family" | Text "Confirm your email address, then sign out and sign in again."; field "Family name" has `Smith` |
| `WEB_FAM_03_CreateFamily_ShowsFamilyOfFirstTab_WhenItWasCreatedThere` | own; two pages of one context show the form; the first page creates `Smith` | In the second, enter `Jones`, press "Create family" | The second page has the heading "Family Smith" and `Message` has no element |

  The second tab is `new PanelPage(await browser.Context.NewPageAsync())`.
- [ ] **Step 2:** Run `--filter "FullyQualifiedName~CreateFamilyTests"` with `E2E_RUN=true`. Expected: 6 green.
- [ ] **Step 3:** Commit: `test: Automate the scenarios of creating a family`.

### Task 5: Adding a device, also without the provider

**Files:** Create `Scenarios/AddDeviceTests.cs` and `Scenarios/ProviderOutageTests.cs`, both `FamilyPanelTest`, and `Scenarios/AddDeviceSteps.cs`. Modify `Scenarios/FamilySteps.cs` and `Scenarios/PanelStack.cs`.

**Interfaces, produced:**

```csharp
// AddDeviceSteps, through the screen; each starts at /devices/add and waits for the next heading
public static Task OpenCheck(PanelPage panel, string code);  // enters the code, presses "Next"
public static Task OpenName(PanelPage panel, string code);   // also presses "Yes, the code matches"
public static Task Connect(PanelPage panel, string code, string name);

// FamilySteps
public static Task<IReadOnlyList<DeviceResponse>> ListDevices(PanelPage panel, Guid familyId);

// PanelStack
internal static Task<ServiceOutage> StopProvider(); // ServiceOutage.OfProvider
```

- [ ] **Step 1: Write `AddDeviceTests`.** `code` is the `UserCode` of the test's own PC. Confirmations are `POST /api/v1/devices/pairings`, previews `POST /api/v1/devices/pairings/preview`.

| Test | Start | Act | Assert |
|---|---|---|---|
| `WEB_DEV_01_AddDevice_ShowsInstructionsAndEmptyField_WhenOpenedFromDevices` | `/devices` | Follow "Add a device" | Address `/devices/add`; heading "1. Install Brushka"; empty code field |
| `WEB_DEV_01_SubmitCode_ShowsCheck_WhenCodeIsTypedLoosely` | `/devices/add` | Enter the code in small letters with a space instead of the hyphen, press "Next" | Heading "Is this device in front of you?"; `ShowsPairingCode(code)`; text "Pairing started at"; text "The device says about itself: Windows 11, Brushka 1.0. We cannot verify this."; text "Never confirm a code that someone sent you" |
| `WEB_DEV_01_Connect_SaysDeviceIsConnected_WhenNameIsEntered` | Name step | Enter `Potato PC`, press "Connect" | Heading `Done! The device "Potato PC" is connected.`; `PollStatus` is `paired`; `ListDevices` has exactly one `Potato PC` |
| `WEB_DEV_02_OpenLink_ShowsWelcomePage_WhenSignedOut` | New browser without a session | `OpenPairingLink` | Heading "Welcome to Brushka" |
| `WEB_DEV_02_SignIn_FillsCodeWithoutRequest_WhenLinkWasOpened` | Browser with the provider session, link open | Press "Sign in" | Address `/devices/add`; `HasPairingCode(code)`; no heading "1. Install Brushka"; no preview and no confirmation |
| `WEB_DEV_02_SubmitCode_ShowsCheck_WhenCodeCameFromLink` | The state after the act above | Press "Next" | Heading "Is this device in front of you?", `ShowsPairingCode(code)` |
| `WEB_DEV_03_SubmitCode_NamesFormat_WhenCodeIsTooShort` | `/devices/add` | Enter `BCDF-GHJ`, press "Next" | Text "The code has 8 Latin letters, for example BCDF-GHJK."; no preview |
| `WEB_DEV_03_SubmitCode_SaysCodeDoesNotWork_WhenNoPcHasIt` | `/devices/add` | Enter `UserCodes.NewUnknown()`, press "Next" | Text "The code does not work."; the field has the code as `XXXX-XXXX` |
| `WEB_DEV_04_RefuseDevice_ShowsEmptyCodeStep_WhenDeviceIsNotThere` | `/devices`, "Add a device", check | Press "No" | Heading "Add a device"; empty field; no confirmation; `PollStatus` is `pending` |
| `WEB_DEV_04_GoBack_OpensPageBefore_WhenDeviceWasRefused` | The state after the act above | Browser back | Address `/devices` |
| `WEB_DEV_06_GoBack_ShowsCode_WhenOnNameStep` | `/devices`, "Add a device", name step | Browser back | Address `/devices/add`, heading "Add a device", `HasPairingCode(code)` |
| `WEB_DEV_06_GoBack_OpensDevices_WhenOnCodeStep` | The state after the act above | Browser back | Address `/devices` |
| `WEB_DEV_06_Reload_ShowsEmptyCodeStep_WhenOnCheck` | Check | Reload | Heading "Add a device", empty field |

- [ ] **Step 2: Write `ProviderOutageTests`**, each `[CancelAfter(300_000)]`. Arrange: name step with `Den` entered, then `await using var outage = await PanelStack.StopProvider()`.

| Test | Act | Assert |
|---|---|---|
| `WEB_DEV_05_Connect_ShowsAttemptsLeft_WhenProviderIsStopped` | Press "Connect" | Heading `Connecting "Den"`; texts "The connection could not be finished." and "Attempts left: 2."; no field "Device name"; one confirmation |
| `WEB_DEV_05_TryAgain_ConnectsDevice_WhenProviderRunsAgain` | Press "Connect", wait for "Attempts left: 2.", `outage.End()`; the act is "Try again" | Heading `Done! The device "Den" is connected.`; two confirmations whose `PostData` is equal, compared as a Boolean |

- [ ] **Step 3:** Run `--filter "Name~WEB_DEV_0"` with `E2E_RUN=true`. Expected: 16 green (13, 2, and the one of Task 3). Check `docker compose ps`: `zitadel` runs.
- [ ] **Step 4:** Commit: `test: Automate the scenarios of adding a device`.

### Task 6: Devices and accounts

**Files:** Create `Scenarios/DeviceTests.cs` (`FamilyPanelTest`; its one-time setup adds the child `Mia`). Modify `Scenarios/FamilySteps.cs`.

**Interfaces, produced:**

```csharp
internal sealed record PanelPc(Guid DeviceId, SimulatedPc Pc);

// FamilySteps
public static Task<PanelPc> Pair(PanelPage panel, Guid familyId, SimulatedPc pc, string name, CancellationToken cancellationToken);
public static Task<IReadOnlyList<DeviceAccountResponse>> ListAccounts(PanelPage panel, Guid deviceId);
public static Task Link(PanelPage panel, Guid deviceId, Guid accountId, Guid childId);
public static Task<Guid> ReportLinkedAccount(PanelPage panel, PanelPc pc, Guid childId, CancellationToken cancellationToken); // reports "masha" and links it; returns the account ID
```

Accounts: `masha` with `S-1-5-21-1-2-3-1001`, `Dad` with `S-1-5-21-1-2-3-1002` and administrator rights. Find a device in the list by the address `/devices/{deviceId}` of its link, because other tests use the same family. Never repeat a failed confirmation: each failure uses one of three attempts.

- [ ] **Step 1: Write the tests.** "No accounts text" is "The device has not reported its accounts yet. Check that it is turned on and connected to the internet."

| Test | Arrange | Act | Assert |
|---|---|---|---|
| `WEB_DEV_07_Reload_ShowsNewDeviceWithoutContact_WhenPcWasPaired` | `/devices` open, then pair `Potato PC` | Reload | The link of the device has "Potato PC" and "Has not been in contact yet" |
| `WEB_DEV_07_Reload_ShowsTimeOfContact_WhenPcSynced` | Browser in `Asia/Tokyo`; pair, `/devices` open, `Sync([])` gives `200` | Reload | The link has `Last contact: today, {time}`; `{time}` is `lastSyncAt` from `ListDevices` in `Asia/Tokyo`, format `t` of `en-US`; white space normalized on both sides |
| `WEB_DEV_07_OpenDevice_ShowsItsPage_WhenDeviceIsPressed` | Pair, `/devices` open | Click the link | Address `/devices/{deviceId}`, heading `Potato PC` |
| `WEB_DEV_08_ChooseUser_OpensNewDevice_WhenDeviceWasConnected` | `AddDeviceSteps.Connect` | Follow "Choose who uses it" | Address `/devices/{deviceId}` (ID from `ListDevices` by a name that only this test uses), no accounts text |
| `WEB_DEV_08_CheckAgain_ShowsAccountsAsNotManaged_WhenPcReportedThem` | Pair, device page open, report `masha` and `Dad` | Press "Check again" | Section `Mia` has "Does not use this device."; section "Not managed" has two items, `Dad` with "Admin", `masha` without |
| `WEB_DEV_08_AddAccount_OffersFreeAccounts_WhenPressedAtChild` | Both reported, device page open | Press "Add an account" | Heading "Which account does Mia use?"; buttons `masha` and `Dad Admin` by their text |
| `WEB_DEV_08_ChooseAccount_LinksIt_WhenAccountIsFree` | The choice is open | Press `masha` | Section `Mia` has `masha`; section "Not managed" has only `Dad`; `ListAccounts` has Mia's ID at `masha` and null at `Dad` |
| `WEB_DEV_09_RemoveAccount_AsksFirst_WhenItIsTheOnlyOne` | `ReportLinkedAccount`, device page open | Press "Remove" | Heading `Remove "masha" from Mia?`; texts "Brushka will stop limiting the time in this account." and "Mia has no other account here, so the limit for this device is reset." |
| `WEB_DEV_09_DoNotRemove_KeepsAccount_WhenParentChangesMind` | The question is open | Press "Do not remove" | Section `Mia` has `masha`; no `PUT` to the account |
| `WEB_DEV_09_Remove_MakesAccountUnmanaged_WhenParentConfirms` | The question is open | Press "Remove" | Section "Not managed" has `masha`; section `Mia` has "Does not use this device."; `ListAccounts` has null at `masha` |
| `WEB_DEV_10_OpenDevice_SaysNoAccounts_WhenPcReportedNone` | Pair | Open `/devices/{deviceId}` | No accounts text; no level 2 heading on the page |
| `WEB_DEV_10_CheckAgain_SaysTheSame_WhenPcReportedNone` | Device page open, then a watch on `/api/` | Press "Check again", wait until the button has that text again | No accounts text; the watch has exactly two requests: the device and its accounts |
| `WEB_DEV_10_CheckAgain_ShowsChildAndAccount_WhenPcReportedOne` | Device page open, report `masha` | Press "Check again" | Section `Mia` exists; section "Not managed" has `masha` |

- [ ] **Step 2:** Run `--filter "FullyQualifiedName~Scenarios.DeviceTests"` with `E2E_RUN=true`. Expected: 13 green.
- [ ] **Step 3:** Commit: `test: Automate the scenarios of devices and their accounts`.

### Task 7: Rules

**Files:** Create `Scenarios/RulesTests.cs` (`FamilyPanelTest`) and `Scenarios/LimitSteps.cs`. Modify `Scenarios/FamilyWithoutDevicesTests.cs` and `Browsing/PanelPage.cs`.

**Interfaces, produced:**

```csharp
// LimitSteps
public static Task<ApiReply> ReadPolicy(PanelPage panel, Guid childId);              // requires 200
public static Task SetEveryDay(PanelPage panel, Guid childId, params IEnumerable<(Guid DeviceId, int Minutes)> limits); // shared: null; If-Match from ReadPolicy
public static Task SetDay(PanelPage panel, Guid childId, Guid deviceId, string day, int minutes); // changes one day of the policy that it reads

// PanelPage
public ILocator DayLimit(string day);   // the text of the limit in the row of the day, for example "1 h 30 min"
public Task OpenDay(string day);
```

Every test calls `RemoveChildren`, adds one child `Mia`, pairs its own PCs, and links an account of each to her. Pair `Laptop` before `Den`: the switch follows the order of pairing. The form is open when the heading is `{device}: limit`.

- [ ] **Step 1: Write the tests.**

| Test | Arrange | Act | Assert |
|---|---|---|---|
| `WEB_RUL_01_OpenRules_ShowsOnlyChildWithoutLimits_WhenNoneAreSet` | `Potato PC` | Open `/rules` | Address `/rules/children/{childId}`; heading `Mia`; level 2 heading `Potato PC`; text "No limit today"; seven rows from Monday to Sunday with "No limit" |
| `WEB_RUL_01_OpenDay_ShowsFormOfDay_WhenDayHasNoLimit` | The page of the child | `OpenDay("Monday")` | Only the box `Monday` is on; fields "Hours" and "Minutes" are empty; "No limit" is on |
| `WEB_RUL_01_Save_LimitsEveryDay_WhenAllDaysAreSelected` | Form of Monday; "Select all days", "No limit" off, 1 and 30 | Press "Save" | Text "Saved. The device applies the limit when it is in contact."; seven times "1 h 30 min" |
| `WEB_RUL_01_Save_LiftsLimitOfOneDay_WhenNoLimitIsChosen` | `SetEveryDay` 90, form of Sunday, "No limit" on | Press "Save" | Sunday "No limit", six times "1 h 30 min"; `ReadPolicy`: 90 from `monday` to `saturday` and null on `sunday` for the PC, null on every day of `shared` |
| `WEB_RUL_01_GoBack_OpensPageBeforeRules_WhenLimitWasSaved` | `/family` open, section Rules, form of Monday, limit of 1 hour saved | Browser back | Address `/family` |
| `WEB_RUL_02_OpenLimits_ShowsFirstDevice_WhenChildHasTwo` | `Laptop` 120, `Den` 60 | Open `/rules/children/{childId}` | Group "Device" has the buttons `Laptop` (pressed) and `Den`; seven times "2 h" |
| `WEB_RUL_02_SwitchDevice_ShowsItsLimitsWithoutRequest_WhenPressed` | The page above, loaded with "No limit today" or "left today" visible, then a watch on `/api/` | Press `Den` | Address `/rules/children/{childId}?device={denId}`; seven times "1 h"; the watch is empty |
| `WEB_RUL_02_Save_ChangesOnlyChosenDevice_WhenChildHasTwo` | `Den` chosen, form of Monday, 0 and 45 | Press "Save" | `Den` is pressed; Monday "45 min", six times "1 h"; `ReadPolicy`: 45 only on Monday of `Den`, `Laptop` still 120 |
| `WEB_RUL_02_SwitchDevice_HidesSavedMessage_WhenLimitWasSaved` | The state after the act above | Press `Laptop` | Seven times "2 h"; no text "Saved." |
| `WEB_RUL_02_GoBack_OpensFamily_WhenDevicesWereSwitched` | `/family` open, then the address of the child, press `Den`, press `Laptop` | Browser back | Address `/family` |
| `WEB_RUL_03_Save_KeepsInput_WhenLimitsChangedMeanwhile` | 60 every day; form of Monday with 1 and 15; then `SetDay` Tuesday 30 | Press "Save" | Text "The data changed in the meantime. Your input is still here: check it and save again."; Monday on, `1`, `15`; one `PUT` of the panel |
| `WEB_RUL_03_Save_KeepsBothChanges_WhenSavedAgain` | The state after the act above, and the `ETag` from `ReadPolicy` | Press "Save" | Monday "1 h 15 min", Tuesday "30 min", five times "1 h"; two `PUT` requests, the second with that `ETag` in `If-Match` |

  The watch for `PUT` of `WEB-RUL-03` starts after `SetDay`, because `SetDay` sends one from the same page. Add to `FamilyWithoutDevicesTests`, with the child `Mia`:

| Test | Start | Act | Assert |
|---|---|---|---|
| `WEB_RUL_04_OpenRules_AsksForDevice_WhenChildHasNone` | none | Open `/rules` | Address `/rules/children/{childId}`; text "To set a limit, first choose which device the child uses."; no row of a day |
| `WEB_RUL_04_GoToDevices_OpensDevices_WhenChildHasNone` | The page of the child | Follow "Go to devices" | Address `/devices` |

- [ ] **Step 2:** Run `--filter "Name~WEB_RUL"` with `E2E_RUN=true`. Expected: 14 green.
- [ ] **Step 3:** Commit: `test: Automate the scenarios of the rules`.

### Task 8: CI limit, documentation, and the full run

**Files:** Modify `.github/workflows/e2e.yml`, `docs/operations/test-scenarios/e2e/web/family.md`, `devices.md`, `rules.md`, `docs/operations/server-development.md`, `docs/backlog/epics/E15-e2e-scenarios.md`, `.agents/rules/tests.md`.

- [ ] **Step 1: Workflow.** `test-minutes: 45` for the web suite. Nothing else changes.
- [ ] **Step 2: Scenarios.** Status `Automated: <all test names of the ID>` for the 21. In the first paragraph of `devices.md`, `POST /api/v1/devices/pairings` becomes `POST /api/v1/devices/pairing-requests`. `git grep -n "^Status: Planned: E15-F03-S02" -- docs ':!docs/superpowers'` finds nothing.
- [ ] **Step 3: Guide**, Run the web e2e tests: the suite writes users, families, and devices; the `WEB-DEV-05` tests stop Zitadel, once per test, and nobody else can sign in meanwhile; the overlay is needed for the simulated PCs; the command that starts Zitadel after a killed run; the measured time.
- [ ] **Step 4: Backlog.** Title "Family, device, and rules scenarios of the panel", status `Done`, notes: one parent per fixture and a sign-in through the provider session per test, with the reason (password pacing) and the result of Task 3, Step 1; setup through the panel host, so tokens stay in the cookie; a family without devices has its own fixture, because unpairing does not exist yet (E04-F04); the limit of 45 minutes.
- [ ] **Step 5: Rules.** `tests.md`: move the lines of the moved helpers to "Shared e2e helpers", add `ReportAccounts`, `Sync`, `ReportedAccount`, `PolicyBodies`, and `ServiceOutage.OfProvider`; under "Web e2e tests" replace `ProviderRequestWatch` by `RequestWatch` and add `ProviderSession`, `SetupBrowser`, `FamilyPanelTest`, `FamilySteps`, `AddDeviceSteps`, `LimitSteps`, `PanelTest.SignIn` and `NewPc`, `PanelStack.StopProvider`, and the new members of `PanelPage` (`Send` with a body, `Press`, `Follow`, `Fill`, `ReadField`, `Section`, `DayLimit`, `OpenDay`, and those for pairing codes). Keep `paths` and `globs` as they are.
- [ ] **Step 6:** Run from `src/`: `dotnet csharpier check .`, `dotnet build linux.slnf`, `dotnet test --solution linux.slnf`, and the inspection gate `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: green, no warnings.
- [ ] **Step 7:** Run the whole web suite locally with `E2E_RUN=true`. Expected: green. Write the time into the guide.
- [ ] **Step 8:** Commit: `docs: Record the automated family, device, and rules scenarios`. Push the story branch, run `gh workflow run e2e.yml --ref test/e15-f03-s02-family-and-device-scenarios`. Expected: `Server e2e` and `Web e2e` are green. Search the log of the web job for a hyphenated code: `gh run view <id> --log | grep -E '\b[BCDFGHJKLMNPQRSTVWXZ]{4}-[BCDFGHJKLMNPQRSTVWXZ]{4}\b'` finds nothing except the example `BCDF-GHJK`.
