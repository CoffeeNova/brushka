# Last sync time of a PC: design

Story: E04-F03-S01
Communication: comm/e04-f03-s01 (local channel in this clone: the developer works on the same PC, in this clone or one of its worktrees)

## Intent

The panel shows how old the numbers of a PC are. A PC that is off or offline sends nothing, so its usage and time left are those of its last sync. The server stores the time of the last successful sync of each PC, and the device list returns it.

Goals:
- A parent can tell "synced 2 minutes ago" from "synced yesterday" and from "never synced".
- The shown time never promises newer numbers than the server has.

Non-goals: the panel screens (E09-F06-S02, E09-F03-S01), online state, renaming, the current active child (later stories of E04-F03), a history of syncs, live updates (E11).

## Current state

- `POST /api/v1/devices/me/sync` belongs to the Usage module (`SyncDeviceHandler`). The transaction behavior commits the Usage unit of work after the handler returns.
- The `Device` aggregate and `GET /api/v1/families/{familyId}/devices` belong to the Devices module. Usage reads Devices through `IMappedAccounts` in `Brushka.Devices.Contracts`.
- No transaction spans modules (ADR-0014), so this flow has two commits and needs a designed order.

## Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| A. The sync handler commits the usage, then calls a new interface in `Brushka.Devices.Contracts` that stores the time | The stored time never promises more than was saved. The handler needs an explicit commit | Chosen by the owner |
| B. The same call before the usage is committed | Slightly less code, but when the usage then fails to save, the parent sees "just now" next to old numbers | Rejected |
| C. Integration event through the outbox | A failed handler cannot give the PC an error, and the time can come up to an hour late. Usage would need an outbox and one more write per sync | Rejected |
| D. Store the time in Usage | The device list would read Usage, while Usage already depends on Devices | Rejected |

## Decisions

Owner decisions of 2026-12-31:

| Decision | Reason |
|---|---|
| When the usage is stored but the time is not, the sync answers with an error (an unhandled exception, `500`) | The PC sends the request again. Stored intervals are not counted twice (ADR-0010), so the repeat is safe and also stores the time. Accepted cost: new limits reach the PC only with the repeat. Both writes go to the same database, so the case should be rare |
| Approach A: usage first, then the time | See above |
| Only the last time is stored, no history | A history would be a log of when the PC was on, a new kind of data about a child |
| The time only moves forward: an earlier time never replaces a later stored one | Two syncs of one PC can overlap |
| `Device` gets the `xmin` row version, and both writers of an existing row (sync time and client report) repeat after a conflict | The rule for aggregates whose writes can race (`backend.md`). The owner preferred consistency with the rule over an exception for `Device`. A harmless overlap must not reach the PC as an error, so a conflict is repeated |
| The field `lastSyncAt` goes into the shared `DeviceResponse`, so `GET /devices/me` and the pairing confirmation return it too | A response type of its own for one field is not worth it. The PC may know its own last sync |
| The stored time is the same moment as `serverTime` in the response | One moment, read once |
| The time is not logged | Logs need only the device ID |

Accepted effect: `devices.devices.updated_at` changes with every sync (about every 5 minutes per running PC). No server code reads it apart from its mapping.

## Design

Domain (`Device`):
- `DateTimeOffset? LastSyncAt { get; private set; }`, null until the first sync.
- `void RecordSync(DateTimeOffset syncedAt)`: sets the time when none is stored or `syncedAt` is later, otherwise changes nothing.

Contracts (`Brushka.Devices.Contracts/Devices/`):
- `IDeviceSyncTimes` with `Task<RecordSyncTimeResult> Record(Guid deviceId, DateTimeOffset syncedAt, CancellationToken cancellationToken)`.
- `public union RecordSyncTimeResult(SyncTimeRecorded, NotFoundError)` and `public sealed record SyncTimeRecorded`.

Application (Devices): `internal sealed class DeviceSyncTimes : IDeviceSyncTimes` loads the `Device` through `IRepository<Device>` (family filter applies), answers `NotFoundError` without it, calls `RecordSync`, and commits through the keyed `IModuleCommits` of Devices, because the transaction behavior commits only commands (ADR-0014).

Conflicts:
- `DeviceConfiguration` maps the shadow row version like `PairingRequestConfiguration`: `builder.Property<uint>("Version").IsRowVersion()`.
- `CommitAttempts` (three attempts, each reads again, then `InvalidOperationException`) moves from `Brushka.Policies.Application` to `Brushka.BuildingBlocks.Application/Data`, because a second module needs it. It gets a second overload for attempts that have a result of their own, such as `NotFoundError`. Behavior in Policies does not change.
- `DeviceSyncTimes` and `ReportClientHandler` run their load, change, and commit through it. After the third conflict the request fails with `500` and the PC repeats.
- `ReportClientHandler` keeps `IClientVersionWrites`: without the marked columns, a report equal to the values it read would write nothing, meet no conflict, and lose against an overlapping older report.

Usage (`SyncDeviceHandler`), new order at the end of `Handle`:
1. Record the intervals and read the limits, as today.
2. Read the server time once.
3. Commit the usage with the keyed `IUnitOfWork` of Usage. This also releases the family's advisory lock.
4. Record the sync time. `NotFoundError` (the device row disappeared meanwhile) is returned as it is: `404`.
5. Return the state with the time from step 2. The transaction behavior then saves again with nothing to save.

A sync that answers `400`, `401`, `404`, `413`, or `429` stores no time. A sync whose intervals are all rejected is successful and stores it.

Database: nullable column `last_sync_at` (`timestamp with time zone`) in `devices.devices`, one migration without a default or backfill. The previous release keeps working with it. `xmin` is a system column of PostgreSQL, so the script must not create it.

API: `DeviceResponse` gets `DateTimeOffset? LastSyncAt` as its last parameter, without a default value, so the document lists it as always present and nullable. It is an additive response field (ADR-0017). A panel that is newer than the API reads a missing field as null, which means "never synced".

## Acceptance criteria and tests

| Criterion | Tests | Level |
|---|---|---|
| Every successful sync stores the server time, also without intervals | `SyncTests.PostSync_StoresServerTime_WhenNothingIsUploaded`: two PCs in one family, one syncs without intervals; the device list has its `serverTime` and null for the other PC | Integration |
| | `SyncDeviceHandlerTests`: the time is recorded for a sync with and without intervals and equals `ServerTime` of the model | Unit |
| Usage is committed before the time | `SyncDeviceHandlerTests`: order of the commit and the record; a failure to record reaches the caller after the commit | Unit |
| A refused sync stores no time | `SyncDeviceHandlerTests`: nothing is recorded when the device or the time zone is missing | Unit |
| The time only moves forward | `DeviceTests`: first time, later time, earlier time | Unit |
| The device list returns the time, null before the first sync | The integration test above; other families are refused by the existing `ListFamilyDevicesTests` | Integration |
| Overlapping writes of one PC lose nothing | `DeviceSyncTimesTests.Record_KeepsLaterTime_WhenSyncsOverlap`: a real `xmin` conflict, then a successful repeat; without the row version the earlier time would win. The adapted race test in `DevicePersistenceTests` keeps the last reported version pair | Integration |
| | `CommitAttemptsTests`: success at once, success after a conflict, failure after three conflicts | Unit |
| No PC changes a PC of another family | `DeviceSyncTimesTests.Record_ReturnsNotFound_WhenDeviceIsOfOtherFamily`: real query filter, the row stays unchanged | Integration |
| A panel newer than the API still reads a device | `PanelJsonContextTests`: a device with and without `lastSyncAt` | Unit |
| Whole flow | `SRV-SYN-04`: the device list shows no sync time before the first sync of a PC and one after it | E2E, automated |
| Section 7 of security and privacy names the stored time | Review | Document |

A repeated upload is already covered by `PostSync_CountsOnce_WhenRequestIsRepeated`.

## Documents to change

- `docs/architecture/security-and-privacy.md`, section 7, Device registry: the last sync time, only the last one, that it tells when the PC was last connected, and that it is not logged.
- `docs/architecture/decisions/0010-offline-first-sync.md`: an update with the commit order, the error on a failed write, and the rejected approaches.
- `docs/architecture/overview.md`, section 7, `Device` row.
- `docs/architecture/persistence-flow.md`: its walk through `ReportClientHandler`.
- `docs/architecture/decisions/0014-clean-architecture-modules.md`: `CommitAttempts` in the row of `Brushka.BuildingBlocks.Application`.
- `docs/operations/test-scenarios/e2e/server/sync.md`: `SRV-SYN-04`.
- `docs/backlog/epics/E04-devices.md`: status and notes. `docs/backlog/epics/E09-web-panel.md`: the field name `lastSyncAt` and the meaning of null in the notes of E09-F06-S02.
- `bruno/Devices/`: the texts of the sync, the device list, and the pairing confirmation requests. `src/server/host/openapi/brushka-api-v1.json`: regenerated.

## Approvals

- New data: the last sync time of a PC. Approved: the story is an owner decision of 2026-12-28, limited to the last time on 2026-12-31.
- ADR: no new one; ADR-0010 gets an update (approved with approach A), and the building block table of ADR-0014 names the moved helper.
- Rules, dependencies, hosting cost: no change.
- Open decisions: none.

## Left to the developer

Wording of documents, helper names in tests, and the split into private methods within the limits of `csharp-style.md`.
