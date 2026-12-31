# Add a device

Story: E09-F06-S01
Communication: comm/e09-f06-s01

The channel is local (`story-comm.sh init --local`): the developer works in this clone or one of its worktrees. The story branch `feat/e09-f06-s01-add-device` is checked out in `E:\Repository\game-over-worktrees\E09-F06-S01`.

## Intent

A parent stands at the child's PC with a phone and connects the PC to the family. They install Brushka, enter the code that the PC shows (or scan its QR code), check that it is this PC, and give it a name. It must be easy for the parent, and hard to trick them into connecting a stranger's PC with a code that someone sent.

The first release supports only PCs with Windows 11. Other kinds of devices follow later.

Goals:

- A parent with Brushka installed connects a PC with one short page per step.
- The check of the code is always shown, also when the code came from a link.
- A failure says what to do next and never uses up an attempt by itself.
- What does not exist yet is a visible placeholder (owner).

Non-goals: the QR code and the pairing window on the PC (E07-F07-S01), the device list and the choice of the children (E09-F06-S02), the download page (E12-F05), a QR scanner in the panel, a generator of names (new stories below), renaming or unpairing a device, the approved design (E09-F01-S02), any change of the API.

Anti-goals: automatic retries, a check that can be skipped, a text that says why a code was refused.

## Dependency on E09-F07-S01

That story adds the name field (`Ui/NameField`, `Ui/NameCheck`), `Ui/LoadingMessage`, `Api/PanelJsonContext`, `Api/ApiContent`, the new `IApiClient.Send<T>(request, JsonTypeInfo<T>, token)`, and the test `TextFiles_NameNoPlatform_WhenTheyAreScanned`. The developer starts after it is merged into `main` and brings the story branch up to date with `main` first. Nothing of it is copied.

## Decisions of the owner (2026-12-31)

1. The page begins with the install instructions, and the code field is on the same page below them. Reason: a parent who has installed Brushka enters the code at once.
2. Placeholders stand for everything that does not exist yet: the download page and the choice of the children.
3. The PC shows a QR code in E07-F07-S01. This story defines and builds the page that it opens. The panel has no scanner: the camera of the phone does the same.
4. The code is in the query: `/devices/add?code=BCDF-GHJK`. Reason: it already survives the sign-in. The panel removes it from the address after reading it.
5. One screen with steps, and the steps leave an entry in the history of the browser, so "Back" on a phone returns to the code.
6. The example of a name is "Potato PC", in Russian "Кабачковый ПК". The text files carry a comment that it is a joke to adapt to each language, not to translate.
7. Two later stories: a spike that finds the places for playful names, and a generator that suggests one when a device is added and never suggests a name that is already used.
8. The screens and the behavior below were shown to the owner, who changed only the example of the name.

Texts say "device" and name a platform only where the text is useless without it (owner decision of E09-F07-S01). Here these are the install instructions, the words next to the code, and the example of the name.

## Approaches

| Question | Chosen | Rejected |
|---|---|---|
| Start of the page | Instructions and code on one page | Two pages: less text on each, but one more press every time |
| Code in the link | Query. It reaches the panel host, which does not log queries | Fragment: does not reach the host when the page opens, but the return after the sign-in would have to change, and the sign-in sends it to the host anyway |
| Steps | One screen, steps in the history | Without history: simplest, but "Back" leaves the page and loses the input. An address per step: most code, shared state, and a guard against opening a step directly |

## Address

- `ScreenAddresses.AddDevice` is `/devices/add`. The link of the PC is `<panel>/devices/add?code=XXXX-XXXX`. It is a contract with installed clients, so it stays valid when the panel changes.
- When the screen opens with a well-formed `code`, it keeps the code in memory and replaces the address with `/devices/add`. A malformed code is ignored, and the address is replaced too.
- Opening the link sends no pairing request. The parent presses "Next".
- Without a session the welcome page is shown first and keeps the address, so the sign-in returns to the link with the code. This works today.
- A reload after the code was removed starts with the instructions and an empty field.
- The navigation marks "Devices".

## Steps

| Step | Content |
|---|---|
| Code, opened from the panel | Link back to the devices, heading "Add a device", "1. Install Brushka" with three steps and the placeholder for the download, "2. Enter the code from the computer's screen", code field, "Next" |
| Code, opened from a link | The same without the instructions. The code is filled in |
| Check | "Is this device in front of you?", the code in large letters as `XXXX-XXXX`, when the pairing was started, what the device reports and that it is not verified, the warning, "Yes, the code matches", "No" |
| Name | "Name the device", hint with the example, name field, "Connect" |
| Unfinished | "Connecting {name}", the message, "Try again". No name field |
| Done | "Done! The device {name} is connected", what comes next with its placeholder, "Go to devices", "Add another device" |

- "Next" checks the form of the code, then sends the preview. Success opens the check.
- "Yes" opens the name step and sends nothing. "No" opens the code step with an empty field and sends nothing.
- "Connect" checks the name and sends the confirmation with the trimmed name.
- The API keeps the name of the first attempt and ignores a later one. So once a confirmation ended without an answer that settles it, the name cannot be changed. "Done" shows the name from the answer of the API.
- The screen remembers the code and name of an unfinished confirmation until it succeeds, the code is refused, or no attempts are left. "Next" with that same code opens the unfinished step at once, without a request: this parent has already checked the code. A new preview would offer a name that the API ignores, and after a lost answer it would refuse the code of a device that is already connected. Another code starts from the preview as usual.
- "Go to devices" opens `/devices`. "Add another device" starts again with the instructions and an empty field.
- The start time is shown in the browser's time zone and time format, with whole minutes since then as "3 min ago", under one minute as "just now". When the clock of the phone is behind the start time, only the time is shown.
- While a request runs, the buttons are disabled and the pressed one shows it. A second press sends nothing.
- After a change of the step the focus goes to the heading of the new step.
- The code field accepts small letters, spaces, and hyphens, turns off autocorrection, suggestions, and spell checking, and asks a phone keyboard for capital letters.

### History

- Opening a step after the code adds one marked entry with the same address, unless the current entry is marked already. All later steps share this entry.
- "Back" from any later step shows the code step. After "done" and "no attempts left" its field is empty; otherwise it keeps the code.
- When the screen itself returns to the code step ("No", a refused code, "Enter the new code", "Add another device"), it shows the code step at once and, when the current entry is marked, goes back in the history with `history.back` through `IJSRuntime`, without a script of its own. Replacing the entry instead would leave two code steps in a row, and the next "Back" would seem to do nothing.
- "Forward", and a reload on a later step, show the code step, because the screen no longer has the data of the step. After such a reload one press of "Back" stays on the code step; this is accepted.
- "Back" does not cancel a running confirmation. When its answer arrives and the screen is still open, the screen shows the result. When the parent has left the screen, nothing navigates.
- Blazor does not render again when only the state of the history entry changes ([aspnetcore#43962](https://github.com/dotnet/aspnetcore/issues/43962), an older report). The screen therefore listens to `NavigationManager.LocationChanged`. The behavior is checked in a real browser.

### Page of the devices

`/devices` gets the link "Add a device", styled as the main button, and the text "The list of your devices will appear here soon." instead of "This page is not ready yet."

### Family

The family comes from `IParentFamily`. While it loads, the screen shows `LoadingMessage`; when it is unavailable, `ServiceUnavailableMessage` with "Try again", which loads again and keeps a code from the link. A parent without a family goes to `/family` with a replaced entry; the code from the link is lost, because it lives only 10 minutes. A family without children can connect a device.

## Input rules

- Code: spaces and hyphens are removed and small letters become capital ones. The rest must be exactly eight letters of `BCDFGHJKLMNPQRSTVWXZ`, otherwise the message stands at the field and nothing is sent, so a typing error costs no attempt. Cyrillic letters that look alike are refused, and the message says "Latin". The panel sends `XXXX-XXXX`.
- The rule repeats `UserCode` of the server, because the panel references no server project (ADR-0017). A comment says that both must stay equal, as `NameCheck` does.
- Name: `NameField` and `NameCheck` with `PairingFields.DeviceNameMaxLength` (60).

## Failures

| Answer | Preview | Confirmation |
|---|---|---|
| `400` with an error for `userCode` | "The code does not work", the code stays in the field | Code step with the same message |
| `400` with an error only for `name` | - | Texts of the API next to the name field, name stays editable |
| `429` | "Too many attempts. Wait 10 minutes", the code stays | "Wait a minute and try again", unfinished step |
| `503` with `remainingAttempts` above 0 | - | Unfinished step with the number |
| `503` with `remainingAttempts` 0 | - | "No attempts left" with "Enter the new code", which opens the code step with an empty field |
| Other `5xx`, no connection, timeout, `503` without a readable number | `ServiceUnavailableMessage`, the code stays | Unfinished step with `ServiceUnavailableMessage`, without a number |
| `404` | The screen calls `ReportChange` and asks `IParentFamily` again: without a family go to `/family`, otherwise as unavailable | The same |
| `401` | Nothing: `Session` shows the welcome page | The same |
| Any other refusal | As unavailable | As unavailable |

- The panel sends each request once per press, never by itself.
- Trying again after a lost answer is safe: the API returns the device that the first request created.
- `429` has two causes: ten wrong codes in 10 minutes, or another request of this parent still running. A preview nearly always means the first, a confirmation the second, hence two texts. The panel does not read `Retry-After`.
- Accepted: a parent whose email is no longer confirmed (`403`) sees the message for an unavailable service. Creating a family already required a confirmed email.

## Structure

All in `Features/Devices` unless named otherwise (ADR-0032).

- `IDeviceClient` with `PreviewPairing(familyId, code)` and `ConfirmPairing(familyId, code, name)`. Each returns a union of the DTO and the failures of the table. Operations are named `pairings.preview` and `pairings.confirm`. The confirmation is not cancelled when the screen is left. It never calls `ReportChange`, because `FamilyResponse` has no devices; only the screen does, after a `404`.
- `PairingCode`: reads the text of a parent or a link and gives the display form.
- `FormMessages` moves from `Features/Family` to `Ui`, because a feature never uses another feature and the component knows nothing about the product.
- `AddDeviceScreen` holds the state and the history; each step is a component that gets values and reports through `EventCallback`.
- `PanelJsonContext` gets `PairingPreviewRequest`, `PairingPreviewResponse`, `ConfirmPairingRequest`, and `DeviceResponse`.
- A record of the panel that holds the code overrides `ToString`, as the contracts do.
- The time comes from the registered `TimeProvider`.

## Texts

English, with the Russian meaning. The developer may polish the wording, but not the facts.

| Place | English | Russian |
|---|---|---|
| Heading | Add a device | Добавить устройство |
| Install | 1. Install Brushka: Turn on your child's Windows 11 computer. Sign in as an administrator. Download and install Brushka. | 1. Установите Brushka: Включите компьютер ребёнка с Windows 11. Войдите как администратор. Скачайте и установите Brushka. |
| Install placeholder | The download link will appear here soon. | Ссылка для скачивания скоро появится здесь. |
| Code | 2. Enter the code from the computer's screen. From a link: Code from the computer's screen | 2. Введите код с экрана компьютера. По ссылке: Код с экрана компьютера |
| Code malformed | The code has 8 Latin letters, for example BCDF-GHJK. | В коде 8 латинских букв, например BCDF-GHJK. |
| Code refused | The code does not work. Check that the device still shows the same code: it changes every 10 minutes. | Код не подходит. Проверьте, что на экране устройства сейчас тот же код: он меняется каждые 10 минут. |
| Too many attempts | Too many attempts. Wait 10 minutes and try again. | Слишком много попыток. Подождите 10 минут и попробуйте снова. |
| Check | Is this device in front of you? Its screen must show the same code: | Это устройство перед вами? На его экране должен быть этот же код: |
| Check: start | Pairing started at {0} ({1} min ago). | Подключение начато в {0} ({1} мин назад). |
| Check: report | The device says about itself: {0}, Brushka {1}. We cannot verify this. | Устройство сообщает о себе: {0}, Brushka {1}. Мы не можем это проверить. |
| Check: warning | Never confirm a code that someone sent you: a stranger's device would join your family. | Не подтверждайте код, который вам кто-то прислал: к вашей семье подключат чужое устройство. |
| Check: buttons | Yes, the code matches; No | Да, код совпадает; Нет |
| Name | Name the device. The name helps you find it in the list. For example, "Potato PC". Connect | Назовите устройство. Так вы узнаете его в списке. Например, «Кабачковый ПК». Подключить |
| Unfinished | Connecting "{0}". The connection could not be finished. Attempts left: {0}. Try again | Подключаем «{0}». Не удалось завершить подключение. Осталось попыток: {0}. Попробовать ещё раз |
| Confirmation busy | The previous attempt may still be running. Wait a minute and try again. | Возможно, предыдущая попытка ещё не закончилась. Подождите минуту и попробуйте ещё раз. |
| No attempts left | This code can no longer be used. The device will soon show a new one. Enter the new code | Этот код больше не действует. Скоро на экране устройства появится новый. Ввести новый код |
| Done | Done! The device "{0}" is connected. Its time is not limited yet. First, choose which child uses it. | Готово! Устройство «{0}» подключено. Время на нём пока не ограничивается. Сначала укажите, кто из детей им пользуется. |
| Done: placeholder | You will soon be able to choose the child here. | Скоро здесь можно будет выбрать ребёнка. |
| Done: buttons | Go to devices; Add another device | К устройствам; Добавить ещё одно устройство |

- The comment stands in both text files as the `comment` element of the entry with the example: "A joke, not a real name. Adapt it: find a name that is funny in this language, do not translate it."
- The entries that name a platform go into the exception list of `TextFiles_NameNoPlatform_WhenTheyAreScanned`.

## Security and privacy

- No new kind of data, no change of the API, no new dependency, no cost.
- A link with a code makes it easier to send a parent a stranger's code. The check is therefore never skipped, no request is sent before a press, and the warning is on the check itself ([RFC 8628, section 5.4](https://www.rfc-editor.org/rfc/rfc8628#section-5.4)).
- OS and client version are chosen by the PC, so they are marked as not verified. All values are written as text, never as `MarkupString`.
- The code and the name reach no log of the browser: `Api` logs only the operation.
- The code of a link reaches the panel host as a query, and once more as the return address of a sign-in. The host does not log queries. One integration test proves it for the sign-in. Whether the ingress of Container Apps logs addresses is not verified; E01-F05 checks it. Damage from a leaked code is small: it works for 10 minutes, only for a parent with a verified account, and connects the PC to the wrong family, which the PC then shows (E07-F07-S01).
- Accepted by the owner (2026-12-31), found by the security audit of this design: a child with a standard account can write a program that starts a pairing with its own key and draws a copy of the pairing window with a real code. When the parent confirms it, the panel shows a connected device while nothing limits the time on the PC. The check does not say that a real code appears only in an administrator's session, and "Done" does not ask the parent to look there. Reason: the case is rare and strange enough that a parent is expected to notice it, so more text on the screens is not worth it.
- Cross-family access is refused by the API and tested there. The panel sends only the family of `IParentFamily`.

## Acceptance criteria and tests

Unit tests in `Brushka.Web.Panel.UnitTests` (bUnit for the screen, with `IDeviceClient` and `IParentFamily` substituted), except where the level is named. No API endpoint is added or changed, so there is no integration minimum.

| Criterion | Tests |
|---|---|
| "Add a device" page: install instructions, code entry (lowercase and spaces), name; success shows the new device | Instructions and placeholder are shown; forms of the code accepted and refused (small letters, spaces, hyphens, 7 and 9 letters, vowel, digit, Cyrillic, empty); a refused form sends nothing; family, code, and trimmed name are sent; "done" shows the name from the answer; `/devices` links to the page |
| The link of the PC opens the page with the code | Code filled in, no instructions, no request before "Next"; the address loses the code with a replaced entry; a malformed code is ignored; the link is kept by `ReturnAddress` (a case with this address) |
| The check, also for a code from a link, with the warning | Check shown on both ways with code, warning, start time, and reported versions marked as not verified; "No" sends nothing and empties the field; no confirmation without "Yes" |
| Preview is a step of its own (note) | Order of the calls; time in the browser's zone, "just now", a phone clock that is behind |
| Never retry automatically, show the attempts (note) | Every row of the failure table; one call per press; a double press sends once; after an unfinished confirmation there is no name field and "Try again" sends the same code and name |
| Name rules (note) | The screen shows each problem of `NameCheck` and sends nothing. The rules have their tests in `Ui` |
| Steps and history | One marked entry for all steps after the code; "Back" from each step; the four returns of the screen use `history.back`; after an unfinished confirmation, "Back" and "Next" with the same code open the unfinished step without a request, and another code sends a preview; the result of a confirmation after "Back"; no navigation after the screen was left; focus on the heading |
| Family | Loading, unavailable and again with the code kept, no family, lost session |
| `IDeviceClient` | Method, address, operation, and body; every answer mapped; `remainingAttempts` missing, not a number, 2, and 0 |
| JSON | Exact bodies of both requests, answers read |
| No code in the logs of the panel host | Integration, `Brushka.Web.Host.IntegrationTests`: a sign-in with the return address `/devices/add?code=BCDF-GHJK` returns there, and no log record contains the code |

Checked by the developer agent and recorded in the notes of the story:

- The published (trimmed) panel with the real API and provider, with a pairing started through the API (Bruno or the e2e helpers): by hand and from a link, once with a sign-in in between; a wrong code; "Back", "Forward", and reload on every step.
- Every failure with scripted answers. Chromium at 360 px and 1440 px in both languages: no sideways scrolling, a name of 60 letters without spaces, keyboard only.
- Chrome on the Android emulator (skill `android-check`): code and name with the keyboard open, portrait and landscape, and the "Back" gesture.

## Documentation

- `docs/backlog/epics/E09-web-panel.md`:
  - E09-F06-S01: depends also on E09-F07-S01; the criterion says "Add a device" instead of "Add PC"; owner decisions and check results in the notes; status `Done`.
  - New E09-F06-S03 "Spike: where Brushka suggests playful names", M2, Todo, depends on E09-F06-S01. Criteria: a list of places in the project where a suggested name helps (device names first), each with yes or no from the owner; a decision where the generator lives and how names are adapted to each language instead of translated; rules for the words (friendly to children, no personal data, no brand); the follow-up stories are written or corrected.
  - New E09-F06-S04 "Suggest playful names for a new device", M2, Todo, depends on E09-F06-S03. Criteria: the name step suggests a random playful name that the parent can take, change, or replace with another suggestion; names that devices of the family already have are not suggested (test); names exist for every language of the panel and are adapted, not translated; every suggested name passes the name rules (test).
  - E09-F06-S02 notes: replaces the placeholders on "Done" and on `/devices`.
- `docs/backlog/epics/E07-windows-agent.md`, E07-F07-S01 notes: the QR code holds `<panel>/devices/add?code=XXXX-XXXX`; the window shows the address without the code for typing; the client knows only the address of the API today, so that story decides how it learns the address of the panel.
- `docs/backlog/epics/E12-distribution.md`, E12-F05: replaces the placeholder in the install instructions.
- `docs/backlog/epics/E01-platform.md`, notes on E01-F05: check whether the ingress logs addresses with a query, because the link of a PC holds a pairing code.
- `docs/architecture/overview.md` section 8.1: the link with the code in steps 2 and 3, and that its form stays valid for installed clients.
- `docs/architecture/security-and-privacy.md` section 4, pairing codes: the link, what reaches the host, the check that is never skipped, and the accepted risk of a copied pairing window.
- `docs/architecture/decisions/0032-web-panel-structure.md`: a screen with steps keeps them in one address and in the history, and why.
- `docs/design/ui-design-brief.md`, WP-41: one page for instructions and code, no name field after an unfinished attempt, the example of the name.
- `docs/operations/test-scenarios/e2e/web/devices.md`: new, `WEB-DEV-01` and on: connect by hand, connect from a link with a sign-in in between, wrong code, "No" on the check, provider outage with attempts, "Back". Status `Planned: E15-F03-S01`.
- `.agents/rules/tests.md`: every new shared helper.

No ADR beyond the addition to ADR-0032.

## Left to the developer

Names of components and unions, markup, CSS within the theme tokens, how the state of the history entry is written, and how a running request looks.

## Open

Nothing.
