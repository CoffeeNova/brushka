# Daily limit editor

Story: E09-F03-S01
Communication: comm/e09-f03-s01

The channel is local (`story-comm.sh init --local`): the developer works on this PC, in this clone or one of its worktrees. The story branch `feat/e09-f03-s01-daily-limit-editor` is checked out in `E:\Repository\game-over-worktrees\E09-F03-S01`.

Start condition: E09-F06-S02 is merged to `main`. Then merge `origin/main` into the story branch. This design uses its component `LastContact`, its device pages, and its changes of the e2e scenarios.

## Intent

A parent opens "Rules" on a phone, sees how much time a child has left today on each device, and sets how long the child may use the device on each day of the week. Most visits are a look, not a change, so the week reads as text and the form opens only on a press.

Goals:

- Time left, time used, and the age of these numbers are visible without opening a form.
- One limit can be given to several days at once.
- Two parents never overwrite each other without noticing.

Non-goals: the shared limit (new story E09-F03-S02), the schedule (new story E09-F03-S03), extra time, lock now, live updates (E11-F01), the approved design (E09-F01-S02), any change of the API or the Windows client.

Anti-goals: a limit of one device saved to another one, a limit that is lifted because a field was empty, lost input after a conflict, a request that the panel repeats by itself.

## Decisions of the owner (2027-01-01)

1. Only limits per device. The shared limit gets its own story. Reason: until E05-F04 each PC counts only its own time, so a shared limit would not do what its name says.
2. Devices can have different limits. A switch at the top chooses the device (variant C of the mockups).
3. The week is a list of days. A press on a day opens a form with the days, the time, and "No limit" (variant C2, after Microsoft Family Safety). "Save" applies at once.
4. The schedule of allowed hours is not part of this story. Model: several ranges per day, overlapping ranges are merged, as in Microsoft Family Safety. It belongs to E05-F03 and the new story E09-F03-S03.
5. The behavior under "Screens", "Saving", and "Failures" was shown as mockups and accepted: a list of children that is skipped for an only child, the message after a save, the kept input after a conflict, the hint for 0 minutes, and limits that stay editable when today's numbers cannot be loaded.
6. This story depends on E09-F06-S02.
7. The new web scenarios are written here and automated in E15-F03-S02, an exception to the definition of done. Reason: that story builds the family and the simulated PC for the web tests.
8. Changes between summer and winter time must be respected by the family's day. They already are, so no story is needed: the family has an IANA time zone, and `FamilyCalendar` computes its day with NodaTime on the server and on the PC, with tests for days of 23 and 25 hours ([ADR-0028](../../architecture/decisions/0028-nodatime-time-zone-rules.md)). The panel takes the day from `localDate` and computes none.

## Approaches

| Question | Chosen | Rejected |
|---|---|---|
| Several devices | C: a switch, one device at a time | A: a page per device behind a summary of all (recommended by the designer). B: the forms of all devices on one page |
| Changing a day | C2: list of days, a form for one or several days | C1: fields for all seven days. No room for the schedule, and unsaved input when the device is switched |
| The form | An address of its own, so "Back" on a phone closes it, and it reads the policy when it opens | A step inside the screen: needs the history handling of `AddDeviceScreen` |
| Names and last contact of devices | `GET /api/v1/families/{familyId}/devices`, one request | `GET /api/v1/devices/{deviceId}` for each device |

## Screens

### Rules, `/rules`

- Heading "Rules", outside `FamilyLoader`. The children in the order of the family, each a link to its page.
- Exactly one child: the page of the child replaces this address in the history.
- No children: "Add a child first." with a link to `/family`. No family: "Create a family first." with a link to `/family`, and the address stays (the e2e scenarios `WEB-SIG-06` and `WEB-SHL-02` open this section without a family).

### Limits of a child, `/rules/children/{childId}?device={deviceId}`

- Link back to `/rules`, only when the family has more than one child. The child's name as heading.
- "Used today on all devices: {0}" from the child's `usedSeconds`, only with two or more devices.
- The devices of the policy, in the order of the device list. Two or more: a switch with their names. One: its name as a heading. Without `device`, or with an ID that the child does not have, the first one is shown. Switching replaces the history entry, so "Back" leaves the page.
- For the chosen device: time left, time used, last contact.
- The seven days from Monday, each a link to the form, with the limit: a duration, "No limit", or "Not allowed" for 0 minutes. Today is marked; the day comes from `localDate` of the status, never from the browser. Without a status no day is marked.
- No linked devices: "To set a limit, first choose which device the child uses." with a link to `/devices`.

### Form, `/rules/children/{childId}/devices/{deviceId}?day={day}`

- `day` is the English weekday in lowercase (`monday`). Missing or unknown: Monday.
- Heading "{device}: limit" and the child's name.
- Days: seven check boxes that look like buttons, the pressed day is on. "Select all days" turns all on; this is the shortcut "same every day" of the story.
- Time: the fields "Hours" and "Minutes" with a numeric keyboard, filled with the limit of the pressed day, and the check box "No limit". It disables the fields and keeps their input. For an unlimited day the fields are empty and the box is on.
- Turning other days on or off never changes the time in the form.
- 0 minutes in total: the hint "The device cannot be used on this day."
- "Save" and "Cancel". "Cancel" and a successful save both close the form.
- Closing goes back in the history when the form was opened from the limits page, because replacing the entry would leave two equal pages in a row (ADR-0032). A press on a day marks the new history entry through its state, and the form reads the mark when it opens. Without the mark (the address was opened directly, or the form was reloaded, because Blazor does not know the state after a reload) the limits of this device replace the form, so that closing never leaves the panel. After a reload this can leave two equal pages once; accepted.

### Durations

| Value | Text |
|---|---|
| Limits | "1 h 30 min", "2 h", "45 min", "24 h" |
| Used | Rounded down to minutes; "less than a minute" for 1 to 59 seconds; "0 min" for none |
| Left | Rounded up to minutes, so that used and left add up to the limit; "No time left today" for 0; "No limit today" when `isUnlimited` |

The panel formats the values and computes nothing else (ADR-0017).

## Saving

1. Check the input: at least one day; hours are whole numbers from 0 to 24, minutes from 0 to 59, together at most `LimitFields.MaxMinutes`; one empty field counts as 0; both empty without "No limit" is an error and never means unlimited or 0.
2. Send `PUT /api/v1/children/{childId}/policy` with the `ETag` of the last read in `If-Match`. The body is the policy as read, the shared limit and all other devices included, with only the chosen days of this device replaced.
3. Not cancelled when the parent leaves. While it runs, the form is disabled, and a second press sends nothing.
4. On success the form closes, and the limits of this device are loaded again and show "Saved. The device applies the limit when it is in contact." A service of the feature (ADR-0032) carries the message with the IDs of the child and the device; the limits page takes it once. A reload, another page, or switching the device drops it.

A shared limit that was set through the API stays as it is. It lowers the time left that the panel shows, and the panel does not explain it, because no parent can set it in the panel.

## Failures

| Case | The parent sees |
|---|---|
| Policy or device list unavailable | `ServiceUnavailableMessage` instead of the content; "Try again" loads everything |
| Status unavailable (also its `500` for an unknown time zone) | `ServiceUnavailableMessage` only in the place of today's numbers; "Try again" loads only the status. The limits can be changed |
| The status has no entry for the device | "Today's time is not known." in the place of the numbers |
| The device list has no entry for a linked device | The limits page does not show it, and the form treats it like a device that is not in the policy. Every save of another device still sends it unchanged. When no linked device is left to show, the page is the one for a child without devices |
| `404` of the policy, the status, or the save; a child that the family does not have | "This profile no longer exists." with a link to `/rules`. A `404` also calls `ReportChange` |
| The form's device is not in the policy or not in the device list | "The child no longer uses this device." with a link to the limits of the child |
| `412` | The form reads the policy again and keeps the input: "The data changed in the meantime. Your input is still here: check it and save again." The next save uses the new policy and `ETag`, so changes to other days and devices stay |
| `412`, and the policy read again already has the chosen values | Treated as saved: the earlier answer was lost |
| `412`, and reading again fails | `ServiceUnavailableMessage`; "Try again" reads the policy, and the input stays |
| `400` with texts | The texts next to the form |
| Other failure of the save | `ServiceUnavailableMessage` in the form; "Try again" sends the current input |
| `401` | Nothing: `Session` shows the welcome page |

Accepted limits:

- Numbers do not change while the page is open, until E11-F01.
- A `412` also comes when a device was linked or unlinked. The message is therefore neutral and does not name the other parent.

## Structure

- `Features/Rules`: `RulesScreen` (children), `ChildLimitsScreen`, `LimitFormScreen`, components with parameters and `EventCallback`, and `IRulesClient` with `GetPolicy`, `SavePolicy`, `GetStatus`, and `ListDevices`. Each returns a union with exactly its failures. The result of `GetPolicy` carries the `ETag`; an answer without one counts as unavailable, because nothing could be saved. Operations: `policies.get`, `policies.save`, `children.status`, `devices.list`.
- Screens with a child ID use `FamilyLoader`, keyed by the IDs of the address (ADR-0032), so that input and late answers of another child or device are dropped. The child page loads the policy, the devices, and the status in parallel. Switching the device sends no request.
- `LastContact` moves from `Features/Devices` to `Ui` with its texts: two features need it, and it knows nothing about the product (ADR-0032). Its texts may be in `UiText`, because they are the same in every feature that shows it, like those of `NameField`. Behavior and texts stay the same.
- `ScreenAddresses` gets the addresses above.
- `PanelJsonContext` gets `ChildPolicyResponse`, `ChildPolicyRequest`, and `ChildStatusResponse`. Unlimited days are written as `null`: the API refuses a missing day.
- Names of the days come from the text files, not from the culture: the panel is English for a French browser, and the days must match.
- Theme tokens only.

## Texts

English with the Russian meaning. The developer may polish the wording, but not the facts. No text names a platform. Russian texts never decline a name.

| Place | English | Russian |
|---|---|---|
| No family, no children | Create a family first. Add a child first. Go to family | Сначала создайте семью. Сначала добавьте ребёнка. Перейти к семье |
| Back | All children | Все дети |
| Total | Used today on all devices: {0} | Использовано сегодня на всех устройствах: {0} |
| Left | {0} left today; No time left today; No limit today | Осталось сегодня: {0}; Сегодня время закончилось; Сегодня без ограничений |
| Used | Used today: {0} | Использовано сегодня: {0} |
| Unknown | Today's time is not known. | Сегодняшнее время неизвестно. |
| Durations | {0} h {1} min; {0} h; {0} min; less than a minute | {0} ч {1} мин; {0} ч; {0} мин; меньше минуты |
| Day values | No limit; Not allowed; today | Без ограничений; Нельзя пользоваться; сегодня |
| No devices | To set a limit, first choose which device the child uses. Go to devices | Чтобы задать лимит, сначала укажите, каким устройством пользуется ребёнок. Перейти к устройствам |
| Form | {0}: limit; Which days; Select all days; Time per day; Hours; Minutes; No limit; Save; Saving; Cancel | {0}: лимит; Для каких дней; Выбрать все дни; Сколько времени в день; Часы; Минуты; Без ограничений; Сохранить; Сохраняем; Отмена |
| 0 minutes | The device cannot be used on this day. | В этот день устройством нельзя будет пользоваться. |
| Checks | Choose at least one day. Enter the time or choose "No limit". Use whole numbers: hours from 0 to 24, minutes from 0 to 59. A day has at most 24 hours. | Выберите хотя бы один день. Укажите время или выберите «Без ограничений». Используйте целые числа: часы от 0 до 24, минуты от 0 до 59. В сутках не больше 24 часов. |
| Saved | Saved. The device applies the limit when it is in contact. | Сохранено. Устройство применит лимит, когда выйдет на связь. |
| Conflict | The data changed in the meantime. Your input is still here: check it and save again. | Данные за это время изменились. Ваш ввод на месте: проверьте его и сохраните ещё раз. |
| Gone | This profile no longer exists. The child no longer uses this device. | Этого профиля больше нет. Ребёнок больше не пользуется этим устройством. |

## Security and privacy

- No new data, endpoint, dependency, or hosting cost. The API checks the family of every request; its cross-family tests exist (`GetPolicyTests`, `PutPolicyTests`, `ChildStatusTests`).
- Names of children and devices are written as text, never as `MarkupString`, and reach no log: `Api` logs only the operation.

## Acceptance criteria and tests

The criteria of the story become:

- For each device of a child: a limit per weekday (hours and minutes, or no limit), several days at once with "Select all days", save with validation messages.
- Today's usage and time left of each device as returned by the child status endpoint, with the last contact; the panel computes nothing itself (ADR-0017).
- A change made elsewhere in the meantime is never overwritten silently, and the parent's input stays.

All tests are unit tests in `Brushka.Web.Panel.UnitTests`: the API does not change, and its endpoints have their integration tests.

| Criterion | Tests |
|---|---|
| Children list (bUnit) | Names, order, links; only child replaces the address; no children; no family without a redirect; unavailable and again; lost session shows nothing |
| Today's numbers (bUnit) | Left, used, no limit, no time left; total only with two devices; last contact; status unavailable keeps the limits and its retry loads only the status; no entry for the device |
| Week (bUnit) | Seven days from Monday with duration, "No limit", "Not allowed"; today from `localDate`, also when the browser has another date; none marked without a status |
| Devices (bUnit) | Switch replaces the address, sends no request, and shows the other limits; order; one device without a switch; unknown `device`; no devices; linked device without a name |
| Durations | Every row of the table, with 59, 60, 61, 3599, and 3600 seconds and 1440 minutes |
| Form (bUnit) | Opens with the limit of the day, also for an unlimited day, 0, and an unknown `day`; "Select all days"; other days do not change the time; "No limit" keeps the input; hint for 0; every check sends nothing |
| Save (bUnit) | Exact body: only the chosen days of this device change, the shared limit and the other device stay; `ETag` of the read; "Save" and "Cancel" go back when the form was opened from a day and replace the address when it was opened directly; the message after success appears once and only for this child and device; switching hides it; double press; no navigation after the parent left |
| Conflict and failures (bUnit) | Every row of the failure table; the save after a `412` keeps the other parent's change to another day |
| Client | Method, address, operation, `If-Match`, and body of the four requests; every answer mapped; policy without `ETag` |
| JSON | Policy written with `null` for unlimited days and all seven days present; policy and status read |
| Names | Markup in child and device names shown as text |
| `LastContact` | Existing tests move with the component |

Checked by the developer agent and recorded in the notes of the story:

- The published (trimmed) panel with the real API and provider and a simulated PC with an account linked to a child: set, change, and lift limits; a conflict with a second session; time used and left after a sync.
- Chromium at 360 px and 1440 px in both languages with scripted answers: every state, five devices, names of 60 wide letters without spaces, keyboard only. No sideways scrolling and no cut text.
- Chrome on the Android emulator: the form in portrait and landscape with the open keyboard, and "Back" from the form.

## E2E scenarios

- New file `web/rules.md`: `WEB-RUL-01` set a limit for several days, `WEB-RUL-02` two devices with different limits, `WEB-RUL-03` another parent changed the limits meanwhile, `WEB-RUL-04` a child without a device. Status `Planned: E15-F03-S02`, like the scenarios of E09-F06-S02 (decision 7).
- `WEB-SIG-07` loads the panel at `/rules`, which now loads the family. The scenario and its tests start at an unknown address instead: "Page not found" has the navigation and never loads the family.

## Documentation

- `docs/backlog/epics/E09-web-panel.md`: criteria as above, dependency on E09-F06-S02, owner decisions, accepted limits, check results, status `Done`. New stories, both M2 and `Todo`: E09-F03-S02 "Shared limit in the limit editor" (depends on E09-F03-S01, E05-F04) and E09-F03-S03 "Schedule of allowed hours" (depends on E09-F03-S01, E05-F03).
- `docs/backlog/epics/E05-policies.md`: note on E05-F03: several ranges per day, overlapping ones are merged (owner, after Microsoft Family Safety); to decide in its design whether a schedule applies to every device of the child, as the overview says now, or to each device.
- `docs/backlog/epics/E15-e2e-scenarios.md`: E15-F03-S02 also depends on this story.
- `docs/design/ui-design-brief.md`, WP-30: limits per device first, the switch, the list of days, and the form.
- `.agents/rules/tests.md`: new shared helpers, and the defaults of `PanelContext`.

No ADR: no new folder, dependency, or pattern.

## Left to the developer

Names of components and unions, markup, CSS within the theme tokens, how a running request looks.

## Open

Nothing.
