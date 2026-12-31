# ADR-0010: Offline-first client with push-as-nudge sync

Status: Proposed

## Context

PCs lose connectivity; the server is a single VM without high availability. Enforcement must never depend on the server being reachable, and a child with time left must never be blocked by an outage.

## Decision

- The Windows service enforces the last known policy indefinitely when offline.
- Usage intervals and events are stored locally and uploaded idempotently (client-generated IDs).
- The server pushes small nudges over SignalR; the client then pulls the full sync payload over REST. The client also syncs every 5 minutes and at startup.
- The sync payload includes server time and the family time zone; the client uses them with a monotonic clock for day boundaries.

## Alternatives

- Server-authoritative enforcement: fails offline.
- Push full state over SignalR: duplicate code paths, lost messages lose state.

## Consequences

- One sync endpoint and one code path for state: a `POST` that takes the recorded usage and returns the full state, without a cursor.
- Cross-device daily limits are eventually consistent; small overruns are accepted.

## Update 2026-12-25: time on the PC

Owner decisions. Principle: a child loses time only through the parents' rules, never through a fault of the clock or of Brushka.

- Current time: the service keeps an anchor in memory, a UTC time and the uptime of Windows at that moment. Now is the anchor plus the uptime passed since. The uptime includes sleep and hibernation ([interrupt time](https://learn.microsoft.com/en-us/windows/win32/sysinfo/interrupt-time), read with `GetTickCount64`), unlike the clock that measures usage ([ADR-0005](0005-windows-client-service-agent.md)). `Environment.TickCount64` is not used: its behavior during sleep was not checked.
- Start: the anchor is the later of the PC's clock and the stored last known moment, so a clock that fell back gives no new daily limit. The PC's clock is read only here, so the error of a run is one constant.
- Every start of the service, after a reboot or not, is unverified until server time arrives. After a start without a connection the PC's clock is trusted, also when it shows tomorrow: children rarely stay offline for long.
- Server time replaces the anchor. The first one also fixes the correction of the run, and usage recorded in that run with unverified time is moved by it, even when this uses up today's limit at once. Records of earlier runs stay, because their error is unknown. The network delay of the server time is ignored.
- The last known moment and the family time zone are one row of the local database. Accounting writes the moment when it differs by a minute or more, sync writes it always. It moves back only while the time is verified, so a failed read at start cannot replace it with the time of a wrong PC clock.
- The family's day is unknown before the first sync, and when the time zone is unknown to this version. Nothing may be blocked because of it.
- Usage is divided by day when it is summed, with one function for server and PC (`FamilyDay.Overlap`).
- A block is never sudden: when time runs out unexpectedly during use (moved records, a sync, a changed limit), the child is warned first and gets time to leave the game.

| Approach to the day boundary | Trade-off | Outcome |
|---|---|---|
| Store whole intervals, compute the share of a day when summing | Moved records and a changed time zone need no extra work. Consumers call the shared function instead of adding durations | Chosen |
| Split the interval at midnight when recording | Simple sums, but moved records and a changed time zone need a new split | Rejected |
| Store the local date in the interval | Simplest query, but the date must be recomputed on every change, and the server must trust it | Rejected |

Accepted limits:

- Offline with a wrong clock that is behind: each start continues from the last known moment, so days pass only while the PC runs, and a new daily limit can come late. Ends with the next sync.
- Offline after the clock was ahead once: the last known moment is ahead too, with the same effect until the next sync.
- For up to one accounting step after server time arrives, today's usage does not include the moved records.
- A run that ends before server time arrives keeps its times forever.

## Update 2026-12-27: sync on the server

`POST /api/v1/devices/me/sync` takes the usage a PC recorded and returns everything the PC enforces: server time, family time zone, accounts with a child, their limits, and extra time (empty until E05-F05).

Owner decisions. The principle above holds here too: in doubt, usage is not counted, and the reason is visible in the response and the logs.

- Changing the child of an account resets the time. Usage that started before the current mapping counts for nobody. No child loses hours, and a parent can add minutes when a case feels unfair.
- A mapping back to an earlier child also starts from zero. Saving the same mapping again resets nothing.
- Usage the server already received stays in the history of the earlier child.
- Usage of accounts without a child is rejected.
- No sync cursor: the response is always the full state. It is small, nothing would use a cursor, and a missed sync breaks nothing.
- The Usage module owns the endpoint and reads the rest through the `Contracts` of Devices, Families, and Policies.

| Approach to the owner of the endpoint | Trade-off | Outcome |
|---|---|---|
| A. Usage | Writes only its own tables, one transaction, no new project. Usage also returns data of other modules | Chosen |
| B. New module that only composes | Cleaner roles, but new projects now for later features | Rejected. The endpoint can move there without a change for clients when a PC uploads more than usage (E08-F04, E05-F05) |
| C. Devices | The path is there, but the device registry would depend on Policies and Usage, while Policies depends on it | Rejected |

Each interval is checked alone, in this order. One bad interval never blocks the sync of a PC.

| Check | Outcome |
|---|---|
| This PC's interval ID is already stored, or appears earlier in this request | The first outcome stands, the repeated one changes nothing |
| Empty ID, or a duration outside 1 ms to 15 minutes | Rejected, `invalid` |
| SID not mapped to an existing child on this PC | Rejected, `notMapped` |
| Starts before the current mapping | Rejected, `beforeMapping` |
| Ends more than 5 minutes after server time | Rejected, `inFuture`: a PC that ran offline with a clock that was ahead would take time from the child on a later day |
| Started more than 90 days ago | Rejected, `tooOld`: the retention period of intervals |

- Every interval that is not in the list of rejected ones is stored. The PC sends neither kind again. Only stored intervals are remembered: a rejected one that is sent again anyway, for example after a lost response, is checked again. The reason is a string, not an enum, so that an older PC can read a reason added later.
- Interval IDs are unique per PC. With a unique ID across all PCs, one PC could block or probe the IDs of another.
- Daily totals per account, child, and family day are stored and updated together with the intervals. Computing them on each read was rejected, because intervals are deleted after 90 days and totals live for 1 year.
- One advisory lock per family orders uploads and the removal of a child. The sync checks which children exist after it has the lock, so a removal that runs at the same time leaves no usage behind. A family has few PCs, so one lock is enough and cannot deadlock.

Accepted limits:

- A PC can report wrong usage of its own accounts, never of another PC.
- An interval that spans the moment of the mapping is rejected as a whole.
- When the server does not know the family's time zone, intervals are stored without daily totals and an error is logged. Refusing the sync would keep new rules from the PC.

## Update 2026-12-31: last sync time

The server keeps the time of the last successful sync of each PC, so that a parent sees how old its numbers are. It is a field of the device in the Devices module, and the device list returns it as `lastSyncAt`.

Owner decisions:

- The usage is committed first, then the time in Devices. No transaction spans modules ([ADR-0014](0014-clean-architecture-modules.md)), and in this order the time never promises newer numbers than the server has.
- When the usage is stored but the time is not, the sync answers with an error and the PC sends the request again. Stored intervals are not counted twice, so the repeat is safe and also stores the time. Accepted cost: new limits reach the PC only with the repeat.
- The time equals `serverTime` of the response. It only moves forward, because two syncs of one PC can overlap.
- Overlapping writes of one device conflict on `xmin`. The write reads the device again and is repeated, three attempts in total, so a harmless overlap does not reach the PC as an error.
- Only the last time is stored. A history would be a log of when the PC was on.

| Approach | Trade-off | Outcome |
|---|---|---|
| A. Commit the usage, then store the time through an interface in the `Contracts` of Devices | The time never promises more than was saved. The handler needs an explicit commit | Chosen |
| B. The same call before the usage is committed | Slightly less code, but when the usage then fails to save, the parent sees "just now" next to old numbers | Rejected |
| C. Integration event through the outbox | A failed handler cannot give the PC an error, and the time can come up to an hour late. Usage would need an outbox and one more write per sync | Rejected |
| D. Store the time in Usage | The device list would read Usage, while Usage already depends on Devices | Rejected |
