# Child status (server)

Endpoint: `GET /api/v1/children/{childId}/status`. Source: [E05-F02-S02](../../../../backlog/epics/E05-policies.md). Format: [catalog README](../README.md).

All scenarios start with a family in `Europe/Berlin` with one child, and a paired PC with one reported account (`S-1-5-21-1-2-3-1001`) that is mapped to the child. An interval has a new `id`, this `sid`, and `durationMilliseconds: 1000`. Its `startedAt` is the `mappedSince` that the API returned for the account, so the clocks of the test and the server do not need to match.

A run in which the family's midnight falls between the upload and the read can fail, because the usage then belongs to yesterday.

### SRV-CST-01 The parent sees the usage and the time left

Status: Automated: SRV_CST_01_GetStatus_ReturnsTimeLeft_WhenUsageIsUploaded
Source: E05-F02-S02

Preconditions:
- The child has a shared limit of 120 minutes and a limit of 1440 minutes for the PC, both for every weekday.

Steps:
- Given the PC has uploaded one interval
- When the parent sends `GET /api/v1/children/{childId}/status`
- Then the response is `200 OK` with `usedSeconds: 1`
- And `devices` holds only the PC, with `usedSeconds: 1`, `isUnlimited: false`, `secondsLeft: 7199`, and `allowedNow: true`

Observation: HTTP responses from the API.

### SRV-CST-02 A repeated upload counts once

Status: Automated: SRV_CST_02_GetStatus_CountsOnce_WhenUploadIsRepeated
Source: E05-F02-S02

Preconditions:
- The child has no limits.

Steps:
- Given the PC has uploaded the same interval twice
- When the parent sends `GET /api/v1/children/{childId}/status`
- Then the response is `200 OK` with `usedSeconds: 1`
- And `devices` holds only the PC, with `usedSeconds: 1`, `isUnlimited: true`, `secondsLeft: null`, and `allowedNow: true`

Observation: HTTP responses from the API.
