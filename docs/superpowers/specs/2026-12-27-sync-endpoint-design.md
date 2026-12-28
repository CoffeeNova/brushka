# Sync endpoint design

Story: E06-F06-S01
Communication: comm/e06-f06-s01

## Intent

One request lets a PC hand in the usage it recorded and take back everything it needs to enforce the rules on its own: server time, family time zone, which accounts belong to which child, their limits, and extra time. The server keeps the usage and daily totals, on which the child status (E05-F02-S02), the shared limit across PCs (E05-F04), and reports build.

Principle for every open detail: a child never loses time through a fault of Brushka. In doubt, usage is not counted, and the reason is visible in the response and the logs.

## Scope

Goals: the endpoint, storage of intervals and daily totals in the Usage module, deletion when a child is removed, the start time of an account mapping.

Non-goals: the client side (E06-F06-S02), the grants feature (E05-F05), totals of other PCs in the payload (E05-F04), allowed time windows (E05-F03), retention jobs (E13-F04), tamper events (E08-F04), nudges (E11).

Anti-goals: one bad interval blocks the sync of a PC; time of one child is counted for another.

## Owner decisions

| Decision | Reason |
|---|---|
| Changing the child of an account resets the time. Usage that started before the current mapping counts for nobody | Simple. No child loses hours, and a parent can add minutes when a case feels unfair |
| A mapping back to an earlier child also starts from zero. Saving the same mapping again resets nothing | Same rule for every change; a repeated click must not reset the day |
| Usage already received stays in the history of the earlier child | It was played by that child |
| Intervals of accounts without a child are rejected | Backlog criterion |
| No sync cursor. The response is always the full state | The payload is small, nothing would use the cursor, and a missed sync breaks nothing. This removes it from the backlog criterion |
| The Usage module owns the endpoint and reads the rest through `Contracts` of other modules | See Approaches |

## Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| A. Endpoint in Usage | Writes only its own tables, one transaction, no new project. Usage also returns data of other modules | Chosen by the owner |
| B. New module Sync that only composes | Cleaner roles, but new projects and an ADR change now for later features | Rejected. The endpoint can move there without a change for clients when a PC uploads more than usage (E08-F04, E05-F05) |
| C. Endpoint in Devices | The path is there, but the device registry would depend on Policies and Usage, while Policies depends on it | Rejected |

Daily totals: stored and updated together with the intervals (backlog criterion). Computing them on each read was rejected, because intervals are deleted after 90 days and totals live for 1 year.

## API

`POST /api/v1/devices/me/sync`, policy `DeviceToken`, body limit 128 KB, own rate limit of 12 requests per minute per device without a queue.

Request `SyncRequest`:

| Field | Meaning |
|---|---|
| `intervals` | Required, 0 to 500 items, no null item |
| `intervals[].id` | ID created by the PC |
| `intervals[].sid` | Windows account |
| `intervals[].startedAt` | Start |
| `intervals[].durationMilliseconds` | Length |

Every item field must be present in the JSON (`JsonRequired`). A PC with more than 500 intervals sends several requests.

Response `200` `SyncResponse`:

| Field | Meaning |
|---|---|
| `serverTime` | UTC, read when the response is built |
| `timeZone` | IANA ID of the family |
| `accounts[]` | `sid`, `childId`, `mappedSince` (null: mapped before this was recorded, no cutoff). Only accounts with a child |
| `children[]` | One per child in `accounts`: `childId`, `policyVersion` (0: no stored policy), `deviceLimits` (of this PC), `sharedLimits` (both `WeekdayLimits`), `grants[]` (`date`, `minutes`, `deviceId`, null for all PCs) |
| `rejectedIntervals[]` | `id`, `reason` (a string, not an enum: an older PC must be able to read a reason added later) |

`grants` is always empty until E05-F05. It carries the family date, so that a PC that goes offline before midnight does not use a grant on the next day.

Every sent interval that is not in `rejectedIntervals` is stored, including one that was stored before. Both outcomes are final: the PC does not send the interval again.

Other statuses: `400` (malformed body, more than 500 items, null item), `401`, `404` (no `Device` row), `413`, `429` with `Retry-After`.

## Accepting intervals

Checked per interval, in this order. The rest of the batch is not affected.

| Check | Outcome |
|---|---|
| The device already stored this interval ID | Stored; the repeated one changes nothing, whatever it contains |
| The ID appeared earlier in the batch | The outcome of the first one stands; the repeated one changes nothing |
| Empty ID, or duration outside 1 ms to 15 minutes | Rejected, `invalid` |
| SID not mapped to an existing child on this device | Rejected, `notMapped` |
| Starts before `mappedSince` | Rejected, `beforeMapping` |
| Ends more than 5 minutes after server time | Rejected, `inFuture` |
| Started more than 90 days ago | Rejected, `tooOld` |

- 15 minutes: the PC closes an interval at 5 minutes plus one step, so the limit leaves room and still stops nonsense.
- `inFuture`: a PC that ran offline with a clock that was ahead keeps these times forever ([ADR-0010](../../architecture/decisions/0010-offline-first-sync.md)). Counting them would take time from the child on a later day.
- `tooOld`: the retention period of intervals.
- The checks use the start as sent. An accepted start is stored in UTC, cut to whole milliseconds, so that the shares of the days add up exactly to the duration.
- An interval that spans the moment of the mapping is rejected as a whole.
- An account that is currently removed from the PC keeps its mapping, so its usage is accepted and it stays in the response. One incomplete account report must not change enforcement ([ADR-0027](../../architecture/decisions/0027-device-and-shared-daily-limits.md)).
- The decision is a pure function in `Usage.Domain`, like `AccountInventory` in Devices.

## Modules

### Devices

- `DeviceAccount` gets `MappedSince` (nullable). `MapTo(childId, now)` sets it when the child changes, `Unmap()` clears it. Column `mapped_since`, nullable, no backfill.
- New contract `IMappedAccounts.Find(deviceId, cancellationToken)`: loads the `Device` row and returns the family ID and the mapped accounts (account ID, SID, child ID, `MappedSince`), removed ones included, or `NotFoundError`. A type with a SID overrides `ToString`.

### Families

- New contract that returns the time zone ID of a family, null when the family is not in the caller's scope. The endpoint answers null with `404`.

### Policies

- First types in `Policies.Contracts`: for a family, a device, and a list of children, return per child the policy version, the limits of this device, and the shared limits as `WeekdayLimits`. A child without a stored policy gets version 0 and unlimited.
- The conversion from `DailyLimits` to `WeekdayLimits` exists in `Policies.Api`. It moves to `Policies.Application`, and both use it.

### Usage

Tables in schema `usage`, both `IFamilyOwned`:

| Table | Columns | Keys |
|---|---|---|
| `usage_intervals` | `id` (ours), `family_id`, `device_id`, `device_account_id`, `child_id`, `interval_id` (from the PC), `started_at`, `duration_milliseconds` | Unique (`device_id`, `interval_id`); index (`child_id`, `started_at`) |
| `daily_usage` | `id`, `family_id`, `device_id`, `device_account_id`, `child_id`, `date` (family date), `duration_milliseconds` | Unique (`device_account_id`, `child_id`, `date`); index (`child_id`, `date`) |

- The ID of the PC is not our key: with a global key, one device could block or probe the IDs of another.
- No SID is stored. The child is stored, because an account can be remapped or deleted before its usage expires.
- Each accepted interval adds its share to every family day it touches, computed with `FamilyCalendar.Day` and `FamilyDay.Overlap`.
- When the policy library does not know the family's time zone, intervals are stored without totals and an error with the family ID is logged. Failing would stop the PC from getting new rules.

### Building blocks

`FixedWindow` and the per-device rate limit partition move from `Devices.Api` to `BuildingBlocks.Api`, because a second module needs them. The partition is technical code: its key is `ICallerContext.RequiredDeviceId`, which is already in the building blocks ([ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md), the family scope exception).

## Flow and concurrency

1. Find the device and its mapped accounts, then the time zone.
2. When there are intervals: take the advisory lock `usage:{familyId}`.
3. Check with `IChildProfiles.Exists` which mapped children still exist. Accounts of other children are treated as not mapped and left out of the response.
4. Read which interval IDs this device already stored, decide, add intervals, update totals.
5. Read the limits, build the response. The transaction behavior commits, which releases the lock.

The handler of `ChildProfileRemoved` takes the same lock, then deletes the intervals and totals of the child through the repositories. Step 3 after the lock closes the race: either the removal is already committed and the usage is rejected, or its event is handled after this commit and deletes the rows. The handler is idempotent. A family has few PCs and a sync is short, so one lock per family is enough and cannot deadlock.

A remap that commits during a sync has the same effect as one that commits just after it.

## Security and privacy

- A device writes only for accounts of its own `Device` row. SIDs can be equal on two PCs or in two families, so the lookup always goes through the device.
- SIDs, times, and durations never reach a log. The handler logs the device ID and the numbers of accepted, repeated, and rejected intervals per reason. Requests, commands, and responses that carry SIDs override `ToString`.
- The device is trusted to report its own usage. It can report too much or too little; that is the accepted limit of a PC whose administrator is hostile (security-and-privacy, section 2).
- Data about children stored for the first time on the server: usage intervals and daily totals per account and child, and the time of a mapping. The architecture already names intervals and daily totals. Approved by the owner on 2026-12-27.

## Acceptance criteria and tests

| Criterion | Tests | Level |
|---|---|---|
| Intervals are accepted and the full state is returned | One sync with a mapped child, a policy, and one interval: response and stored rows | Integration |
| Empty upload returns the state; a child without a policy gets unlimited limits and version 0 | Contract implementation in Policies; one request without intervals | Unit, integration |
| Repeated uploads do not count twice | Decision function; the same request twice leaves one row and one total; two parallel equal requests | Unit, integration |
| Unmapped and foreign SIDs are rejected | Decision function; SID of another PC of the same family and of another family | Unit, integration |
| One bad interval does not affect the others | Every reason and its boundary values; one mixed batch over HTTP | Unit, integration |
| A changed mapping resets the time | `MappedSince` on map, remap, repeated map, unmap; usage before the mapping counts for nobody after a remap through the API | Unit, integration |
| Daily totals per account and family day | Interval across midnight, across a DST change, several intervals on one day, unknown time zone | Unit |
| Totals grow across requests | Two syncs on one day | Integration |
| Removing a child deletes only its usage | Two children on one PC; handler run twice; a sync that waits for the lock while the child is removed stores nothing | Integration |
| Access | Parent token refused, `CrossFamily`, device without a `Device` row `404`, `429`, `413`, more than 500 items, null item | Integration |
| No personal data in logs | Sync with accepted and rejected intervals | Integration |

## Documentation and other files

- ADR-0010: update with the owner decisions above, the rejection rules, and approaches A to C. "Sequence numbers" and "one sync endpoint" are brought in line. No new ADR.
- `overview.md`: section 7 (`DeviceAccount`, `UsageInterval`, daily usage), 8.2 (`POST` instead of `GET`).
- `security-and-privacy.md`: stored usage in section 7, the rate limit in section 5.
- `.agents/rules/tests.md`: new test helpers.
- OpenAPI document, Bruno request `Devices/sync.yml`.
- E2e scenarios in `docs/operations/test-scenarios/e2e/server/sync.md`, automated in `Brushka.Server.E2ETests`: a paired PC uploads usage and gets the limits of its child; a repeated upload; a remap.
- No new dependency, no hosting cost, no new setting.

Backlog:

- E06-F06-S01: criterion without the cursor, criterion for the reset on a changed mapping, status.
- E06-F06-S02: today's usage counts only intervals that start at or after `mappedSince` of the account, because the PC sums by account today and a new child would inherit the time. Rejected intervals are deleted locally. Batches of at most 500. Duration rounded down to milliseconds, an interval of 0 is not sent.
- E05-F02-S02: today's usage of a PC is summed from the intervals since `mappedSince`, not from the daily total, because the total also holds time before a mapping back to the same child.
- E13-F04: covers `usage_intervals` (90 days) and `daily_usage` (1 year).

## Decided by the designer

Limits of 500 items, 128 KB, 12 requests per minute, 15 minutes, 5 minutes of tolerance; the names of the rejection reasons; the date in a grant; storing intervals without totals for an unknown time zone; the unique key per device; one lock per family.

## Left to the builder

Names of contract types and methods not named here, file split, exact log texts, test helper names.
