# Family Setup Screens: Implementation Plan

Story: E09-F07-S01
Communication: branch `comm/e09-f07-s01` (local channel, never pushed), file `communication.md`, script `.agents/scripts/story-comm.sh`

> **For agentic workers:** implement this plan task by task with superpowers:executing-plans or superpowers:subagent-driven-development. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A parent creates their family and adds, renames, and removes children in the panel, and all JSON of the panel is source-generated.

**Architecture:** Everything stays in `Brushka.Web.Panel`. Screens of `Features/Family` read the family from `IParentFamily` and write through `IFamilyClient`; forms are child components that get values and report through `EventCallback` (ADR-0032). `IApiClient` takes a `JsonTypeInfo<T>` from one `PanelJsonContext`.

**Tech Stack:** .NET 11, C# 15, Blazor WebAssembly, System.Text.Json source generation, NUnit, Shouldly, NSubstitute, bUnit.

**Spec:** `docs/superpowers/specs/2026-12-31-family-setup-screens-design.md`. Its tables "Screens", "Failures", and "Texts" are binding; this plan does not repeat them.

## Global Constraints

- Read `.agents/rules/csharp.md`, `csharp-style.md`, `web.md`, and `tests.md` first. Run every `dotnet` command from `src/`.
- No change in `src/server`, `src/windows`, `src/web/host`, or `src/shared`. No new package that `Directory.Packages.props` does not have.
- Texts of the panel say "device" and never "PC", "computer", or "Windows". Every text exists in English and Russian.
- Theme tokens only, no literal colors or sizes. No JavaScript, no inline script or style.
- No automatic retry. No name, address, or ID in a log.
- Every type is `internal`. Error records end with `Error` and do not implement `IError`. Test doubles only with `Substitute.For<T>()`, except the existing `ScriptedHandler`.
- The localizer in a component is always called `Text`.
- Nothing outside `docs/superpowers/` mentions the spec or this plan.
- PANEL TESTS: `dotnet test --project tests/unit/Brushka.Web.Panel.UnitTests/Brushka.Web.Panel.UnitTests.csproj`. FOLDER TESTS: `dotnet test --project tests/fitness/Brushka.Web.ArchitectureTests/Brushka.Web.ArchitectureTests.csproj`.

## Review Focus

1. The parent edits the name after a failed save and presses "Try again": the text that is now in the field is sent, not the old one (Tasks 5, 6).
2. The parent goes back while a save runs: the save finishes, the change is reported, and the panel does not jump to another page (Task 6).
3. A name with 40 characters and spaces around it: accepted, because it is trimmed before it is counted (Task 3).
4. A name such as `<b>Mia</b>`: shown as this text in the list, the heading, and the confirmation (Tasks 5, 6).
5. The parent chose another time zone and the save fails: the choice stays (Task 5).

---

### Task 1: Source-generated JSON

**Files** (in `src/web/panel/Brushka.Web.Panel/`):
- Create: `Api/PanelJsonContext.cs`, `Api/ApiContent.cs`
- Modify: `Api/IApiClient.cs`, `Api/ApiClient.cs`, `Api/ApiRequest.cs`, `CurrentFamily/ParentFamily.cs`, `Session/SessionStarter.cs`
- Test: `Api/ApiClientTests.cs`, new `Api/TestJsonContext.cs`, new `Api/PanelJsonContextTests.cs`, `CurrentFamily/ParentFamilyTests.cs`, `Session/SessionStarterTests.cs` in `src/tests/unit/Brushka.Web.Panel.UnitTests/`

**Interfaces, produced:**

```csharp
internal interface IApiClient
{
    Task<ApiResponse<NoContent>> Send(ApiRequest request, CancellationToken cancellationToken);
    Task<ApiResponse<T>> Send<T>(ApiRequest request, JsonTypeInfo<T> responseType, CancellationToken cancellationToken);
}

internal sealed record ApiContent
{
    public object Value { get; }
    public JsonTypeInfo TypeInfo { get; }
    public static ApiContent Json<T>(T value, JsonTypeInfo<T> typeInfo) where T : notnull; // the only way to create one
}
// ApiRequest.Content is ApiContent? instead of object?

[JsonSourceGenerationOptions(JsonSerializerDefaults.Web)]
internal sealed partial class PanelJsonContext : JsonSerializerContext;
```

Types of the context: `SignedInParentResponse`, `ParentResponse`, `IReadOnlyList<FamilySummaryResponse>`, `FamilyResponse`, `CreateFamilyRequest`, `ChildProfileRequest`, `ChildProfileResponse`, `IReadOnlyList<DeviceResponse>`, `JsonElement`.

- [ ] **Step 1: Change the tests.** `TestJsonContext` (same options) has the type `Person`, which becomes `internal` and moves out of the fixture. `ApiClientTests` passes `TestJsonContext.Default.Person` and `ApiContent.Json(...)`; every expected JSON text and log message stays as it is. `ParentFamilyTests` and `SessionStarterTests` pass `Arg.Any<JsonTypeInfo<...>>()` in their substitutes.

- [ ] **Step 2: Write `PanelJsonContextTests`:**

| Test | Assertion |
|---|---|
| `Serialize_WritesCreateFamilyRequest_WhenItIsComplete` | `new CreateFamilyRequest("Smith", "Europe/Berlin")` gives `{"name":"Smith","timeZone":"Europe/Berlin"}` |
| `Serialize_WritesNullAvatar_WhenChildHasNone` | `new ChildProfileRequest("Mia")` gives `{"displayName":"Mia","avatar":null}` |
| `Serialize_WritesAvatar_WhenChildHasOne` | `new ChildProfileRequest("Mia", "fox")` gives `{"displayName":"Mia","avatar":"fox"}` |
| `Deserialize_ReadsFamily_WhenOptionalMembersAreMissing` | a `FamilyResponse` whose child has no `avatar` and whose member has `null` as login and email is read with `null` values |
| `Deserialize_ReadsNames_WhenCaseDiffers` | `{"Id":"...","DISPLAYNAME":"Mia","avatar":null}` is read as `ChildProfileResponse` |
| `Serialize_EqualsWebOptions_WhenNameIsNotAscii` | for `new ChildProfileRequest("Лёва <3")` the text equals `JsonSerializer.Serialize(value, JsonSerializerOptions.Web)` |

- [ ] **Step 3: Run PANEL TESTS.** Expected: the build fails, because `PanelJsonContext` does not exist.

- [ ] **Step 4: Implement.** The body is `JsonContent.Create(content.Value, content.TypeInfo)`. The problem details are read with `PanelJsonContext.Default.JsonElement`. No call of `JsonSerializer` in the panel takes options or only a type.

- [ ] **Step 5: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

- [ ] **Step 6: Prove the build failure.** Remove the `JsonSerializable` line of `ChildProfileResponse` and use its property in a scratch line: the build fails with `CS1061` or `CS0117`. Undo both. The result goes into the story notes (Task 7).

---

### Task 2: Texts without a platform

**Files:**
- Modify: `Shell/ShellText.resx`, `Shell/ShellText.ru.resx` (`WelcomeText`), `Ui/UiText.resx`, `Ui/UiText.ru.resx` (`UnavailableText`)
- Test: `Texts/TextFileTests.cs`, `Shell/UnavailablePageTests.cs`, `Ui/ServiceUnavailableMessageTests.cs`

- [ ] **Step 1: Write the failing test** `TextFiles_NameNoPlatform_WhenTheyAreScanned` in `TextFileTests`: over all `*Text.resx` and `*Text.ru.resx`, no value matches `\b(PCs?|computers?|Windows)\b` or `\bПК\b|компьютер`, without regard to case. Read only the `value` elements of `data`, because the `resheader` elements contain `System.Windows.Forms`. An empty private list `_platformTexts` of `file: key` holds the exceptions. The failure names file and key.

- [ ] **Step 2: Run PANEL TESTS.** Expected: this test fails and names `WelcomeText` and `UnavailableText`.

- [ ] **Step 3: Change the four texts** to the wording of the spec, table "Texts". The other sentences of both texts stay. Change the expected texts of the two existing tests.

- [ ] **Step 4: Run PANEL TESTS.** Expected: all pass.

---

### Task 3: Name field and loading message in `Ui`

**Files:**
- Create: `Ui/NameCheck.cs`, `Ui/NameField.razor`, `Ui/NameField.razor.css`, `Ui/LoadingMessage.razor`
- Modify: `Ui/UiText.resx`, `Ui/UiText.ru.resx`
- Test: `Ui/NameCheckTests.cs`, `Ui/NameFieldTests.cs`

**Interfaces, produced:**

```csharp
internal enum NameProblem { None, Empty, TooLong, BadCharacters }

internal static class NameCheck
{
    public static NameProblem Of(string name, int maxLength); // checks the trimmed name
}
```

`NameField` parameters: `Label`, `Hint` (optional), `Value` with `ValueChanged`, `MaxLength`, `Problem` (`NameProblem`). It shows the text for the problem, links hint and message with `aria-describedby`, and sets `aria-invalid`. It has no `maxlength` attribute, because that cuts a pasted name without a word. `LoadingMessage` is a `role="status"` with "Loading" / "Загрузка".

Texts in `UiText`: `NameEmpty` "Enter a name." / "Введите имя или название."; `NameTooLong` "Use at most {0} characters." / "Не больше {0} символов."; `NameBadCharacters` "The name has characters that cannot be used. Type it again by hand." / "В названии есть недопустимые символы. Введите его вручную."

- [ ] **Step 1: Write the failing tests.** `Of_ReturnsProblem_WhenNameIsChecked`, limit 40:

| Name | Result |
|---|---|
| empty, `"   "` | `Empty` |
| 40 letters; 40 letters with two spaces on each side | `None` |
| 41 letters | `TooLong` |
| `"a\tb"`, `"a\u200Bb"`, `"a\u2028b"`, `"a\u2029b"`, `"a\uD800"` | `BadCharacters` |
| `"Mia 🙂"`, `"Лёва"`, `"<b>Mia</b>"` | `None` |

`NameFieldTests`: the label belongs to the input; each problem shows its text and `aria-invalid="true"`; `None` shows no message; typing calls `ValueChanged`; the texts exist in Russian.

- [ ] **Step 2: Run PANEL TESTS.** Expected: the build fails.

- [ ] **Step 3: Implement.** The character rule is the one of `InvisibleNameCharacters` in `Brushka.BuildingBlocks.Domain`: runes of the categories `Control`, `Format`, `LineSeparator`, `ParagraphSeparator`, and text that is not valid UTF-16. It is written again, because the panel references no server project (ADR-0017); one comment says that both must stay equal.

- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 4: Family client and time zones

**Files** (in `Features/Family/`):
- Create: `IFamilyClient.cs`, `FamilyClient.cs`, `FamilyResults.cs`, `ITimeZones.cs`, `BrowserTimeZones.cs`, `TimeZoneChoice.cs`
- Modify: `Bootstrap/PanelBootstrap.cs` (`AddFamily`: both services, and `TimeProvider.System`)
- Test: `Features/Family/FamilyClientTests.cs`, `Features/Family/BrowserTimeZonesTests.cs`

**Interfaces, produced:**

```csharp
internal interface IFamilyClient
{
    Task<CreateFamilyResult> CreateFamily(string name, string timeZone, CancellationToken cancellationToken);
    Task<AddChildResult> AddChild(Guid familyId, string name, CancellationToken cancellationToken);
    Task<RenameChildResult> RenameChild(Guid familyId, FamilyChildResponse child, string name, CancellationToken cancellationToken);
    Task<RemoveChildResult> RemoveChild(Guid familyId, Guid childId, CancellationToken cancellationToken);
    Task<DevicePresenceResult> FindDevices(Guid familyId, CancellationToken cancellationToken);
}

internal union CreateFamilyResult(FamilyResponse, EmailNotConfirmedError, FamilyExistsError, InvalidInputError, SessionLostError, ServiceUnavailableError);
internal union AddChildResult(ChildProfileResponse, FamilyNotFoundError, InvalidInputError, SessionLostError, ServiceUnavailableError);
internal union RenameChildResult(ChildProfileResponse, ChildNotFoundError, InvalidInputError, SessionLostError, ServiceUnavailableError);
internal union RemoveChildResult(ChildRemoved, SessionLostError, ServiceUnavailableError);
internal union DevicePresenceResult(DevicesFound, NoDevicesYet, SessionLostError, ServiceUnavailableError);
internal sealed record InvalidInputError(IReadOnlyList<string> Messages);
// SessionLostError and ServiceUnavailableError are the existing types of Api. The other cases are new, empty sealed records.

internal interface ITimeZones
{
    string LocalId { get; }
    IReadOnlyList<TimeZoneChoice> List();
}
internal sealed record TimeZoneChoice(string Id, string Label);
```

| Method | Request | Operation | Success | Refusals |
|---|---|---|---|---|
| `CreateFamily` | `POST /api/v1/families`, `CreateFamilyRequest` | `families.create` | answer | `403` with type `email-verification-required`, `409`, `400` |
| `AddChild` | `POST /api/v1/families/{familyId}/children`, `ChildProfileRequest(name)` | `children.add` | answer | `404`, `400` |
| `RenameChild` | `PUT /api/v1/families/{familyId}/children/{childId}`, `ChildProfileRequest(name, child.Avatar)` | `children.update` | answer | `404`, `400` |
| `RemoveChild` | `DELETE /api/v1/families/{familyId}/children/{childId}` | `children.remove` | `204` and `404` | - |
| `FindDevices` | `GET /api/v1/families/{familyId}/devices` | `devices.list` | empty list or not | - |

- `InvalidInputError.Messages` are all texts of `FieldErrors`. A `400` without texts and every refusal that is not in the table are `ServiceUnavailableError`.
- The four writes call `IParentFamily.ReportChange` in a `finally`, once. `FindDevices` never does.

- [ ] **Step 1: Write the failing tests.** With a substituted `IApiClient` and `IParentFamily`:
  - `<Method>_SendsRequest_WhenCalled` for each method: method, address, operation, and the value of the content; `RenameChild` keeps the avatar key `old-key` and the ID of the child; `AddChild` has a `null` avatar.
  - `<Method>_ReturnsResult_WhenApiAnswers` for each method with every row of the table, `400` with and without texts, `403` with another type, `429`, a lost session, and unavailable.
  - `<Method>_ReportsChange_WhenRequestEnds` for each write after success, `400`, unavailable, and an `OperationCanceledException`: received once, and the exception reaches the caller.
  - `FindDevices_ReportsNoChange_WhenCalled`.
  - `BrowserTimeZones` with `FakeTimeProvider` (local zone `Europe/Berlin`, time 2026-12-31): `LocalId` is `Europe/Berlin`; the list has that ID exactly once with the label `Europe/Berlin (UTC+01:00)`; with the time 2026-07-01 the label ends with `(UTC+02:00)`; the list is sorted by ID with an ordinal comparer. A local zone made with `TimeZoneInfo.CreateCustomTimeZone("Test/Zone", ...)`, which no system has, is in the list exactly once. `America/St_Johns` gives `(UTC-03:30)` as local zone in December.

  The test project references `Microsoft.Extensions.TimeProvider.Testing`, which other test projects already use.

- [ ] **Step 2: Run PANEL TESTS.** Expected: the build fails.

- [ ] **Step 3: Implement.** `BrowserTimeZones` takes a `TimeProvider` and uses `LocalTimeZone`, `GetUtcNow()`, and `TimeZoneInfo.GetSystemTimeZones()`.

- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 5: Page of the family

**Files:**
- Modify: `Addresses/ScreenAddresses.cs`, `Features/Family/FamilyScreen.razor`, `FamilyText.resx`, `FamilyText.ru.resx` (`NotReady` goes)
- Create in `Features/Family/`: `CreateFamilyForm.razor`, `FamilyOverview.razor`, `ChildPicture.razor`, and their `.razor.css`
- Test: `Features/Family/FamilyScreenTests.cs`, `PanelContext.cs`, `Shell/NavigationTests.cs`

**Interfaces, produced:**

```csharp
// ScreenAddresses
public const string NewChild = "/family/children/new";
public const string ChildRoute = "/family/children/{ChildId:guid}";
public static string Child(Guid childId);
```

- State lives in the screen (ADR-0032), the input and the result of the name check included: the forms only show parameters and report.
- `CreateFamilyForm`: `Name` and `TimeZone` with their `Changed` callbacks, `Zones`, `NameProblem`, `IsSaving`, `IsEmailUnconfirmed`, `IsUnavailable`, `Messages`, `OnSubmit` (`EventCallback`). It renders `ServiceUnavailableMessage`, whose "Try again" calls `OnSubmit`. The screen checks the name and sends the trimmed one, so a repeated try sends what is in the fields now.
- `FamilyOverview`: `Family` (`FamilyResponse`), `ShowsDeviceHint`.
- `PanelContext` substitutes `IParentFamily`, `IFamilyClient`, and `ITimeZones` and exposes them as `ParentFamily`, `FamilyClient`, and `TimeZones`. Defaults: `NoFamilyYet`; zones `Europe/Berlin` (local) and `Asia/Tokyo`; `NoDevicesYet`.

- [ ] **Step 1: Write the failing tests** in `FamilyScreenTests` (`[SetUICulture("en")]`):

| Test | Assertions |
|---|---|
| `Open_ShowsLoading_WhenFamilyIsNotLoaded` | `role=status` with "Loading" |
| `Open_ShowsForm_WhenParentHasNoFamily` | heading "Create your family"; `Europe/Berlin` is selected; no list |
| `Open_ShowsRetry_WhenFamilyIsUnavailable` | the message; its button calls `Get` again and the family appears |
| `Open_ShowsNothing_WhenSessionIsLost` | no message and no form in `main` |
| `Submit_CreatesFamily_WhenInputIsValid` | name `"  Smith "`, zone `Asia/Tokyo`: `CreateFamily("Smith", "Asia/Tokyo")` once; the overview "Family Smith" follows from a new `Get` |
| `Submit_SendsNothing_WhenNameIsRefused` | empty and 61 letters: message at the field, no call |
| `Submit_SendsOnce_WhenPressedTwice` | a pending save: the submit button is disabled, one call |
| `Submit_ShowsFamily_WhenItAlreadyExists` | `FamilyExistsError`, then `Get` returns a family: overview, no alert |
| `Submit_AsksToConfirmEmail_WhenItIsUnconfirmed` | the text of the spec; name and zone stay |
| `Submit_ShowsMessages_WhenApiRefusesInput` | the messages of `InvalidInputError` in an alert; input stays |
| `Submit_KeepsInput_WhenServiceIsUnavailable` | the message; name and the chosen zone `Asia/Tokyo` stay |
| `Submit_ShowsNoMessage_WhenSessionIsLost` | `SessionLostError`: no alert, one call |
| `Retry_SendsCurrentInput_WhenNameWasEdited` | after a failure the name changes to `Jones`; "Try again" sends `Jones` once |
| `Open_ShowsEmptyList_WhenFamilyHasNoChildren` | the empty text; "Add a child" leads to `/family/children/new` and has the main style; `FindDevices` not called |
| `Open_ListsChildren_WhenFamilyHasSome` | names in the order of the API; each row links to `/family/children/{id}`; the picture is `aria-hidden`; a child named `<b>Mia</b>` appears as this text |
| `Open_ShowsHint_WhenFamilyHasNoDevice` | the hint; its link leads to `/devices` |
| `Open_ShowsNoHint_WhenDevicesExistOrAreUnknown` | cases found, unavailable, lost session, pending: no hint, no alert, the list is shown |

  `NavigationTests`: the heading at `/family` is "Create your family", and `/family/children/new` marks only "Family".

- [ ] **Step 2: Run PANEL TESTS.** Expected: the build fails.

- [ ] **Step 3: Implement.** The screen shows the family first and then asks for devices. Loading uses a lifetime token that `Dispose` cancels, as `SessionGate` does; a write gets `CancellationToken.None`. The picture is one inline SVG of our own in `currentColor` on a round token background, for every child and every key.

- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 6: Pages of a child

**Files** (in `Features/Family/`):
- Create: `NewChildScreen.razor`, `ChildScreen.razor`, `ChildForm.razor`, `RemoveChildConfirmation.razor`, and their `.razor.css`
- Modify: `FamilyText.resx`, `FamilyText.ru.resx`
- Test: `Features/Family/NewChildScreenTests.cs`, `Features/Family/ChildScreenTests.cs`

**Interfaces, consumed:** everything of Tasks 3 to 5.

- `ChildForm`: `Name` with `NameChanged`, `NameProblem`, `SubmitLabel`, `IsSaving`, `IsUnavailable`, `Messages`, `UnavailableNote` (optional fragment), `OnSubmit` (`EventCallback`). State and retry as in `CreateFamilyForm`.
- `RemoveChildConfirmation`: `Name`, `IsSaving`, `IsUnavailable`, `OnConfirm`, `OnCancel`.

- [ ] **Step 1: Write the failing tests** (`[SetUICulture("en")]`):

| Fixture: test | Assertions |
|---|---|
| New: `Submit_AddsChild_WhenNameIsValid` | `AddChild(familyId, "Mia")` once for `" Mia "`; the address is `/family`, and the history entry is replaced |
| New: `Submit_SendsNothing_WhenNameIsRefused` | empty and 41 letters |
| New: `Submit_WarnsAboutDuplicate_WhenServiceIsUnavailable` | the message, the text that the child may already be in the list, a link to `/family`; the name stays |
| New: `Submit_ShowsMessages_WhenApiRefusesInput` | the messages in an alert; the name stays |
| Both: `Submit_SendsOnce_WhenPressedTwice` | a pending save: the submit button is disabled, one call |
| Both: `Submit_ShowsNoMessage_WhenSessionIsLost` | `SessionLostError`: no alert, the address stays |
| Both: `Retry_SendsCurrentInput_WhenNameWasEdited` | as in Task 5 |
| New: `Submit_OpensFamily_WhenFamilyIsGone` | `FamilyNotFoundError`: `/family` |
| New: `Submit_StaysOnOtherPage_WhenParentLeftDuringSave` | a pending save, navigation to `/devices`, then success: the address stays `/devices`; the token of the call is not cancelled |
| Both: `Open_OpensFamily_WhenParentHasNoFamily` | `/family`, replaced entry |
| Both: `Open_ShowsRetry_WhenFamilyIsUnavailable` | as in Task 5 |
| Child: `Open_ShowsName_WhenChildExists` | heading and field; `<b>Mia</b>` appears as this text |
| Child: `Open_SaysProfileIsGone_WhenChildIsUnknown` | "This profile no longer exists." and a link to `/family`; no form |
| Child: `Submit_RenamesChild_WhenNameIsValid` | `RenameChild` gets the child with its avatar key and `"Max"`; `/family`, replaced entry |
| Child: `Submit_SaysProfileIsGone_WhenChildWasRemoved` | `ChildNotFoundError` |
| Child: `Submit_ShowsMessages_WhenApiRefusesInput` | messages; input stays |
| Child: `Submit_KeepsInput_WhenServiceIsUnavailable` | the message without the note about a duplicate; the new name stays |
| Child: `Remove_AsksFirst_WhenPressed` | no call; the question names the child; the text names profile, limits, usage history, and all devices; the form is gone |
| Child: `Cancel_ShowsForm_WhenRemovalIsNotWanted` | no call; the form is back |
| Child: `Confirm_RemovesChild_WhenPressedTwice` | a pending removal: one call, buttons disabled; after success `/family`, replaced entry |
| Child: `Confirm_ShowsNoMessage_WhenSessionIsLost` | `SessionLostError`: no alert, the address stays |
| Child: `Confirm_KeepsQuestion_WhenServiceIsUnavailable` | the message inside the confirmation; "Try again" calls `RemoveChild` again |

- [ ] **Step 2: Run PANEL TESTS.** Expected: the build fails.

- [ ] **Step 3: Implement.** Routes by `@attribute [Route(...)]`. After opening the confirmation the focus goes to its heading (`tabindex="-1"`), after "Do not remove" to the button "Remove child", both with `ElementReference.FocusAsync` in `OnAfterRenderAsync`. "Remove for good" uses `--color-danger` and `--color-on-danger`. A new operation removes the message of the last one.

- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 7: Checks and documentation

**Files:** the list under "Documentation" in the spec, with the content it names for each file.

- [ ] **Step 1: Published panel.** Run the published (trimmed) panel with the real API and provider as in `docs/operations/server-development.md`. Browser zone `Asia/Tokyo`: it is preselected. Create a family, add, rename, and remove a child; every request succeeds, and the console has no error. With the browser zone `Europe/Kiev` a family is created too. A parent with an unconfirmed email sees the text; if the provider does not let such a parent sign in, answer the request with a scripted `403` and say so in the notes.
- [ ] **Step 2: Sizes and keyboard.** Chromium at 360 px and 1440 px, English and Russian, every state of the spec's tables with scripted answers, a family name of 60 and a child's name of 40 letters without spaces: no sideways scrolling, no cut text, everything works with the keyboard.
- [ ] **Step 3: Android.** With the skill `android-check`: the forms "Create a family", "Add a child", and "Child" in portrait and landscape, with the keyboard open. The focused field is visible, and the submit button can be reached.
- [ ] **Step 4: Fix what the checks find,** each defect with a test (`.agents/workflow.md`, Definition of done).
- [ ] **Step 5: Write the documentation.** The e2e scenarios have the status `Planned: E15-F03-S01`. The notes of the story have the date and result of Steps 1 to 3 and of Task 1, Step 6. E09-F07-S02 is in M2, so the M1 list and count in `docs/backlog/README.md` stay.
- [ ] **Step 6: Final verification** from `src/`: `dotnet csharpier check .`; `dotnet build web.slnf`; `dotnet test --solution web.slnf`; `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: no warnings, all pass. `git diff origin/main --stat` shows no file in `src/server`, `src/windows`, `src/web/host`, or `src/shared`.
