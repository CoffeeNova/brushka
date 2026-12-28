# Child status design

Story: E05-F02-S02
Communication: comm/e05-f02-s02

The channel is local (`story-comm.sh init --local`): the developer works in this clone or one of its worktrees. The story branch is `feat/e05-f02-s02-child-status`, worktree `E:\Repository\game-over-worktrees\E05-F02-S02`.

## Intent

A parent opens the panel and sees, for each PC of a child, how much was played today, how much time is left, whether use is allowed now, and when that changes by itself. The server computes it with the same policy engine as the PC. The panel only shows it (ADR-0017).

## Scope

Goals: `GET /api/v1/children/{childId}/status`, the sum of today's usage per PC, one evaluation interface in Policies.

Non-goals: storing the last sync time of a PC (new story E04-F03-S01), the grants feature (E05-F05), allowed time windows (E05-F03), lock now (E05-F07), totals of other PCs in the sync payload (E05-F04), the panel screen (E09-F03-S01), live updates (E11).

Anti-goals: the panel has to compute something; a PC and the server divide the same interval differently between days; made-up numbers when the family day is unknown.

## Owner decisions

| Decision | Reason |
|---|---|
| The shared limit counts the usage of all PCs of the child, although a PC counts only its own usage until E05-F04 | It is the rule of ADR-0027 and the final behavior. E05-F04 is a `Must` of the MVP, so no family sees the difference. Mirroring the PC would be temporary code. Known limit until then: with two or more PCs and a shared limit the panel can show less time than the PC gives |
| The age of the data is not part of this story. A new story E04-F03-S01 in M1 stores the last sync time in Devices and returns it in the device list, before E09-F06-S02 and E09-F03-S01 | This story stays a read without new data. The end of the last interval was rejected as a substitute: "2 hours ago" can mean "did not play" or "no connection" |
| Approach A: the endpoint is in Usage, Policies runs the engine | See Approaches |
| `isUnlimited` says explicitly that no limit applies | `secondsLeft: null` alone is easily read as "unknown" |
| `usedSeconds` of the whole child next to the PCs | Without it "played 0, 30 minutes left" on one PC has no explanation, and the panel must not add numbers |
| `localDate` once per response, not per PC as the story says | A family has one date |
| `nextChangeAt` is the moment the answer changes by itself, also when nobody plays | Today always the start of the next family day. With E05-F03 it can be the edge of a time window |
| No PC name in the response | The panel has the device list, and a name can contain a child's name |
| Unknown time zone gives `500` and an error in the log | Honest error instead of made-up numbers. It blocks nothing on the PC |

## Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| A. Endpoint in Usage; Usage sums the time and asks Policies through `Contracts` what it means | Rules stay in one module: windows, grants, and lock now are added inside Policies later. One more interface in `Policies.Contracts` | Chosen by the owner |
| B. Everything in Usage, limits read from Policies | Like sync, but limits are converted to the wire shape and back, and every new rule passes through `Contracts` | Rejected |
| C. Endpoint in Policies next to `/policy` | Usage already depends on Policies, so the two modules would depend on each other | Rejected |

## API

`GET /api/v1/children/{childId}/status`, policy `ParentAccount` (Owners and Admins), like `GET .../policy`. No rate limit of its own, no `ETag`.

Response `200` `ChildStatusResponse`:

| Field | Meaning |
|---|---|
| `localDate` | Today in the family time zone |
| `usedSeconds` | Today's usage on all PCs in `devices`; equals the sum of their `usedSeconds` |
| `devices[]` | Every PC with an account mapped to the child, ordered by ID. The same PCs as in `/policy`, accounts currently removed from the PC included. Empty without a PC |
| `devices[].deviceId` | |
| `devices[].usedSeconds` | Today's usage on this PC, whole seconds, rounded down |
| `devices[].isUnlimited` | True when no limit applies today |
| `devices[].secondsLeft` | Null exactly when `isUnlimited` is true, otherwise 0 or more |
| `devices[].allowedNow` | |
| `devices[].nextChangeAt` | UTC |

Other statuses: `401` (no token, device token), `403` (parent without an account), `404` (unknown child, child of another family), `500` (time zone of the family unknown to the engine).

## Today's usage

- One `now` per request, read once from `TimeProvider`. The day is `FamilyCalendar.Day(now, timeZone)`.
- Counted: intervals of the child on its currently mapped accounts that start at or after `mappedSince` of the account. `mappedSince` null means no cutoff.
- Stored starts are cut to whole milliseconds, so `mappedSince` is cut the same way before comparing. One function does both.
- An interval counts with `FamilyDay.Overlap`, the function the PC uses, so an interval across midnight is divided equally on both sides.
- The daily total is not used: it also holds time from before a mapping back to the same child.
- Usage on a PC that is no longer linked to the child does not count, not even for the shared limit. This follows from the owner decision in ADR-0010 that changing the child of an account resets the time.
- Milliseconds of all accounts of the child on one PC are summed first, then rounded down to seconds, in the child's favour.
- The query reads only intervals that can touch the day: start before the end of the day, and later than the longest accepted duration (15 minutes) before its start. It uses the index on child and start.

## Modules

### Devices

`IMappedAccounts` gets a method that lists the mapped accounts of a child: account ID, device ID, `MappedSince`. No SID. Removed accounts included, with the reason that already stands at `MappedAccountsOfDevice`.

### Policies

New contract `IChildTimeLeft.Evaluate`: takes family ID, child ID, `now`, time zone ID, and the used seconds per PC (every PC of the child, 0 included). Returns per PC, in the given order: seconds left (null for unlimited), allowed now, next change. The implementation loads the policy once, runs `DailyLimitEngine` per PC with the usage of all PCs, and passes no grants until E05-F05. A child without a stored policy is unlimited. An unknown time zone is an expected error of the contract.

`Policies.Contracts` cannot use types of `Brushka.Shared.Policy` (ADR-0014), so the contract has its own records.

### Usage

- Domain: a pure function that turns accounts, intervals, and the family day into used seconds per PC. It keeps a PC without usage, with 0.
- Application: slice `Status/GetChildStatus` with query, handler, specification, and models. Order: family of the child, time zone, day, accounts, intervals, evaluation.
- Api: endpoint and mapper. The DTOs go to `Brushka.Shared.Contracts`.

No table, migration, setting, dependency, or hosting cost.

## Consistency

The reads of four modules share no transaction. A sync, a saved policy, or a remap that commits in between is visible in part of the answer, and the next request shows it completely. No lock is taken: a read must not hold up a sync.

## Security and privacy

- `IChildProfiles.FindFamily` returns null for a child outside the caller's families, and the family query filter covers every later read. A parent of two families is safe because each lookup also names the family.
- Nothing new is stored. The response holds usage times of a child, no name and no SID.
- The handler logs only the unknown time zone, with the family ID. Usage never reaches a log.

## Acceptance criteria and tests

| Criterion | Tests | Level |
|---|---|---|
| The endpoint returns the fields per PC from stored usage, limits, and time zone | A child with a policy, two PCs, and usage on one of them: full body | Integration |
| Same result as the engine | The Policies implementation gives what `DailyLimitEngine.Evaluate` gives for the same input: device limit, shared limit over two PCs, unlimited, no policy, limit used up | Unit |
| Unlimited is explicit | `isUnlimited` true with null `secondsLeft`; false with 0 when the time is used up | Unit |
| Today's usage | Interval across midnight at both ends of the day, interval of yesterday, DST day, two accounts on one PC, PC without usage, rounding down | Unit |
| The current mapping counts | Usage before `mappedSince`, a start in the same millisecond, null `mappedSince`; one remap to another child and back over the API and the database | Unit, integration |
| The query finds the right rows | Conditions of the specification | Unit |
| Child without a PC | Empty `devices`, `usedSeconds` 0 | Unit |
| Access | Admin `200`; other family through `CrossFamily` `404`; device token `401`; no token `401`; parent without an account `403`. Unknown child: not found | Integration; unknown child unit |
| Unknown time zone | Error value in Usage and Policies; `500` over HTTP and one log entry with the family ID | Unit, integration |

No test for personal data in logs: the endpoint receives and returns no name, email, or SID (`.agents/rules/tests.md`).

E2e scenarios in a new file `docs/operations/test-scenarios/e2e/server/child-status.md`, automated in `Brushka.Server.E2ETests`: a PC uploads usage and the parent sees it with the time left; a repeated upload counts once. `SRV-SYN-02` then no longer needs its remark that no endpoint returns usage.

## Documentation and other files

- ADR-0027: update with the split (Usage sums, Policies evaluates), approaches A to C, and the known limit until E05-F04. No new ADR.
- `overview.md`: one sentence on the status endpoint in section 7, where the shared limit is described.
- OpenAPI document, Bruno request `Policies/get-status.yml`.
- `.agents/rules/tests.md`: only when a reusable helper is added or changed.

Backlog:

- E05-F02-S02: criteria brought in line with the fields above, note on the known limit, status `Done`.
- New story E04-F03-S01 "Store the last sync time of a PC", milestone M1, depends on E06-F06-S01: each sync stores its time for the PC; the device list returns it, null before the first sync; section 7 of `security-and-privacy.md` names it. It goes into the M1 server track of `docs/backlog/README.md`, and the number of M1 stories grows by one.
- E09-F06-S02 and E09-F03-S01 depend on E04-F03-S01. Note in E09-F03-S01: show how old the numbers are, and use `isUnlimited`.
- Note on E05-F04: PC and server give the same result for a child with two PCs (test).
- Note on E05-F03, E05-F05, and E05-F07: the rule is added in the Policies implementation of the evaluation, not in Usage.

## Approved and open

Approved by the owner on 2026-12-28: everything under Owner decisions. No new dependency, no new kind of child data, no hosting cost. Nothing is open.

## Decided by the designer

Names of the endpoint fields and of `IChildTimeLeft`; order of the PCs; no rate limit, because the other parent reads have none; no lock.

## Left to the builder

File split, names not given here, exact log text, test helper names.
