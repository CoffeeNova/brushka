# Device list and account mapping

Story: E09-F06-S02
Communication: comm/e09-f06-s02

The channel is local (`story-comm.sh init --local`): the developer works on this PC, in this clone or one of its worktrees. The story branch `feat/e09-f06-s02-device-list-and-account-mapping` is checked out in `E:\Repository\game-over-worktrees\E09-F06-S02`.

## Intent

A parent opens "Devices", sees the devices of the family and when each was last in contact, and says on the page of a device which child uses which account. Without this step no limit applies to anybody. Usually one or two accounts of a device belong to children, and the parent never has to touch the others.

Goals:

- Linking a child to an account takes two presses.
- A slip of the finger never lifts a limit.
- An account that nobody manages stays visible, so a new one is noticed.

Non-goals: renaming or unpairing a device, online state, client version on the screens, the warning and guide for a child with administrator rights (M2), live updates (E11-F01), the approved design (E09-F01-S02), the accounts a real PC sends (E04-F02-S02, not done yet: this story is checked with a simulated PC).

Anti-goals: a request that the panel repeats by itself, a limit that is lifted without a warning, a text that blames the parent.

## Decisions of the owner (2027-01-01)

1. The device page is grouped by child, not by account. Each child has its accounts and "Add an account"; the accounts of nobody are listed below. Reason: with 10 accounts of which one is a child's, ten selectors in a row hide the one that matters.
2. "Not managed" is the state of every account until a parent links a child. Nobody has to choose it.
3. Linking saves at once. Taking an account from a child asks for a confirmation.
4. There is no "change the child" step. To give an account to another child, the parent removes it from the first one and adds it to the second.
5. The confirmation mentions the limit only when it is the child's last account on this device.
6. The last step of adding a device leads to the page of that device.
7. The API gets `GET /api/v1/devices/{deviceId}` for the name and the last contact.
8. The screens were shown to the owner as mockups and accepted.
9. The new web scenarios are written here and automated in E15-F03-S02, an exception to the definition of done. Reason: that story builds the family and the simulated PC for the web tests and already automates `WEB-DEV-01` to `06`.

## Approaches

| Question | Chosen | Rejected |
|---|---|---|
| Layout of the device page | By child, unmanaged accounts as a list below | By account with a selector in each row: one press less, but long with many accounts |
| Name and last contact of one device | New endpoint for one device | The family's device list, filtered by the panel: no API change (recommended by the designer), not chosen by the owner. A service that keeps the list: the time gets old and the copy needs care |
| Where an account is chosen and removed | Opens in place on the device page | Pages of their own: they hold no typed input that "Back" could lose |
| Accounts after a change | Read again from the API | Changed in the panel: shows a state that the API may not have after a lost answer |

## API

`GET /api/v1/devices/{deviceId}`, `deviceId` as `:guid`, so `/devices/me` stays apart.

- Parent token with an account (`RequireParentAccount`), as the device list and the account list.
- `200` with the existing `DeviceResponse`. `404` for an unknown device and for a device of another family, without a difference. `401` without a token and for a device token. `403` for a parent without an account.
- A slice `Devices/GetDevice` in the Devices module: query, handler, union `GetDeviceResult(DeviceModel, NotFoundError)`. The handler reads by ID through `IReadRepository<Device>`; the family filter makes another family's device invisible. `DeviceMapper` and `DeviceResponseMapper` exist.
- Only an addition to `/api/v1`. The OpenAPI document and `bruno/Devices/get-device.yml` are part of the change. No migration.

## Screens

### Devices, `/devices`

- Heading "Devices", outside `FamilyLoader`, so it is there while the family loads.
- Each device is a link to its page with its name and the last contact, in the order of the API (oldest first). Below is "Add a device" as the main button.
- No devices: "No devices yet." and "Add a device".
- Parent without a family: "Create a family first." with a link to `/family`. The screen does not send the parent there by itself, unlike `/devices/add`: the navigation leads here, and the e2e scenarios `WEB-SIG-01`, `WEB-SHL-02`, `03`, and `04` open this section without a family.

### Device, `/devices/{deviceId}`

Link back to the devices, the device name as heading, the last contact, then:

1. For each child of the family, in the order of the family: the name, its accounts each with "Remove", or "Does not use this device.", and "Add an account". That button is missing when no account is free.
2. "Not managed": "Brushka does not limit the time in these accounts." and the list of the other accounts, in the order of the API. The section is missing when there are none.

Every account with administrator rights has the badge "Admin", also in the choice. An account without a name is "Unnamed account". Several of them look the same; the API has nothing else to tell them apart.

| State | Content |
|---|---|
| No accounts | "The device has not reported its accounts yet. Check that it is turned on and connected to the internet." and "Check again". A report holds at least one account, so an empty list means that none arrived |
| No children | "Add a child first to choose which account they use." with a link to `/family`, then the unmanaged accounts |
| Device not found | "This device is no longer in your family." with a link to the devices |

**Add an account.** The button opens a choice below the child: "Which account does {child} use?", one button for each free account, "Cancel". A press on an account saves. Accounts of other children are not offered.

**Remove.** Opens a confirmation in the place of the account: "Remove "{account}" from {child}?", "Brushka will stop limiting the time in this account.", and for the last account "{child} has no other account here, so the limit for this device is reset." Buttons "Do not remove" (the main one) and "Remove".

Only one choice or confirmation is open at a time; opening another closes the first. After opening, the focus goes to its question; after closing, to the heading of the child. While a request runs, all buttons that write or open something are disabled, and a second press sends nothing.

### Last contact

"Last contact: {0}" from `lastSyncAt`, in the time zone and the format of the browser, through `TimeProvider`:

- the same day: "today, 14:05";
- another day of this year: day and month with the time;
- another year: short date with the time;
- null: "Has not been in contact yet".

A time after the phone's "now" follows the same rules by its date. One component formats the text for both screens; it gets the time, "now", and the time zone as parameters (ADR-0032).

### Last step of adding a device

The placeholder goes away. "Choose who uses it" is the main button and opens the page of the new device; "Add another device" stays. "Go to devices" goes away, because the navigation has the section. `DeviceAdded` carries the ID.

## Data and failures

- The screen gets the family from `FamilyLoader`, keyed by the device ID (ADR-0032). It loads the device and its accounts in parallel. `404` of either means "device not found"; an unavailable service shows `ServiceUnavailableMessage`, and "Try again" loads both.
- An account can name a child that the kept family does not have, because the other parent added or removed the child. The screen then calls `ReportChange` and loads the family again, once per load of the accounts. A child that is still unknown is a removed one whose accounts are not unlinked yet: the account is shown as not managed. Without the reload, an account of a new child would look free, and a press would take it away.
- Saving sends `PUT /api/v1/devices/{deviceId}/accounts/{accountId}` with the child's ID or null, and is not cancelled when the parent leaves. It does not change the family, so no `ReportChange`.

| Answer | The parent sees |
|---|---|
| `204` | The accounts are read again, the choice or confirmation closes |
| `404` (the account, the device, or the child is gone) | The family, the device, and the accounts are loaded again; "The data has changed. Check it and try again." above the children, or "device not found" |
| Other failure | `ServiceUnavailableMessage` in the open choice or confirmation. "Try again" sends the same request, which is safe to repeat. Closing it in any other way (the buttons "Cancel" and "Do not remove", or opening another choice or confirmation) reads the accounts again first, because the API may have saved |
| `401` | Nothing: `Session` shows the welcome page |

- When the accounts cannot be read after a successful save, the page shows `ServiceUnavailableMessage`, never the old accounts.
- The panel sends each request once per press.

Accepted limits:

- Two parents who link the same free account at the same time: the later one wins, and the first child's limit for this device is reset when it was the child's last account. The API has no version for a mapping.
- The sentence about the limit looks at the accounts that the parent sees. The server also counts an account that left the device but is still linked (ADR-0027), so in that rare case the limit stays although the text says that it is reset.

## Structure

Web panel, all in `Features/Devices` (ADR-0032):

- `ScreenAddresses`: `DeviceRoute` and `Device(Guid deviceId)`.
- `IDeviceClient` gets `ListDevices(familyId)`, `GetDevice(deviceId)`, `ListAccounts(deviceId)`, and `MapAccount(deviceId, accountId, childId)`. Each returns a union with exactly its failures. Operations: `devices.list`, `devices.get`, `accounts.list`, `accounts.map`. `FamilyClient.FindDevices` stays as it is: a feature never uses another feature.
- `DeviceScreen` has the route and the loader; an editor of one device, keyed by the ID, holds the state; the child section, the choice, the confirmation, the account label, and the last contact are components with parameters and `EventCallback`.
- `PanelJsonContext` gets `IReadOnlyList<DeviceAccountResponse>` and `MapAccountRequest`. `childId: null` must be written: the API refuses a request without the property.
- Styles use theme tokens only.

## Texts

English, with the Russian meaning. The developer may polish the wording, but not the facts. No text names a platform.

| Place | English | Russian |
|---|---|---|
| List: empty | No devices yet. | Устройств пока нет. |
| List: no family | Create a family first. Go to family | Сначала создайте семью. Перейти к семье |
| Last contact | Last contact: {0}; today, {0}; Has not been in contact yet | Последняя связь: {0}; сегодня, {0}; Ещё не выходило на связь |
| Child without accounts | Does not use this device. | Не пользуется этим устройством. |
| Add | Add an account | Добавить учётную запись |
| Choice | Which account does {0} use? Cancel | Какой учётной записью пользуется {0}? Отмена |
| Unmanaged | Not managed. Brushka does not limit the time in these accounts. | Не управляются. Brushka не ограничивает время в этих учётных записях. |
| Labels | Admin; Unnamed account | админ; Без имени |
| Confirmation | Remove "{0}" from {1}? Brushka will stop limiting the time in this account. | Убрать «{0}» из учётных записей ребёнка {1}? Brushka перестанет ограничивать время в этой учётной записи. |
| Confirmation: limit | {0} has no other account here, so the limit for this device is reset. | Других учётных записей здесь нет ({0}), поэтому лимит для этого устройства сбросится. |
| Confirmation: buttons | Do not remove; Remove; Removing | Не убирать; Убрать; Убираем |
| No accounts | The device has not reported its accounts yet. Check that it is turned on and connected to the internet. Check again | Устройство ещё не сообщило свои учётные записи. Проверьте, что оно включено и подключено к интернету. Проверить снова |
| No children | Add a child first to choose which account they use. Go to family | Сначала добавьте ребёнка, чтобы указать, какой учётной записью он пользуется. Перейти к семье |
| Device gone | This device is no longer in your family. | Этого устройства больше нет в вашей семье. |
| Data changed | The data has changed. Check it and try again. | Данные изменились. Проверьте их и попробуйте ещё раз. |
| Done | Choose who uses it | Указать, кто пользуется |

Russian texts must not decline a child's name, because a name cannot be inflected by a program. The mockup had "у Маши"; the texts above avoid it.

## Security and privacy

- No new kind of data, dependency, or cost. The new endpoint returns to a parent what the device list already returns.
- The device name can hold a child's name: a test shows that it does not reach the logs. Account names reach no log of the panel, because `Api` logs only the operation.
- Device, account, and child names are written as text, never as `MarkupString`. The PC chooses the account names.
- Cross-family access is refused by the API. The new endpoint gets its `CrossFamily` test.

## Acceptance criteria and tests

"Device list with name and last sync time; device page lists Windows accounts with a child selector or 'Not managed'" becomes: "Device list with name and last sync time. The device page shows the accounts of each child, lets the parent add and remove them, and lists the others as 'Not managed'." New criterion: "`GET /api/v1/devices/{deviceId}` returns one device of the parent's family (cross-family test)."

| Criterion | Level | Tests |
|---|---|---|
| `GET /devices/{deviceId}` | Unit | Handler: not visible gives `NotFoundError` |
| | Integration, `GetDeviceTests` | `200` with the named one of two devices and no name in the logs; `404` through `CrossFamily`; `401` for a device token and without a token; `403` without an account |
| Device list | Unit (bUnit) | Names, order, and links; empty; no family without a redirect; unavailable and again; lost session shows nothing |
| Last contact | Unit | Null, today, this year, another year, midnight in the browser's zone, a phone clock that is behind |
| Accounts by child and "Not managed" | Unit (bUnit) | Several accounts of one child, child without accounts, no free account, unnamed account, no accounts and "Check again", no children, device not found, markup in names shown as text |
| Link and unlink | Unit (bUnit) | Linking sends device, account, and child once and shows the accounts read again; "Remove" sends nothing before the confirmation; "Do not remove" sends nothing; after a failed save, each way to close reads the accounts again; the sentence about the limit only for the last account; double press; one open at a time; every row of the failure table; unknown child with one reload; no old accounts after a failed read; focus |
| "Admin" badge | Unit (bUnit) | At a child, in the choice, and under "Not managed"; missing without the flag |
| Panel client | Unit | Method, address, operation, and body of the four requests; every answer mapped |
| JSON | Unit | `{"childId":null}` and `{"childId":"..."}` exactly; accounts read, also with null name and child |
| Done step | Unit (bUnit) | Link to the page of the new device; placeholder gone |

Existing tests that change because the placeholders go away: `SessionGateTests`, `AddDeviceScreenTests`. `PanelContext` answers the device list with an empty list by default.

Checked by the developer agent and recorded in the notes of the story:

- The published (trimmed) panel with the real API and provider, with a simulated PC that is paired and reports accounts through the API (Bruno or the e2e helpers): adding a device up to its page, linking, unlinking with the limit reset, a second parent's change, removing a child.
- Chromium at 360 px and 1440 px in both languages with scripted answers: every state, 10 accounts, names of 60 wide letters without spaces, keyboard only. No sideways scrolling.
- The Android emulator is not needed: the screens have no text field.

## E2E scenarios

- Server, written and automated here: `SRV-DEV-04 A parent reads one device` in `server/devices.md`: `200` with the name for the own family, `404` for the parent of another family, `401` for the device token.
- Web, written here in `web/devices.md`: `WEB-DEV-07` the list and an empty list, `WEB-DEV-08` link an account from the last step of adding a device, `WEB-DEV-09` remove an account with the confirmation, `WEB-DEV-10` a device that has not reported accounts. Status `Planned: E15-F03-S02` (decision 9).
- `WEB-SIG-07` loads the panel at `/devices` because that section sent no request for the family. From now on it does, and `CurrentFamily` keeps "no family yet", so "Family" would not notice the lost session. The scenario and its test load the panel at `/rules` instead.

## Documentation

- `docs/backlog/epics/E09-web-panel.md`: criteria as above, owner decisions, accepted limits, check results, status `Done`. Note in E09-F03-S01: when "Rules" loads the family, `WEB-SIG-07` needs another start again.
- `docs/architecture/overview.md` section 8.1, step 5: accounts that no child is linked to are not managed. ADR-0032 needs no change.
- `docs/design/ui-design-brief.md`, WP-42: grouped by child, the confirmation, the states. WP-41 step 5 already says it.
- `docs/operations/test-scenarios/e2e/`: as above.
- `.agents/rules/tests.md`: new shared helpers, and the default of `PanelContext`.

No ADR.

## Left to the developer

Names of components and unions, markup, CSS within the theme tokens, how a running request looks.

## Open

Nothing.
