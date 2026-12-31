# Sync (server)

Endpoint: `POST /api/v1/devices/me/sync`. Source: [E06-F06-S01](../../../../backlog/epics/E06-windows-service.md). Format: [catalog README](../README.md).

All scenarios start with a family in `Europe/Berlin` with one child, and a paired PC with one reported account (`S-1-5-21-1-2-3-1001`) that is mapped to the child. An interval has a new `id`, this `sid`, and `durationMilliseconds: 1000`. Its `startedAt` is the `mappedSince` that the API returned for the account, so the clocks of the test and the server do not need to match.

### SRV-SYN-01 A paired PC uploads usage and gets the limits of its child

Status: Automated: SRV_SYN_01_PostSync_ReturnsLimitsOfChild_WhenUsageIsUploaded
Source: E06-F06-S01

Preconditions:
- The child has a shared limit of 120 minutes and a limit of 1440 minutes for the PC, both for every weekday.

Steps:
- When the PC sends `POST /api/v1/devices/me/sync` with one interval
- Then the response is `200 OK` with an empty `rejectedIntervals` and `timeZone: "Europe/Berlin"`
- And `accounts` holds only the SID with the child's ID
- And `children` holds only this child, with 120 for every weekday in `sharedLimits`

Observation: HTTP responses from the API.

### SRV-SYN-02 A repeated upload is accepted again

Status: Automated: SRV_SYN_02_PostSync_RejectsNothing_WhenUploadIsRepeated
Source: E06-F06-S01

Preconditions:
- The PC has uploaded one interval.

Steps:
- When the PC sends the same request again
- Then the response is `200 OK` with an empty `rejectedIntervals`

Observation: HTTP responses from the API. That the interval counts once is checked by [SRV-CST-02](child-status.md).

### SRV-SYN-03 Usage from before a new mapping counts for nobody

Status: Automated: SRV_SYN_03_PostSync_RejectsEarlierUsage_WhenAccountIsMappedToOtherChild
Source: E06-F06-S01

Preconditions:
- The family has a second child.
- The PC has an interval that started while the account belonged to the first child and is not uploaded yet.

Steps:
- When the parent maps the account to the second child
- And the PC uploads the interval
- Then the response is `200 OK`, and `rejectedIntervals` holds the interval with the reason `beforeMapping`
- And `accounts` holds the SID with the second child's ID

Observation: HTTP responses from the API.

### SRV-SYN-04 The parent sees when a PC synced last

Status: Automated: SRV_SYN_04_PostSync_ShowsSyncTime_WhenPcSyncsFirstTime
Source: E04-F03-S01

Preconditions:
- The PC has not synced yet, and `GET /api/v1/families/{familyId}/devices` returns `lastSyncAt: null` for it.

Steps:
- When the PC sends `POST /api/v1/devices/me/sync` without intervals
- Then the response is `200 OK`
- And when the parent reads the device list again, the PC has a `lastSyncAt`

Observation: HTTP responses from the API.
