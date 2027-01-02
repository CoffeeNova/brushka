# Daily limit editor Implementation Plan

Story: E09-F03-S01

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

Communication: branch `comm/e09-f03-s01` (local channel, never pushed; found by every session in this clone or its worktrees), file `communication.md`, script `.agents/scripts/story-comm.sh`

**Goal:** A parent sees today's time of a child on each device and sets a limit per weekday for each device.

**Architecture:** Three screens in `Features/Rules`: the children, the limits of one child with a switch between devices, and a form with an address of its own. The form reads the policy when it opens, changes only the chosen days of one device, and sends the whole policy back with `If-Match`. The API does not change.

**Tech Stack:** .NET 11, C# 15, Blazor WebAssembly, NUnit, Shouldly, NSubstitute, bUnit, Playwright (existing web e2e suite).

**Spec:** `docs/superpowers/specs/2027-01-01-daily-limit-editor-design.md`. Its tables of durations, failures, and texts are part of every task below.

## Global Constraints

- The branch `feat/e09-f03-s01-daily-limit-editor` is checked out in the worktree `E:\Repository\game-over-worktrees\E09-F03-S01`. Work there.
- Start only when E09-F06-S02 is merged to `main`. First merge `origin/main` into the story branch.
- Run every `dotnet` command from `src/`.
- Read `.agents/rules/csharp.md`, `csharp-style.md`, `web.md`, and `tests.md` before editing.
- No change of the API, no migration, no new dependency, no ADR, no new folder in the panel.
- The panel computes no time left and no date: it formats what the API returns.
- One request per press, never a repeat by the panel itself. Writes use `CancellationToken.None`.
- No text names a platform. Russian texts never decline a name. Theme tokens only.
- Names of devices and children are written as text, never as `MarkupString`.
- `Features/Rules` has its own `ListDevices`, `DevicesListed`, `ChildNotFoundError`, `InvalidInputError`, and `ProfileGone`, although `Devices` and `Family` have similar ones: a feature never uses another feature (ADR-0032). State this reason in the PR.
- No em-dashes; Markdown paragraphs are not hard-wrapped.

Panel tests, `<Class>` narrows to one class: `dotnet test --project tests/unit/Brushka.Web.Panel.UnitTests/Brushka.Web.Panel.UnitTests.csproj --filter "FullyQualifiedName~<Class>"`

Paths below are relative to `src/web/panel/Brushka.Web.Panel/` (panel) and `src/tests/unit/Brushka.Web.Panel.UnitTests/` (tests).

## Review Focus

- The other parent changed Tuesday while this one edits Monday: after the `412` and the second save both changes are there (Task 6, `Submit_KeepsOtherChange_WhenSavedAfterConflict`).
- The save worked but its answer was lost, and the parent presses "Try again": no false conflict (Task 6, `Retry_ClosesForm_WhenEarlierSaveWorked`).
- Time fields that were cleared: an error, never "no limit" or 0 (Task 2).
- The browser is in another time zone than the family: the marked day is the family's (Task 4, `Open_MarksDayOfFamily_WhenBrowserHasOtherDate`).
- A shared limit that exists already survives every save (Task 2 and Task 5).

---

### Task 1: Rules client

**Files:**
- Create: `Features/Rules/IRulesClient.cs`, `RulesClient.cs`, `RulesResults.cs`
- Modify: `Api/PanelJsonContext.cs`, `Bootstrap/PanelBootstrap.cs`
- Test: create `Features/Rules/RulesClientTests.cs`; modify `Api/PanelJsonContextTests.cs`, `PanelContext.cs`

**Interfaces:**
- Consumes: `IApiClient.Send`, `ApiRequest.IfMatch`, `ApiReplied<T>.ETag`, `FamilyApiPaths.Family(familyId)`, `ApiRequests.Matching`.
- Produces: `PanelContext.RulesClient` (a substitute), and

```csharp
Task<GetPolicyResult> GetPolicy(Guid childId, CancellationToken cancellationToken);
Task<SavePolicyResult> SavePolicy(Guid childId, ChildPolicyRequest policy, string tag, CancellationToken cancellationToken);
Task<GetStatusResult> GetStatus(Guid childId, CancellationToken cancellationToken);
Task<ListDevicesResult> ListDevices(Guid familyId, CancellationToken cancellationToken);

internal union GetPolicyResult(PolicyRead, ChildNotFoundError, SessionLostError, ServiceUnavailableError);
internal union SavePolicyResult(PolicySaved, PolicyChangedError, InvalidInputError, ChildNotFoundError, SessionLostError, ServiceUnavailableError);
internal union GetStatusResult(ChildStatusResponse, ChildNotFoundError, SessionLostError, ServiceUnavailableError);
internal union ListDevicesResult(DevicesListed, SessionLostError, ServiceUnavailableError);

internal sealed record PolicyRead(ChildPolicyResponse Policy, string Tag);
internal sealed record PolicySaved;
internal sealed record DevicesListed(IReadOnlyList<DeviceResponse> Devices);
internal sealed record PolicyChangedError;
internal sealed record ChildNotFoundError;
internal sealed record InvalidInputError(IReadOnlyList<string> Messages);
```

- [ ] **Step 1: Write the failing JSON tests**: a `ChildPolicyRequest` with an unlimited Monday and 60 minutes on the other days writes `"monday":null` and all seven days, for `shared` and for a device; a `ChildPolicyResponse` and a `ChildStatusResponse` (one unlimited device with `secondsLeft` null, one with 2400, `localDate` `2027-01-01`) are read.
- [ ] **Step 2: Write the failing client tests**, one request test and one parameterized answer test per method, in the shape of `DeviceClientTests`:

| Method | Request | Operation | `404` becomes |
|---|---|---|---|
| `GetPolicy` | `GET /api/v1/children/{childId}/policy` | `policies.get` | `ChildNotFoundError` |
| `SavePolicy` | `PUT /api/v1/children/{childId}/policy`, body, `IfMatch` is the tag unchanged, quotes included | `policies.save` | `ChildNotFoundError` |
| `GetStatus` | `GET /api/v1/children/{childId}/status` | `children.status` | `ChildNotFoundError` |
| `ListDevices` | `GET /api/v1/families/{familyId}/devices` | `devices.list` | `ServiceUnavailableError` |

  `SavePolicy`: `412` becomes `PolicyChangedError`; `400` with field errors becomes `InvalidInputError` with all texts, without them `ServiceUnavailableError`. `GetPolicy` without an `ETag` becomes `ServiceUnavailableError`. Every other refusal becomes `ServiceUnavailableError`; `SessionLostError` and `ServiceUnavailableError` pass through.
- [ ] **Step 3: Run** both classes. Expected: the build fails.
- [ ] **Step 4: Implement** the client, add `ChildPolicyRequest`, `ChildPolicyResponse`, and `ChildStatusResponse` to `PanelJsonContext`, and register the client in a new `AddRules()` of `PanelBootstrap`, as `AddDevices()` does.
- [ ] **Step 5: Run** both classes and `PanelBootstrapTests`. Expected: they pass.

### Task 2: Input, week, and durations

**Files:**
- Create: `Features/Rules/Weekdays.cs`, `PolicyEdit.cs`, `LimitInput.cs`, `IDurationText.cs`, `DurationText.cs`
- Modify: `RulesText.resx`, `RulesText.ru.resx`, `Bootstrap/PanelBootstrap.cs`
- Test: `Features/Rules/WeekdaysTests.cs`, `PolicyEditTests.cs`, `LimitInputTests.cs`, `DurationTextTests.cs`

**Interfaces:**
- Consumes: `WeekdayLimits`, `ChildPolicyRequest`, `ChildPolicyResponse`, `LimitFields.MaxMinutes`.
- Produces:

```csharp
internal static class Weekdays
{
    public static IReadOnlyList<DayOfWeek> All { get; } // Monday to Sunday
    public static DayOfWeek Parse(string? text);        // "monday" in any case; anything else is Monday
    public static int? LimitOf(WeekdayLimits limits, DayOfWeek day);
}

internal static class PolicyEdit
{
    public static ChildPolicyRequest Apply(ChildPolicyResponse policy, Guid deviceId, IReadOnlySet<DayOfWeek> days, int? minutes);
    public static bool Has(ChildPolicyResponse policy, Guid deviceId, IReadOnlySet<DayOfWeek> days, int? minutes);
}

internal sealed record LimitInput(string Hours, string Minutes, bool IsUnlimited)
{
    public static LimitInput Of(int? minutes);
    public LimitReading Read();
}

internal union LimitReading(LimitValue, LimitProblem);
internal sealed record LimitValue(int? Minutes);
internal enum LimitProblem { Empty, NotWholeNumbers, TooLong }

internal interface IDurationText // implemented by DurationText with the texts of RulesText, registered in AddRules()
{
    string Limit(int? minutes);
    string Used(long seconds);
    string Left(DeviceStatusResponse device);
}
```

- [ ] **Step 1: Write the failing tests of `Weekdays` and `PolicyEdit`**: order of `All`; `Parse` of `"sunday"`, `"SUNDAY"`, null, `"1"`, and `"someday"`; `LimitOf` for seven different values. `Apply` with Monday and Wednesday of one of two devices and 75 minutes: these two days are 75, its five other days, the other device, and a shared limit of 120 are as read, and the devices keep their order; the same with null. `Has` is true only when every chosen day has the value.
- [ ] **Step 2: Write the failing tests of `LimitInput`**:

| Hours | Minutes | No limit | Result |
|---|---|---|---|
| `1` | `15` | no | 75 |
| ` 2 ` | empty | no | 120 |
| empty | `45` | no | 45 |
| `0` | `0` | no | 0 |
| `24` | `0` | no | 1440 |
| empty | empty | no | `Empty` |
| `abc` | `5` | yes | null |
| `24` | `1` | no | `TooLong` |
| `25` | `0` | no | `NotWholeNumbers` |
| `1` | `60` | no | `NotWholeNumbers` |
| `-1`, `+1`, `1.5`, `1,5`, `abc`, `99999999999` | `0` | no | `NotWholeNumbers` |

  `Of(75)` is `("1", "15", false)`, `Of(0)` is `("0", "0", false)`, `Of(null)` is `("", "", true)`.
- [ ] **Step 3: Write the failing tests of `DurationText`** in English, and one of each kind in Russian:

| Call | Text |
|---|---|
| `Limit` null, 0, 45, 60, 90, 1440 | `No limit`, `Not allowed`, `45 min`, `1 h`, `1 h 30 min`, `24 h` |
| `Used` 0, 1, 59, 60, 3599, 3600, 3660 | `0 min`, `less than a minute`, `less than a minute`, `1 min`, `59 min`, `1 h`, `1 h 1 min` |
| `Left` unlimited, 0, 1, 60, 61, 3599, 3600 | `No limit today`, `No time left today`, `1 min left today`, `1 min left today`, `2 min left today`, `1 h left today`, `1 h left today` |

- [ ] **Step 4: Run** the four classes. Expected: the build fails.
- [ ] **Step 5: Implement.** Read numbers with `NumberStyles.None` and the invariant culture after `Trim()`. In `DurationText` the localizer is called `Text`, so that `TextFileTests` finds the keys.
- [ ] **Step 6: Run** the four classes and `TextFileTests`. Expected: they pass.

### Task 3: Last contact in `Ui`, addresses, and the list of children

**Files:**
- Move: `Features/Devices/LastContact.razor` to `Ui/LastContact.razor`, its three texts from `DevicesText` to `UiText` (both languages); test `Features/Devices/LastContactTests.cs` to `Ui/LastContactTests.cs`
- Modify: `Addresses/ScreenAddresses.cs`, `Features/Rules/RulesScreen.razor`, both text files of `Rules`
- Test: create `Features/Rules/RulesScreenTests.cs`; modify existing tests that open `/rules`

**Interfaces:**
- Consumes: `FamilyLoader` with `NoFamily`.
- Produces:

```csharp
public const string ChildLimitsRoute = Rules + "/children/{ChildId:guid}";
public const string LimitFormRoute = ChildLimitsRoute + "/devices/{DeviceId:guid}";
public static string ChildLimits(Guid childId);                                  // /rules/children/{childId}
public static string ChildLimits(Guid childId, Guid deviceId);                   // ...?device={deviceId}
public static string LimitForm(Guid childId, Guid deviceId, DayOfWeek day);      // .../devices/{deviceId}?day=monday
```

- [ ] **Step 1: Move `LastContact`** with its tests, without a change of behavior or texts. Run `LastContactTests`, `DevicesScreenTests`, `DeviceScreenTests`, and `TextFileTests`. Expected: they pass.
- [ ] **Step 2: Write the failing tests** in `RulesScreenTests`:
  - `Open_ListsChildrenInOrder_WhenFamilyHasSeveral`: names and links `/rules/children/{id}`; a name with markup is text.
  - `Open_OpensChild_WhenItIsTheOnlyOne`: `AssertReplacedBy("/rules/children/{id}")`.
  - `Open_AsksForChild_WhenThereIsNone` and `Open_StaysOnPage_WhenParentHasNoFamily`: the text, a link to `/family` in `main`, the address is still `/rules`.
  - `Open_ShowsHeading_WhenFamilyIsLoading`, `Retry_ShowsChildren_WhenServiceWasUnavailable`, `Open_ShowsNothing_WhenSessionIsLost`.
- [ ] **Step 3: Run** the class. Expected: it fails.
- [ ] **Step 4: Implement** the addresses and the screen; the heading stays outside `FamilyLoader`, the replacement for an only child happens in `OnLoaded`. Remove the text `NotReady`.
- [ ] **Step 5: Run** the whole Panel project. `AddDeviceHistoryTests` leaves the screen to `/rules`: when its family has exactly one child, let it leave to another section instead. Expected: it passes.

### Task 4: Limits of a child

**Files:**
- Create: `Features/Rules/ChildLimitsScreen.razor`, `ChildLimits.razor`, `DeviceSwitch.razor`, `DeviceToday.razor`, `WeekLimits.razor`, `ProfileGone.razor`, `ISavedLimit.cs`, `SavedLimit.cs`, with `.razor.css` where needed
- Modify: both text files, `Bootstrap/PanelBootstrap.cs`
- Test: `Features/Rules/RulesTest.cs` (abstract base, create), `ChildLimitsScreenTests.cs` (create)

**Interfaces:**
- Consumes: everything of Tasks 1 to 3.
- Produces: `ChildLimitsScreen` with the route, the query parameter `device`, and `<FamilyLoader @key="ChildId">`, which renders `ChildLimits` (loads and holds the state, as `DeviceEditor` does). `ISavedLimit` with its class `SavedLimit`, a service of the feature that lives as long as the panel (a singleton), with `void Report(Guid childId, Guid deviceId)` and `bool Take(Guid childId, Guid deviceId)`; `Take` forgets the message whatever it returns. The history state `LimitForm.OpenedFromLimits` (a `const string`), set when a day is pressed. The test base `RulesTest` has the children Mia and Adam, the devices `Laptop` and `Den` of Mia (Laptop: 120 minutes on every day; Den: 60 minutes from Monday to Friday, unlimited on Saturday, 0 on Sunday), a shared limit of 300, the tag `"3.abc"` with quotes, a status with `localDate` 2026-12-31 (Thursday; Laptop used 3000 and left 4200, Den used 1200 and left 2400), and scripts `SetPolicy(first, next)`, `SetStatus(first, next)`, `SetDevices(...)`, and `Save()`.

- [ ] **Step 1: Write the failing tests**:
  - `Open_ShowsFirstDevice_WhenAddressNamesNone`, with cases for no `device` and for an unknown ID: "Laptop" is chosen, `1 h 10 min left today`, `Used today: 50 min`, its last contact, `Used today on all devices: 1 h 10 min`.
  - `Open_ShowsNamedDevice_WhenAddressHasIt`: Den with seven days from Monday; Friday `1 h`, Saturday `No limit`, Sunday `Not allowed`; each links to `/rules/children/{mia}/devices/{den}?day=...`.
  - `Open_OrdersDevicesAsListed_WhenPolicyHasOtherOrder`.
  - `Switch_ShowsOtherDevice_WhenPressed`: `AssertReplacedBy` the address with `?device=`, the limits of Den, and each of the three requests was received once in total.
  - `Open_ShowsNoSwitchAndTotal_WhenChildHasOneDevice`: the name is a heading.
  - `Open_MarksDayOfFamily_WhenBrowserHasOtherDate`: `localDate` 2027-01-01 with the clock of `PanelContext` on 2026-12-31: Friday is marked, and only it.
  - `Open_KeepsLimits_WhenStatusIsUnavailable`: the days with links and no marked day, `ServiceUnavailableMessage` in the place of the numbers; `RetryStatus_LoadsOnlyStatus_WhenPressed`: `GetStatus` twice, `GetPolicy` and `ListDevices` once.
  - `Open_SaysTimeIsUnknown_WhenStatusLacksDevice`, `Open_HidesDevice_WhenListLacksIt`.
  - `Open_LinksToDevices_WhenChildHasNone`: the text and the link to `/devices`. The same page appears when no linked device has a name in the list.
  - `Retry_LoadsEverything_WhenReadWasUnavailable`, with cases for the policy and the devices.
  - `Open_SaysProfileIsGone_WhenChildIsUnknown` (no request, a link to `/rules`) and `Open_SaysProfileIsGone_WhenApiDoesNotFindIt`, with cases for policy and status: `ReportChange` once.
  - `Open_LinksToChildren_WhenFamilyHasSeveral` and `Open_HidesWayBack_WhenItIsTheOnlyChild`.
  - `Open_ShowsSavedMessageOnce_WhenLimitWasSaved`: after `Report(mia, den)` the page of Den shows it, a second opening does not; `Open_ShowsNoMessage_WhenOtherDeviceWasSaved`; `Switch_HidesMessage_WhenPressed`.
  - `PressDay_MarksHistoryEntry_WhenFormOpens`: the address of the form, a new entry, its state is the mark.
  - `Open_ShowsOtherChild_WhenOnlyTheIdChanges`: a late answer of the first child changes nothing.
  - `Open_ShowsNothing_WhenSessionIsLost`, `Open_OpensFamily_WhenParentHasNoFamily`, `Open_ShowsText_WhenNamesHoldMarkup`.
- [ ] **Step 2: Run** the class. Expected: the build fails.
- [ ] **Step 3: Implement.** Start the three reads before waiting for any, and show the limits without waiting for the status. The message is taken once when `ChildLimits` is initialized. A day is a link with its address whose press navigates with the history state; opening it in a new tab still works. The saved message has `role="status"`.
- [ ] **Step 4: Run** the class. Expected: it passes.

### Task 5: Form

**Files:**
- Create: `Features/Rules/LimitFormScreen.razor`, `LimitForm.razor`, `LimitFields.razor` (named differently if it clashes with the contract's `LimitFields`), with `.razor.css`
- Modify: both text files
- Test: `Features/Rules/LimitFormTests.cs` (create, on `RulesTest`)

**Interfaces:**
- Consumes: Tasks 1 to 4.
- Produces: `LimitFormScreen` with the route, the query parameter `day`, and a `FamilyLoader` keyed by child and device, which renders `LimitForm`. `LimitForm` loads the policy and the device list when it opens, sends with `Submit()`, and leaves only through `Close()`.

- [ ] **Step 1: Write the failing tests**:
  - `Open_ShowsLimitOfDay_WhenOpened`, cases Friday (1 and 0), Saturday (empty fields that are disabled, "No limit" on), Sunday (0 and 0 with the hint), no `day` and `day=someday` (Monday): only this day is on; the heading has "Den", the page the name "Mia".
  - `SelectAll_TurnsOnEveryDay_WhenPressed` and `ToggleDay_KeepsTime_WhenOtherDayIsAdded` (Monday with 1 h 15 min typed, then Saturday).
  - `NoLimit_KeepsInput_WhenTurnedOnAndOff`.
  - `Submit_SendsNothing_WhenInputIsRefused`, cases no day, empty time, `1.5` hours, 24 h 1 min: the text of the spec in an alert, no call of `SavePolicy`.
  - `Submit_SendsWholePolicy_WhenDaysAreChosen`: Monday and Tuesday of Den, 1 h 15 min: `SavePolicy` once with the tag of the read and exactly the policy of `PolicyEdit.Apply`, the shared limit of 300 and `Laptop` included.
  - `Submit_GoesBack_WhenOpenedFromDay`: `history.back` is invoked once, no navigation; `ISavedLimit.Take(mia, den)` is true. `Submit_OpensLimits_WhenOpenedDirectly`: `AssertReplacedBy` the address of Den's limits.
  - `Cancel_Closes_WhenPressed`, the same two cases, without a request and without a message.
  - `Close_OpensLimits_WhenBrowserRefusesToGoBack`: `history.back` throws a `JSException`.
  - `Submit_SendsOnce_WhenPressedTwice`: every control of the form is disabled.
  - `Submit_ChangesNothing_WhenParentLeft`: the answer arrives after leaving; no navigation, `ISavedLimit.Take` is false.
  - `Open_SaysDeviceIsNotUsed_WhenDeviceIsMissing`, cases policy and device list: a link to the limits of the child. `Open_SaysProfileIsGone_WhenApiDoesNotFindIt`: `ReportChange` once. `Open_SaysProfileIsGone_WhenChildIsUnknown`: the family does not have the child, no request, a link to `/rules`.
  - `Retry_LoadsForm_WhenReadWasUnavailable`, `Open_ShowsNothing_WhenSessionIsLost`, `Open_OpensFamily_WhenParentHasNoFamily`, `Open_ShowsText_WhenNamesHoldMarkup`.
- [ ] **Step 2: Run** the class. Expected: the build fails.
- [ ] **Step 3: Implement.** The time uses `TextField` of `Ui` with `inputmode="numeric"`. The days are check boxes in a `fieldset` with a `legend`, styled as buttons, each with its full name for a screen reader. Read `Navigation.HistoryEntryState` when the form opens. Go back as `AddDeviceScreen.LeaveMarkedEntry` does; when that fails, replace.
- [ ] **Step 4: Run** the class. Expected: it passes.

### Task 6: Conflict and failures of the save

**Files:**
- Modify: `Features/Rules/LimitForm.razor`, both text files
- Test: `Features/Rules/LimitConflictTests.cs` (create, on `RulesTest`)

**Interfaces:**
- Consumes: `PolicyEdit.Has`, `PolicyEdit.Apply`, `LimitForm` of Task 5.
- Produces: nothing for later tasks.

- [ ] **Step 1: Write the failing tests**, Den with Monday chosen and 1 h 15 min typed:
  - `Submit_KeepsInput_WhenPolicyChanged`: `PolicyChangedError`, `GetPolicy` twice, the message of the spec in an alert, days and time as typed, `SavePolicy` once.
  - `Submit_KeepsOtherChange_WhenSavedAfterConflict`: the second read has the tag `"4.abc"` and Tuesday 30; the act is the second "Save"; it sends the new tag, Tuesday 30, and Monday 75.
  - `Submit_ClosesForm_WhenConflictAlreadyHasInput`: the second read has Monday 75; the form closes with the saved message, `SavePolicy` once.
  - `Retry_ClosesForm_WhenEarlierSaveWorked`: the first save ends as unavailable, "Try again" gets `PolicyChangedError`, the read has Monday 75.
  - `Retry_ReadsPolicy_WhenReadingAfterConflictFailed`: the act is "Try again"; `SavePolicy` once, `GetPolicy` three times, the input stays and the conflict message appears.
  - `Submit_SaysDeviceIsNotUsed_WhenConflictUnlinkedIt`: the second read lacks Den.
  - `Submit_ShowsMessages_WhenApiRefusesInput`, `Submit_SaysProfileIsGone_WhenChildWasRemoved` (`ReportChange` once), `Submit_ShowsNoMessage_WhenSessionIsLost`.
  - `Retry_SendsCurrentInput_WhenTimeWasEdited`: unavailable, then another time is typed, then "Try again".
  - `Submit_ClearsOldMessage_WhenSentAgain`.
- [ ] **Step 2: Run** the class. Expected: it fails.
- [ ] **Step 3: Implement** with an exhaustive `switch` over `SavePolicyResult`. A conflict reads only the policy again; the days and the time of the form are never set from it.
- [ ] **Step 4: Run** the whole Panel project and `dotnet test --project tests/fitness/Brushka.Web.ArchitectureTests/Brushka.Web.ArchitectureTests.csproj`. Expected: both pass.

### Task 7: Web scenarios

**Files:**
- Create: `docs/operations/test-scenarios/e2e/web/rules.md`
- Modify: `docs/operations/test-scenarios/e2e/web/sign-in.md`, and the index `web/README.md` if it lists the files; `src/tests/e2e/Brushka.Web.E2ETests/Browsing/PanelPaths.cs`, `Scenarios/SessionTests.cs`

- [ ] **Step 1: Write the scenarios**, source `E09-F03-S01`, status `Planned: E15-F03-S02` (owner decision of 2027-01-01), in the format of `web/devices.md`:
  - `WEB-RUL-01 Set a limit for several days`: Monday with "Select all days" and 1 h 30 min; then Sunday with "No limit". Observation: the page, and `GET /api/v1/children/{childId}/policy`.
  - `WEB-RUL-02 Two devices with different limits`: the change of one device leaves the other unchanged; "Back" after the switch leaves the page.
  - `WEB-RUL-03 The limits change while the form is open`: the change is made through the API; the input stays, the second save keeps both changes.
  - `WEB-RUL-04 A child without a device`: the text and the way to `/devices`.
- [ ] **Step 2: Change `WEB-SIG-07`**: the panel is loaded at the unknown address `/no-such-page`, because "Page not found" has the navigation and does not load the family. Both tests sign up at this address through a new constant in `PanelPaths`.
- [ ] **Step 3: Run** the web e2e command of `AGENTS.md` (needs the dev stack with the panel host for itself), at least `SessionTests`, `ShellTests`, and `SignInTests`. Expected: all pass. When signing in does not return to an unknown address, ask the designer. If the stack cannot run, say so in the PR.

### Task 8: Checks by hand, documents, definition of done

**Files:**
- Modify: `docs/backlog/epics/E09-web-panel.md`, `E05-policies.md`, `E15-e2e-scenarios.md`, `docs/design/ui-design-brief.md`, `.agents/rules/tests.md`

Nothing outside `docs/superpowers/` may link to or mention the spec or this plan.

- [ ] **Step 1: Check the published (trimmed) panel** with the real API and provider and a simulated PC: the list of the spec, "Checked by the developer agent".
- [ ] **Step 2: Check with scripted answers** in Chromium at 360 px and 1440 px, English and Russian: every state, five devices, names of 60 wide letters without spaces, keyboard only (after a switch of the device the focus stays on the switch). No sideways scrolling, no cut text.
- [ ] **Step 3: Check on the Android emulator** with the skill `android-check`: the form in portrait and landscape with the open keyboard, and "Back" from the form.
- [ ] **Step 4: `E09-web-panel.md`**: the three criteria of the spec, dependency on E09-F06-S02, status `Done`, owner decisions 1 to 5, 7, and 8 with reasons (5 as the behavior it stands for: an only child opens at once, the message after a save, the kept input after a conflict, the hint for 0 minutes, limits that stay editable without today's numbers), the accepted limits, the results of steps 1 to 3 with their date; remove the note about `WEB-SIG-07`. Add two stories, `Milestone: M2 | Status: Todo`:
  - `E09-F03-S02 Shared limit in the limit editor`, depends on E09-F03-S01, E05-F04. Criteria: a parent sets a limit per weekday for all devices of the child together; the page explains that the smaller of the two remainders counts; a shared limit that was set through the API becomes visible.
  - `E09-F03-S03 Schedule of allowed hours`, depends on E09-F03-S01, E05-F03. Criteria: the form of a day gets one or more time ranges; they can be added and removed; overlapping ranges are merged, and the page says so; the list of days shows the ranges; usable at 360 px.
- [ ] **Step 5: `E05-policies.md`**, notes on E05-F03: several ranges per day, overlapping ones are merged (owner decision of 2027-01-01, as in Microsoft Family Safety). Its design decides whether a schedule applies to every device of the child, as the overview says now, or to each device. `E15-e2e-scenarios.md`: E15-F03-S02 also depends on E09-F03-S01.
- [ ] **Step 6: `ui-design-brief.md`, WP-30**: limits per device first, the shared limit later; the switch between devices, the list of days, the form for one or several days, and the states of the spec.
- [ ] **Step 7: `.agents/rules/tests.md`**, Panel tests: `RulesTest`, and `RulesClient` in `PanelContext`.
- [ ] **Step 8: Run the definition of done** from `src/`: `dotnet csharpier check .`, `dotnet build linux.slnf`, `dotnet test --solution linux.slnf`, and `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: no warnings, no failures.
