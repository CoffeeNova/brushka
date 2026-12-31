# Family setup screens

Story: E09-F07-S01
Communication: comm/e09-f07-s01

The channel is local (`story-comm.sh init --local`): the developer works in this clone or one of its worktrees. The story branch `feat/e09-f07-s01-family-setup-screens` is checked out in `E:\Repository\game-over-worktrees\E09-F07-S01`.

## Intent

A parent who has just registered sees an empty section "Family". This story takes them to a working family: create it, then add, rename, and remove children. The main situation is a parent with a phone who wants the simplest possible process (owner).

The panel also starts to send JSON bodies, so all its JSON moves to source-generated code, which survives trimming.

Goals:

- A new parent reaches "family with a child" with two short forms and always sees one main action.
- Nothing is lost silently: a failed save keeps the input and says what to do.
- A type that the JSON context does not know fails the build.

Non-goals: choosing an avatar (new story E09-F07-S02), adding a device (E09-F06-S01), members, invitations, PINs, audit log, changing or deleting a family, the approved design (E09-F01-S02), live updates (E11-F01), any change of the API or the panel host.

Anti-goals: a setup wizard whose steps lead to placeholders, dialogs over the page, automatic retries, texts that name a platform.

## Decisions of the owner (2026-12-31)

1. No avatar choice now. Every child has the same neutral placeholder picture. The designer's set and the choice go into a new story, E09-F07-S02. Reason: the keys stay in the database, and keys invented now may not fit the drawings.
2. After creating the family the parent sees the family page with an empty list, a short text, and one main button "Add a child". With the first child a hint names the next step: install Brushka on the child's device and connect it, with a link to "Devices". No wizard.
3. Adding and changing a child have pages of their own. Removing is a step of the page of the child.
4. Texts of the panel say "device", never "PC", "computer", or "Windows", because Brushka will support other platforms. A platform is named only where the text is useless without it, for example install instructions for one system.
5. The two existing texts that say "PCs" are corrected in this story.
6. Family names are not unique, and neither are names of children. The API has no such check, and the panel never says that a name is taken.
7. The behavior in the tables below (hint, unconfirmed email, second tab, removed child, unavailable service) was shown to the owner, who had no objection.

## Approaches

Where a child is added, changed, and removed:

| Approach | Trade-off | Outcome |
|---|---|---|
| Pages of their own | "Back" on a phone closes the form and not the section, the keyboard covers nothing, there is room for the avatar choice and the later confirmation of the legal guardian. One more navigation, and the ID of the child is in the address (a random GUID that opens nothing for another family) | Chosen by the owner |
| Everything on the family page | Fewest steps, but "Back" loses the input, and the form must move out when avatars arrive | Rejected |
| Dialogs over the list | Usual on a computer, but tight with a phone keyboard, and needs JavaScript, focus handling, and handling of "Back" | Rejected |

How JSON types reach `IApiClient`: like the server (ADR-0025), the caller passes a `JsonTypeInfo<T>`. The story asks for this shape, and it is the only one of the three that fails the build. A resolver set in the options reports a missing type only at run time, and a lookup by `typeof(T)` does the same.

## Screens

Styles are temporary: theme tokens only, the look of the existing pages. Mockups were shown to the owner; content and order are what counts.

| Screen | Address | Content |
|---|---|---|
| Create a family | `/family`, while the parent has no family | Heading, one sentence, name, time zone with the browser's zone selected and the reason why it matters, "Create family" |
| Family | `/family` | "Family {name}", heading "Children", the list or the empty text, "Add a child" (the main button while the list is empty, a normal one otherwise), the hint |
| Add a child | `/family/children/new` | Link back to the family, name, hint that a nickname is enough, "Add" |
| Child | `/family/children/{childId}` | Link back, the child's name as heading, name field, "Save", and apart from it "Remove child" |
| Confirm the removal | Same address, replaces the form | Question with the name, what is deleted for good, "Do not remove", "Remove for good" |

- A row of the list shows the placeholder picture and the name, and is one link to the page of the child. The picture is decoration (`aria-hidden`).
- `ScreenAddresses` gets `NewChild` and the route and address of a child. The navigation keeps "Family" marked on all of them.
- After "Add", "Save", and a removal the parent is at `/family`. The form's history entry is replaced, so "Back" does not open it again.
- `/family/children/new` and a child's address without a family lead to `/family`, also with a replaced entry.
- Enter submits a form. While a request runs, its buttons are disabled and the button shows that it is saving, so a second press sends nothing.
- When the confirmation opens or closes, the focus moves to its heading or back to "Remove child", so that a keyboard and a screen reader follow.
- A long name (60 or 40 characters without spaces) wraps and never widens the page.

### Hint for the next step

Shown when the family has a child and no device. For this the family page reads `GET /api/v1/families/{familyId}/devices` after the family is shown. While the answer is missing, or when it is a failure, there is no hint and no error, because the page works without it. No request is sent for a family without children.

### Time zone

- The choice is a native selection list of the IANA zones that .NET has in the browser, sorted by ID. An entry reads `Europe/Berlin (UTC+01:00)`, with the offset of today.
- The selected zone is `TimeProvider.LocalTimeZone`. When the list lacks its ID, it is added.
- Checked on 2026-12-31: the browser runtime of .NET 11.0.1 takes the local zone from the browser. The base image of the API knows the old names that Chrome reports, for example `Europe/Kiev` and `Asia/Calcutta`, so no conversion is needed. A later .NET may [report UTC instead](https://github.com/dotnet/runtime/issues/138563); the check in the published panel below covers this.

### Input rules

The panel checks a name before sending and says what is wrong in the parent's language, next to the field:

- Spaces at both ends are removed, also before sending.
- Empty: refused.
- Longer than 60 (family) or 40 (child) UTF-16 units: refused, as the API counts.
- Control, format, line separator, and paragraph separator characters, and broken surrogates: refused, the rule of `InvisibleNameCharacters` in the API.

This checks the form of the input as E09-F06-S01 already plans for device names, and is no domain logic (ADR-0017). The API still decides. When it refuses with `400` anyway, its field errors are shown next to the form (`.agents/rules/web.md`).

### Failures

| Answer | Create family | Add child | Rename child | Remove child |
|---|---|---|---|---|
| `400` | Errors of the API next to the form | Same | Same | - |
| `403` with type `email-verification-required` | "Confirm your email address, then sign out and sign in again." Input stays | - | - | - |
| `409` | Load the family and show it, no message | - | - | - |
| `404` | - | Load the family again: show `/family` | "This profile no longer exists." with a link to the family | Counts as removed: go to the list |
| `503`, other `5xx`, no connection, timeout | `ServiceUnavailableMessage`, input stays, the parent repeats | The same, plus a text that the child may already be in the list, with a link to it | `ServiceUnavailableMessage`, input stays | `ServiceUnavailableMessage`, the confirmation stays |
| `401` | Nothing: `Session` shows the welcome page | Same | Same | Same |
| Any other refusal | As unavailable | Same | Same | Same |

- "Try again" of the message sends the same request once.
- A second try of "create family" after a lost answer gets `409` and so ends at the family. Rename and removal can be repeated without harm. Adding cannot, hence its extra text.
- When the family itself cannot be loaded, every screen shows `ServiceUnavailableMessage` with "Try again", which loads again.
- An address with an unknown child ID shows "This profile no longer exists."
- A running write is not cancelled when the parent leaves the page: they pressed "Save". The screen does not navigate after it was left.

## Structure

All in `Features/Family` unless named otherwise (ADR-0032).

- `IFamilyClient`: create a family, add, rename, and remove a child, and tell whether the family has devices. One union per operation, with the API's DTOs as success values. After every write, whatever its result, it calls `IParentFamily.ReportChange`, also when the call ends with an exception.
- Renaming sends the stored avatar key back, because `PUT` replaces both fields and would delete it. Adding sends `null`.
- Screens get the family from `IParentFamily`, never from a request of the feature.
- The list of zones and the local zone come through an interface of the feature, so that a test on Windows does not get Windows zone names.
- `Ui` gets a name field (label, hint, limit, value, message) with the check above, because the device name of E09-F06-S01 has the same rules, and a loading message. Their messages are the same in every feature, so they are in `UiText`.
- `FamilyScreen` shows one of two child components, "create" or "family", so each file stays small.

## JSON

- `Api` has one `PanelJsonContext` with the web defaults (`JsonSerializerDefaults.Web`) and every type that the panel sends or reads: the types used today, `CreateFamilyRequest`, `ChildProfileRequest`, `ChildProfileResponse`, and the list of `DeviceResponse`.
- `IApiClient.Send<T>` takes a `JsonTypeInfo<T>`. A body is an `ApiContent` made by a generic method from a value and its `JsonTypeInfo<T>`, as in ADR-0025. The panel calls no `JsonSerializer` method that takes options or finds a type at run time.
- A missing type fails the build, because the property of the context does not exist. The developer shows this once with a planted type and records it in the notes.
- The bytes stay the same: camel case, `null` members written, names read without regard to case, numbers read from strings.
- Tests of `Api` with types of their own use a context of the test project.

## Texts

English, with the Russian meaning. The developer may polish the wording, but not the facts or the word "device".

| Place | English | Russian |
|---|---|---|
| Create: heading, text | Create your family. Your family has your children and their devices. | Создайте семью. В семью входят ваши дети и их устройства. |
| Create: fields | Family name; Time zone | Название семьи; Часовой пояс |
| Create: time zone hint | A new day starts at midnight in this time zone, and the daily time starts again. | По нему начинается новый день: в полночь дневное время отсчитывается заново. |
| Family: heading, empty list | Family {0}; Nobody is here yet. Add a child to set up their screen time. | Семья «{0}»; Здесь пока никого нет. Добавьте ребёнка, чтобы настроить для него экранное время. |
| Hint | Next: connect a device. Install Brushka on your child's device. It will show a code for connecting. Button: Go to devices | Дальше: подключите устройство. Установите Brushka на устройство ребёнка, и на нём появится код для подключения. Кнопка: Перейти к устройствам |
| Name hint | A first name or a nickname is enough. No surname is needed. | Достаточно имени или прозвища, фамилия не нужна. |
| Removal | Remove the profile of {0}? This is deleted for good: the profile, the limits, the usage history. Brushka will stop limiting this child's time on all their devices. You cannot undo this. | Удалить профиль «{0}»? Будут навсегда удалены: профиль ребёнка, его лимиты, история использования. Brushka перестанет ограничивать время этого ребёнка на всех его устройствах. Отменить удаление нельзя. |
| `ShellText` WelcomeText, second sentence | Set the limits for your family's devices from anywhere. | Настраивайте ограничения для устройств семьи откуда угодно. |
| `UiText` UnavailableText, first sentence | The devices keep following the rules. | Устройства продолжают соблюдать правила. |

## Security and privacy

- No new kind of data about children, no change of the API, no new dependency, no cost.
- The hint "a nickname is enough" supports data minimization.
- No name, address, or ID reaches the browser's log: `Api` already logs only the operation, and new operations have fixed names. The new screens log nothing with input.
- Names are written by Blazor as text, never as `MarkupString`.
- Family isolation is the API's work and has its tests there. The panel shows a foreign child ID as "no longer exists", because it looks it up only in the parent's own family.

## Acceptance criteria and tests

All are unit tests in `Brushka.Web.Panel.UnitTests` (bUnit for screens, with `IFamilyClient` and `IParentFamily` substituted). No endpoint is added or changed, so there is no integration minimum to meet (`.agents/rules/tests.md`, Choosing the test level).

| Criterion | Tests |
|---|---|
| A parent without a family is guided to create one, time zone from the browser | The form appears for `NoFamilyYet`; the local zone is selected, also when the list lacks it; submit sends the trimmed name and the zone; the family appears afterwards; each failure of the table |
| List of children with add, rename, remove (with confirmation) | List, empty list, row links; add and rename send the right values, and rename keeps the avatar key; removal is sent only after the confirmation, which names the child and what is deleted; "Do not remove" sends nothing; each failure of the table; the history entry is replaced; a second press sends nothing |
| Hint | Shown with a child and no device; absent with a device, without children, and after a failure |
| Name check | Empty, spaces, exact limit, one over, control, format, separators, broken surrogate, a normal emoji accepted |
| `IFamilyClient` | Method, address, operation name, and body of each request; every answer mapped; `ReportChange` after success, refusal, unavailable, and an exception |
| JSON is source-generated and unchanged | The existing tests of `ApiClient` pass with unchanged expected JSON; the exact bodies of `CreateFamilyRequest` and `ChildProfileRequest` (with and without an avatar); a `null` avatar and missing optional members are read |
| Texts name no platform | A test over all English and Russian text files of the panel refuses "PC", "PCs", "computer", "Windows", "ПК", and "компьютер" with its endings. A text that has to name a platform later is an entry in an exception list of the test |

`NavigationTests`, `UnavailablePageTests`, and `ServiceUnavailableMessageTests` change because the page `/family` and the text changed.

Checked by the developer agent and recorded in the notes of the story:

- The published (trimmed) panel with the real API and provider: create a family, add, rename, and remove a child, that is, JSON bodies and their answers, and the preselected time zone with the browser set to another zone than UTC.
- Chromium at 360 px and 1440 px in both languages: no sideways scrolling, longest names, keyboard only.
- Chrome on the Android emulator (skill `android-check`): with the keyboard open the focused field is visible and the submit button can be reached, portrait and landscape.

## Documentation

- `docs/backlog/epics/E09-web-panel.md`:
  - E09-F07-S01: "avatar choice" leaves the criteria, the placeholder and the owner's decisions go into the notes, status `Done`.
  - New story E09-F07-S02 "Avatars of children", Milestone M2, Todo, depends on E09-F07-S01 and E07-F09-S02. Criteria: the designer's set (about 12, licenses checked against ADR-0011) is in the panel; a parent chooses an avatar when adding and changing a child; a child without an avatar or with an unknown key has the placeholder; the keys are fixed and listed in one place, because they are stored; e2e scenarios.
  - E09-F06-S01 notes: the instructions show a short address that a parent can type on the child's device, because the panel is usually open on a phone.
- `docs/backlog/epics/E12-distribution.md`, E12-F05: the download page needs a short address that is easy to type.
- `.agents/rules/web.md`: texts say "device" and name no platform (decision 4); JSON types go into `PanelJsonContext`; names are checked with the name field of `Ui`.
- `docs/architecture/decisions/0032-web-panel-structure.md`: the JSON context in `Api` and the reason; a write reports a change after every result; writes are not cancelled when the screen is left.
- `docs/design/ui-design-brief.md`: the panel's texts say "device"; WP-05, WP-20, and WP-23 follow; WP-22 says that the avatars come with E09-F07-S02. Agent and installer entries stay.
- `docs/operations/test-scenarios/e2e/web/`: new `family.md` (`WEB-FAM-01` and on: create a family, unconfirmed email, add, rename, remove, lost answer); `shell.md` `WEB-SHL-04` gets the new text; `sign-in.md` `WEB-SIG-07` ends the session by deleting the cookie and using a screen, as its note asks.
- `.agents/rules/tests.md`: every new shared helper.

## Left to the developer

Names of components and unions, markup, CSS within the theme tokens, the drawing of the placeholder (own SVG or CSS, no foreign asset), and how the saving state looks.

## Open

Nothing.
