# Add a Device Implementation Plan

Story: E09-F06-S01
Communication: branch `comm/e09-f06-s01` (local channel, never pushed), file `communication.md`, script `.agents/scripts/story-comm.sh`

> **For agentic workers:** implement this plan task by task with superpowers:executing-plans or superpowers:subagent-driven-development. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** A parent connects a PC to the family in the panel, by typing its code or by opening its link.

**Architecture:** One screen `/devices/add` in `Features/Devices` holds the state and shows one step component at a time. It talks to the API through `IDeviceClient`. All steps after the code share one marked entry of the browser history.

**Tech Stack:** .NET 11, C# 15, Blazor WebAssembly, System.Text.Json source generation, NUnit, Shouldly, NSubstitute, bUnit.

**Spec:** `docs/superpowers/specs/2026-12-31-add-device-design.md`. Its tables "Steps", "Failures", and "Texts" and its sections "History" and "Structure" are binding; this plan does not repeat them.

## Global Constraints

- **Start condition:** E09-F07-S01 is merged into `main`. Then bring this branch up to date with `origin/main`. If it is not merged, wait and say so in the channel; copy nothing from its branch.
- Read `.agents/rules/csharp.md`, `csharp-style.md`, `web.md`, and `tests.md` first. Run every `dotnet` command from `src/`.
- No change in `src/server`, `src/windows`, `src/shared`, or the API. In `src/web/host` only a log limit, and only when Task 5 finds a leak. No new package.
- Every text exists in English and Russian. Texts name a platform only in the entries that Task 2 lists.
- Theme tokens only, no literal colors or sizes. No JavaScript file, no inline script or style. `history.back` is called through `IJSRuntime`.
- No automatic retry. No code, name, or ID in a log. No `MarkupString`.
- Every type is `internal`, except where Razor needs an enum to be public, as with `NameProblem`. Error records end with `Error`. Test doubles only with `Substitute.For<T>()`.
- A record of the panel that holds the code overrides `ToString` without it, as `ConfirmPairingRequest` does.
- One test has one act. A table row that names several acts or inputs becomes several tests or cases.
- The localizer in a component is always called `Text`.
- Nothing outside `docs/superpowers/` mentions the spec or this plan.
- PANEL TESTS: `dotnet test --project tests/unit/Brushka.Web.Panel.UnitTests/Brushka.Web.Panel.UnitTests.csproj`. FOLDER TESTS: `dotnet test --project tests/fitness/Brushka.Web.ArchitectureTests/Brushka.Web.ArchitectureTests.csproj`.

## Review Focus

1. The parent types the code with a Russian keyboard, so some letters are Cyrillic look-alikes: refused at the field, nothing sent (Task 1).
2. The answer to "Connect" is lost although the PC was connected, and the parent goes back and enters the same code: they reach "Try again" and then "Done", never "The code does not work" (Task 4).
3. "Back" while the confirmation runs, then the answer arrives: "Done" appears, and "Add another device" stays in the panel (Task 4).
4. A device name such as `<b>Den</b>` or an OS version with markup: shown as this text (Task 2).
5. The link is opened by a parent whose family cannot be loaded at first: after "Try again" the code is still filled in (Task 4).

---

### Task 1: Code, client, and JSON

**Files** (in `src/web/panel/Brushka.Web.Panel/`):
- Create in `Features/Devices/`: `PairingCode.cs`, `IDeviceClient.cs`, `DeviceClient.cs`, `DeviceResults.cs`
- Modify: `Api/PanelJsonContext.cs`, `Bootstrap/PanelBootstrap.cs` (`AddDevices`: `IDeviceClient` as transient)
- Test in `src/tests/unit/Brushka.Web.Panel.UnitTests/`: `Features/Devices/PairingCodeTests.cs`, `Features/Devices/DeviceClientTests.cs`, `Api/PanelJsonContextTests.cs`

**Interfaces, produced:**

```csharp
internal static class PairingCode
{
    // The code as "BCDF-GHJK", or null when the text is no code.
    public static string? Read(string? text);
}

internal interface IDeviceClient
{
    Task<PreviewPairingResult> PreviewPairing(Guid familyId, string code, CancellationToken cancellationToken);
    Task<ConfirmPairingResult> ConfirmPairing(Guid familyId, string code, string name, CancellationToken cancellationToken);
}

internal union PreviewPairingResult(PairingPreviewResponse, CodeRefusedError, TooManyRequestsError, FamilyNotFoundError, SessionLostError, ServiceUnavailableError);
internal union ConfirmPairingResult(DeviceResponse, CodeRefusedError, NameRefusedError, PairingUnfinishedError, TooManyRequestsError, FamilyNotFoundError, SessionLostError, ServiceUnavailableError);
internal sealed record NameRefusedError(IReadOnlyList<string> Messages);
internal sealed record PairingUnfinishedError(int RemainingAttempts);
// CodeRefusedError, TooManyRequestsError, FamilyNotFoundError: new, empty sealed records of this feature.
```

`PanelJsonContext` gets `PairingPreviewRequest`, `PairingPreviewResponse`, `ConfirmPairingRequest`, `DeviceResponse`.

| Method | Request | Operation |
|---|---|---|
| `PreviewPairing` | `POST /api/v1/devices/pairings/preview`, `PairingPreviewRequest(familyId, code)` | `pairings.preview` |
| `ConfirmPairing` | `POST /api/v1/devices/pairings`, `ConfirmPairingRequest(familyId, code, name)` | `pairings.confirm` |

| Answer | Result |
|---|---|
| success | the DTO |
| `400` with texts for `userCode`, also together with `name` | `CodeRefusedError` |
| `400` with texts only for `name` (confirmation) | `NameRefusedError` with these texts |
| `404` | `FamilyNotFoundError` |
| `429` | `TooManyRequestsError` |
| `503` whose extension `remainingAttempts` is a whole number of 0 or more (confirmation) | `PairingUnfinishedError` |
| `401` | `SessionLostError` |
| everything else, other `400` included | `ServiceUnavailableError` |

- [ ] **Step 1: Write the failing tests.**
  - `Read_ReturnsCode_WhenTextIsACode`: `BCDF-GHJK`, `bcdfghjk`, `" bcdf ghjk "`, `B-C-D-F-G-H-J-K` all give `BCDF-GHJK`.
  - `Read_ReturnsNull_WhenTextIsNoCode`: null, empty, `BCDF-GHJ`, `BCDF-GHJKL`, `ACDF-GHJK`, `BCDF-GHJ1`, `BCDY-GHJK`, `ВСDF-GHJK` with Cyrillic `В` and `С`, `BCDF_GHJK`, a tab between the groups.
  - `<Method>_SendsRequest_WhenCalled`: method, address, operation, and value of the content.
  - `<Method>_ReturnsResult_WhenApiAnswers`: every row of the table for both methods; `remainingAttempts` as `2`, `0`, `-1`, `1.5`, `"2"`, and missing; `400` without texts; `403`.
  - `PanelJsonContextTests`: `new PairingPreviewRequest(id, "BCDF-GHJK")` gives `{"familyId":"...","userCode":"BCDF-GHJK"}`; `new ConfirmPairingRequest(id, "BCDF-GHJK", "Den")` gives `{"familyId":"...","userCode":"BCDF-GHJK","name":"Den"}`; a preview with `"startedAt":"2026-12-31T12:00:00+00:00"` is read.
- [ ] **Step 2: Run PANEL TESTS.** Expected: the build fails.
- [ ] **Step 3: Implement.** Ignore only the ASCII space and hyphen, turn only ASCII letters into capitals, and compare with `BCDFGHJKLMNPQRSTVWXZ`. One comment says that the rule must stay equal to `UserCode` of the API.
- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 2: The way without failures

**Files** (in `src/web/panel/Brushka.Web.Panel/`):
- Create in `Features/Devices/`: `AddDeviceScreen.razor`, `CodeStep.razor`, `CheckStep.razor`, `NameStep.razor`, `DoneStep.razor`, `CodeProblem.cs`, and `.razor.css` where needed
- Move: `Features/Family/FormMessages.razor` and `.razor.css` to `Ui/`
- Modify: `Addresses/ScreenAddresses.cs`, `Features/Devices/DevicesScreen.razor`, `DevicesText.resx`, `DevicesText.ru.resx`
- Test: `Features/Devices/AddDeviceScreenTests.cs`, `PanelContext.cs`, `Shell/NavigationTests.cs`, `Shell/SessionGateTests.cs` (it expects the old text of `/devices`), `Texts/TextFileTests.cs`

**Interfaces, produced:**

```csharp
// ScreenAddresses
public const string AddDevice = "/devices/add";

public enum CodeProblem { None, Malformed, Refused, TooManyAttempts }
```

- `CodeStep`: `Code` with `CodeChanged`, `Problem`, `ShowsInstructions`, `IsBusy`, `IsUnavailable`, `OnSubmit`.
- `CheckStep`: `Code`, `StartedAt` (`DateTimeOffset`), `OsVersion`, `ClientVersion`, `OnConfirm`, `OnRefuse`. It reads the time and zone from `TimeProvider`.
- `NameStep`: `Name` with `NameChanged`, `NameProblem`, `Messages`, `IsBusy`, `OnSubmit`.
- `DoneStep`: `Name`, `OnAddAnother`.
- `PanelContext` substitutes `IDeviceClient` and exposes it as `DeviceClient`. It registers a `FakeTimeProvider` as `Clock`: 2026-12-31 13:35 UTC, zone `Europe/Berlin`. Existing tests must pass with it.

Entries of `DevicesText` that name a platform, and so go into `_platformTexts` for both files: the first instruction (`InstallTurnOn`), the two labels of the code (`EnterCode`, `CodeFromLink`), and the hint of the name (`NameHint`). `NameHint` has the `comment` of the spec in both files.

- [ ] **Step 1: Write the failing tests** (`[SetUICulture("en")]`, `[SetCulture("en-GB")]`). The preview answers `new("Windows 11 (26300)", "0.1.0", 2026-12-31T13:32Z)`:

| Test | Assertions |
|---|---|
| `Open_ShowsInstructions_WhenOpenedFromThePanel` | heading "Add a device", the three instructions, the placeholder, the code field, a link to `/devices` |
| `Open_ShowsLoading_WhenFamilyIsNotLoaded` | "Loading" |
| `Open_OpensFamily_WhenParentHasNoFamily` | `/family`, replaced entry |
| `Open_ShowsNothing_WhenSessionIsLost` | no alert and no form in `main` |
| `SubmitCode_ShowsCheck_WhenCodeIsValid` | ` bcdf ghjk ` sends `PreviewPairing(familyId, "BCDF-GHJK")` once; the check shows `BCDF-GHJK`, `14:32`, `3 min ago`, both versions, "We cannot verify this", the warning; `ConfirmPairing` not called |
| `SubmitCode_SendsNothing_WhenCodeIsMalformed` | empty, 7 letters, Cyrillic look-alikes: the message at the field, `aria-invalid="true"`, no call |
| `Check_ShowsAge_WhenClockDiffers` | started 30 seconds ago: "just now"; started 2 minutes in the future: only the time |
| `Refuse_EmptiesCode_WhenDeviceIsNotTheirs` | "No": code step with an empty field, no confirmation |
| `Confirm_AsksForName_WhenCodeMatches` | "Yes": heading "Name the device", the example "Potato PC", no confirmation |
| `SubmitName_ShowsDevice_WhenApiAccepts` | ` Den ` sends `ConfirmPairing(familyId, "BCDF-GHJK", "Den")` once; the API answers with the name `Stored`: "Done" shows `Stored`, the placeholder, and a link to `/devices` |
| `SubmitName_SendsNothing_WhenNameIsRefused` | empty, 61 letters, and `a\u200Bb`: each shows its message of `NameField`, no call |
| `Steps_SendOnce_WhenPressedTwice` | pending preview and pending confirmation: button disabled, one call |
| `Steps_ShowText_WhenValuesHoldMarkup` | OS version `<i>x</i>` and device name `<b>Den</b>` appear as this text |
| `AddAnother_StartsAgain_WhenPressed` | instructions and an empty field |
| `Devices_LinksToAddDevice_WhenOpened` | in `/devices`: a link to `/devices/add` with the main style, and "The list of your devices will appear here soon." |

  `NavigationTests`: `/devices/add` marks only "Devices".

- [ ] **Step 2: Run PANEL TESTS.** Expected: the build fails.
- [ ] **Step 3: Implement.** The input of the code has `autocapitalize="characters"`, `autocomplete="off"`, `autocorrect="off"`, and `spellcheck="false"`. The confirmation gets `CancellationToken.None`, the preview the lifetime token of the screen. After a change of the step the focus goes to the heading (`tabindex="-1"`), as `RemoveChildConfirmation` does. The key `NotReady` of `DevicesText` goes.
- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 3: Failures

**Files:**
- Create: `Features/Devices/UnfinishedStep.razor`, `Features/Devices/NoAttemptsStep.razor`
- Modify: `Features/Devices/AddDeviceScreen.razor`, `CodeStep.razor`, `DevicesText.resx`, `DevicesText.ru.resx`
- Test: `Features/Devices/AddDeviceFailureTests.cs`

**Interfaces:** `UnfinishedStep`: `Name`, `Description` (null when the service is unavailable), `IsBusy`, `OnRetry`. With a description it uses `ErrorMessage` with the title "The connection could not be finished." and "Attempts left: {0}." or the text for a busy confirmation. Without one it uses `ServiceUnavailableMessage`. `NoAttemptsStep`: `OnEnterNewCode`.

- [ ] **Step 1: Write the failing tests:**

| Test | Assertions |
|---|---|
| `Open_ShowsRetry_WhenFamilyIsUnavailable` | the message; its button loads again and the code step appears |
| `SubmitCode_ShowsProblem_WhenApiRefuses` | refused and too many: the text of the spec at the field; the code stays; one call |
| `SubmitCode_KeepsCode_WhenServiceIsUnavailable` | `ServiceUnavailableMessage`; its button sends the preview once more |
| `SubmitCode_ShowsNoMessage_WhenSessionIsLost` | no alert |
| `Submit_LoadsFamilyAgain_WhenItIsNotFound` | for preview and confirmation: `ReportChange` once; `NoFamilyYet` opens `/family`; the same family shows the service message, or the unfinished step |
| `SubmitName_ShowsCodeStep_WhenCodeIsRefused` | code step, the code stays, the message for a refused code |
| `SubmitName_KeepsField_WhenApiRefusesName` | texts of the API; the name can be edited and sent again |
| `SubmitName_ShowsAttempts_WhenPairingIsUnfinished` | `PairingUnfinishedError(2)`: "Attempts left: 2", no input in `main`, one call |
| `SubmitName_ShowsNoNumber_WhenServiceIsUnavailable` | `ServiceUnavailableMessage` below the heading "Connecting", no "Attempts left", no input in `main` |
| `SubmitName_AsksToWait_WhenRequestIsBusy` | the text for a busy confirmation, "Try again" |
| `Retry_SendsSameInput_WhenPressed` | the same code and name; a second press during the request sends nothing; success shows "Done" |
| `SubmitName_AsksForNewCode_WhenNoAttemptIsLeft` | `PairingUnfinishedError(0)`: the text, no "Try again"; the button opens the code step with an empty field |

- [ ] **Step 2: Run PANEL TESTS.** Expected: the new tests fail.
- [ ] **Step 3: Implement** the table "Failures" of the spec. A new operation removes the message of the last one.
- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 4: Link of the PC and history

**Files:**
- Modify: `Features/Devices/AddDeviceScreen.razor`
- Test: `Features/Devices/AddDeviceLinkTests.cs`, `Features/Devices/AddDeviceHistoryTests.cs`, `Session/ReturnAddressTests.cs`

**Rules of the state:**
- The query value `code` is read whenever the parameters are set and it is not null: a well-formed one is kept and hides the instructions, and in both cases the address becomes `/devices/add` with a replaced entry. No request is sent.
- The screen knows whether the current history entry is marked. The mark is a constant text in `NavigationOptions.HistoryEntryState`. It is read at the start from `NavigationManager.HistoryEntryState` and updated on `LocationChanged`.
- Showing a step after the code pushes a marked entry only when the current one is not marked. Showing the code step from the screen calls `history.back` only when it is marked.
- `LocationChanged` to `/devices/add` without the mark shows the code step. With the mark it changes nothing. Any other address is ignored.
- The code and name of an unfinished confirmation are kept until success, `CodeRefusedError`, or 0 attempts.

- [ ] **Step 1: Write the failing tests.** "Back" in a test is `Navigation.NavigateTo("/devices/add")` without a state, because bUnit has no browser history:

| Test | Assertions |
|---|---|
| Link: `Open_FillsCode_WhenLinkHasOne` | `/devices/add?code=bcdf-ghjk`: field `BCDF-GHJK`, no instructions, no client call, replaced by `/devices/add` |
| Link: `Open_IgnoresCode_WhenItIsMalformed` | instructions, empty field, no message, replaced by `/devices/add` |
| Link: `SubmitCode_ShowsCheck_WhenCodeCameFromLink` | the check appears; no confirmation without "Yes" and a name |
| Link: `Retry_KeepsCode_WhenFamilyWasUnavailable` | unavailable first, then the family: the field has the code |
| Link: `Open_KeepsLink_WhenParentIsSignedOut` | state `SignedOut`: the welcome page, and the address still has the code |
| `ReturnAddressTests` | case `/devices/add?code=BCDF-GHJK` stays as it is |
| History: `Steps_AddOneEntry_WhenParentGoesOn` | from code to done: one pushed entry with a state and the address `/devices/add` |
| History: `Back_ShowsCode_WhenStepIsOpen` | from check, name, and unfinished: code step with the code; from done and no attempts: empty field |
| History: `Return_GoesBack_WhenScreenShowsCode` | "No", a refused code, "Enter the new code", "Add another device": `JSInterop.VerifyInvoke("history.back")` once each |
| History: `Open_ShowsCode_WhenEntryIsMarked` | a start on a marked entry, as after a reload: code step; the next step pushes nothing |
| History: `Back_KeepsConfirmation_WhenItRuns` | pending confirmation, "Back", then success: "Done", a marked entry is pushed, the token was not cancelled; "Add another device" shows the code step |
| History: `SubmitCode_ShowsUnfinished_WhenCodeIsTheSame` | unfinished, "Back", "Next" with the same code: unfinished step, preview called once in total; "Try again" sends the same name; another code sends a preview |
| History: `Confirmation_StaysOnOtherPage_WhenParentLeft` | pending confirmation, navigation to `/rules`, then success: the address stays |
| History: `Steps_FocusHeading_WhenTheyChange` | the focus call for the heading of the new step |

- [ ] **Step 2: Run PANEL TESTS.** Expected: the new tests fail.
- [ ] **Step 3: Implement.** Unsubscribe from `LocationChanged` in `Dispose`.
- [ ] **Step 4: Run PANEL TESTS and FOLDER TESTS.** Expected: all pass.

---

### Task 5: No code in the logs of the panel host

**Files:**
- Test: `src/tests/integration/Brushka.Web.Host.IntegrationTests/SignIn/SignInTests.cs`
- Modify only on a leak: `src/web/host/Brushka.Web.Host/Bootstrap/WebHostBootstrap.cs` (`_categoryLimits`)

- [ ] **Step 1: Write the test** `SignIn_LogsNoPairingCode_WhenLinkHasOne`: a host of its own with `Logging:Fake:LogLevel:Default` = `Trace`, as in `SignIn_LogsNoPersonalDataOrTokens_WhenOneLogProviderIsSetToTrace`. A new browser navigates to `/devices/add?code=BCDF-GHJK` and then signs in with that return address. The last redirect is exactly `/devices/add?code=BCDF-GHJK`; `LogCapture.AssertContainsNone(host.Logs(), ["BCDF-GHJK"])`.
- [ ] **Step 2: Prove that it can fail.** Remove the limit of `Microsoft.AspNetCore.Hosting.Diagnostics` locally: the test fails. Put it back.
- [ ] **Step 3: Run the test** with `dotnet test --project tests/integration/Brushka.Web.Host.IntegrationTests/Brushka.Web.Host.IntegrationTests.csproj --filter "FullyQualifiedName~SignInTests"`. Expected: it passes. When another category leaks the code, give it a limit in `_categoryLimits` with a comment that names the reason.

---

### Task 6: Checks and documentation

**Files:** the list under "Documentation" in the spec, with the content it names for each file.

- [ ] **Step 1: Published panel** with the real API and provider, as in `docs/operations/server-development.md`. Start pairings with the Bruno request of `docs/operations/api-requests.md`. Connect one device by hand and one from its link with a sign-in in between. Try a wrong code. Press "Back", "Forward", and reload on every step and compare with the section "History" of the spec. The console has no error.
- [ ] **Step 2: Failures, sizes, keyboard.** Chromium at 360 px and 1440 px, English and Russian, every row of the table "Failures" with scripted answers, a name of 60 letters without spaces: no sideways scrolling, no cut text, everything works with the keyboard, and the focus is on the heading after each step.
- [ ] **Step 3: Android.** With the skill `android-check`: code step and name step in portrait and landscape with the keyboard open. The focused field is visible, the button can be reached, and the "Back" gesture returns to the code.
- [ ] **Step 4: Fix what the checks find,** each defect with a test.
- [ ] **Step 5: Write the documentation.** The two new stories are in M2, so the M1 list in `docs/backlog/README.md` stays. The notes of the story have date and result of Steps 1 to 3. `.agents/rules/tests.md`: `PanelContext` also substitutes `IDeviceClient` and has `Clock`. `.agents/rules/web.md`: the platform name rule gets no change.
- [ ] **Step 6: Final verification** from `src/`: `dotnet csharpier check .`; `dotnet build web.slnf`; `dotnet test --solution web.slnf`; `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`. Expected: no warnings, all pass. `git diff origin/main --stat` shows no file in `src/server`, `src/windows`, or `src/shared`.
