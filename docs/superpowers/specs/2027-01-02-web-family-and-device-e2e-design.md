# Family, device, and rules scenarios of the panel

Story: E15-F03-S02
Communication: comm/e15-f03-s02

The channel is local (`story-comm.sh init --local`): the developer works on this PC, in this clone or one of its worktrees. The file is `communication.md`, the script `.agents/scripts/story-comm.sh`. The story branch `test/e15-f03-s02-family-and-device-scenarios` is checked out in `E:\Repository\game-over-worktrees\E15-F03-S02`.

## Intent

Setting up a family, connecting a PC, linking an account, and setting a limit is the path every parent takes first. Today the built panel, its host, the API, and Zitadel are checked together on this path only by hand. This story runs it every night in a real browser.

## Goals

- Every scenario with the status `Planned: E15-F03-S02` is automated: `WEB-FAM-01` to `07`, `WEB-DEV-01` to `10`, and `WEB-RUL-01` to `04` (21 scenarios).
- The next panel story gets a family, a child, and a paired PC from helpers.

## Non-goals

- Changes of production code, limits, or lifetimes for a test. When a scenario fails because the product is wrong, ask on the channel.
- New scenarios, other browsers, runs on pull requests.

## Anti-goals

- A test that depends on another test or on the order.
- A copy of a helper of the server suite.
- A pairing code, token, or email in the output of a test.

## Order of work

`WEB-RUL-*` and the address `/no-such-page` for `WEB-SIG-07` come with E09-F03-S01 (PR #113, open on 2027-01-02). The developer starts after it is in `origin/main`, merges `origin/main` into the story branch, and reads `web/family.md`, `web/devices.md`, and `web/rules.md` again: the merged wording is what gets automated. If a merged change contradicts this spec, ask on the channel.

## Decisions of the owner (2027-01-02)

1. One parent with a family for a group of tests. Every test opens an empty browser and signs in through the living session at the provider, without a password step (approach A).
2. What a scenario does not check (family, children, pairing, links, limits) is set up with requests from the signed-in browser through the panel host. Reason: the tokens stay in the cookie, and the product needs no test access.
3. The simulated PC and the API client move from the server suite into `Brushka.E2ETests.Support`. They are not copied.
4. The limit of the web test step in CI goes from 30 to 45 minutes, as for the server suite. It costs nothing for a public repository.
5. `web/devices.md` names the wrong address for the start of a pairing. It is `POST /api/v1/devices/pairing-requests`.

## Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| A. Parent and family per fixture, sign-in without a password per test | About 9 sign-ups. The tests of a fixture share a family, so each one brings it into the state it needs | Chosen by the owner |
| B. A new parent for every test | Full isolation, but one paced password step of 11 seconds for each of about 60 tests | Rejected |
| C. One test for a whole scenario | Fewest sign-ups, but breaks "one act per test", and an early failure hides the rest | Rejected |

## Sharing a parent

- A fixture signs a parent up once, deletes the panel's session cookies, and keeps the rest of the browser's storage state: the session at the provider. A new browser context with this state opens the panel, presses "Sign in", and is signed in. Each test so has a panel session with tokens of its own, and no refresh token is used twice.
- Not proven yet: that one saved state works for several contexts one after another. The same context signing in again is proven by `WEB_SIG_07_SignIn_ReturnsToSection_WhenSessionWasLost`. The developer proves it first. If the provider changes its cookies on a sign-in, the approved fallback is to save the state again after every sign-in.
- The sign-in lands on `/no-such-page`. No section is open there, so the panel has not loaded the family yet, and the test can change it before it opens the page under test.
- The state and everything built from it is kept in memory only and never printed.

## Fixtures

| Fixture | Scenarios | Family |
|---|---|---|
| Creating a family | `WEB-FAM-01` to `03` | One shared parent without a family for the tests that create none; a parent of its own for each test that creates one, because a family cannot be deleted |
| Family without devices | `WEB-FAM-04` to `07`, the empty list of `WEB-DEV-07`, `WEB-RUL-04` | Never pairs a PC. Each test removes all children first |
| Adding a device | `WEB-DEV-01` to `04`, `06` | Each test has a PC of its own |
| Provider outage | `WEB-DEV-05` | A PC of its own for each test, signed in before the outage |
| Devices and accounts | `WEB-DEV-07` to `10` | One child, `Mia`, and a PC of its own for each test, found by its ID and not by its name |
| Rules | `WEB-RUL-01` to `03` | Each test replaces the children by one new child, with PCs of its own. With one child, `/rules` opens the child at once |

One act per test, as in E15-F03-S01: a scenario with several acts becomes several tests with the same ID, and its status lists all of them.

## Scenarios that need care

| Scenario | How |
|---|---|
| `WEB-FAM-01` | Time zone of the browser context `Asia/Tokyo` |
| `WEB-FAM-02` | The test answers `POST /api/v1/families` itself: `403`, `application/problem+json`, type `email-verification-required` |
| `WEB-FAM-03` | Two pages of one browser context, so both have the same session |
| `WEB-FAM-07` | The route sends the request on, waits for the answer, and then aborts. The count of requests shows that the panel sent it once |
| `WEB-DEV-02` | Opens the link in a browser with the provider session but without a panel session |
| `WEB-DEV-03` | The unknown code comes from `UserCodes.NewUnknown` |
| `WEB-DEV-05` | Code, check, and name are entered before the outage. Zitadel is always started again, also after a failure |
| `WEB-DEV-07` | Time zone of the browser context `Asia/Tokyo`, so a panel that showed the time of the server or the runner would fail. The expected time is made from `lastSyncAt` of the API. White space is normalized before comparing, because the formatted time can hold a narrow no-break space |
| `WEB-RUL-03` | The other change is a `PUT` from the browser with the current `ETag`. Two `PUT` requests of the panel are recorded, and the second has the `ETag` of the policy read after the first |

A pairing code is compared as a Boolean with a neutral message. Actions of Playwright that carry a code (typing it, opening the link) replace the exception of Playwright, whose text repeats it, as `LoginV2` does.

## Shared library

`Brushka.E2ETests.Support` gets, moved with their namespaces:

- `Api`: the API client, request, reply, paths, and response models. The web suite's own reply type goes away; requests from the browser answer with the same type, now with a body, `If-Match`, and `ETag`.
- `Devices`: the simulated PC, its assertion, the provider's reply, and the unknown codes. The PC also reports accounts and syncs, and the steps of the server suite call that.
- The outage of the provider, which both suites use now.

What only the server suite uses (token claims, the expiring pairing, parents with tokens) stays. The tests of moved helpers stay in `Brushka.Server.E2ETests`. No scenario of the server suite changes. No new package.

## Run time

The web job took 14.6 minutes on 2026-12-31. This story adds about 60 tests, 9 sign-ups, and 2 outages; the estimate is 8 to 10 minutes more. `WEB-SIG-03` can start later than 14 minutes after the start of the run, then signs in again and waits another 10.5 minutes. The limit of 45 minutes covers that. The developer writes the measured time into the guide.

## Acceptance criteria and tests

| Criterion | Level | Proof |
|---|---|---|
| Every scenario planned for this story is automated in `Brushka.Web.E2ETests`, and its status is updated | E2e | Test names with the scenario IDs. `git grep "^Status: Planned: E15-F03-S02" -- docs ':!docs/superpowers'` finds nothing |
| A parent can be shared without sharing a panel session | E2e | The proof named in "Sharing a parent", kept as a test only if it does not repeat a scenario |
| Moved helpers work as before | Helper tests, e2e | The helper tests pass in `linux.slnf`; the server suite passes in CI |
| A request or reply from the browser does not print its body | Helper test | `ToString` without the body and the code |
| The suite fits the limit | CI | A manual run of the workflow on the story branch is green in both jobs |

Integration tests: none. The story adds no endpoint and no production code. Negative cases are in the scenarios: a malformed and an unknown code, a refused device, an unconfirmed email, a lost answer, an outage, a conflict. Cross-family access is covered by the server suite and the integration tests.

## CI

`e2e.yml`: only the limit of the web suite changes. The workflow is on `main`, so `gh workflow run e2e.yml --ref <story branch>` runs it from the branch without a temporary trigger.

## Documentation

- `docs/operations/test-scenarios/e2e/web/family.md`, `devices.md`, `rules.md`: statuses. `devices.md`: the address of decision 5.
- `docs/backlog/epics/E15-e2e-scenarios.md`: title "Family, device, and rules scenarios of the panel", status `Done`, and notes with what lasts: why a parent is shared and how, why the setup goes through the panel host, the changed limit.
- `docs/operations/server-development.md`, section about the web suite: it also writes families and devices, `WEB-DEV-05` stops Zitadel, the overlay is needed for the simulated PCs, the measured time, and how to start Zitadel after a killed run.
- `.agents/rules/tests.md`: the moved helpers, and the new ones of the web suite.

## Approvals

- ADR, new dependency, new data about children, hosting cost: none. Rules: only the list of helpers.
- Open: nothing.

## Notes for the developer

- The dev stack on this PC is shared with other sessions. Tell the owner before a full run.
- The tests call `docker compose` in their own checkout. Copy `deploy/compose/.env` from the main checkout into the worktree after `apply`. Never generate a second one.
- `SOURCE_COMMIT` and the rest of the setup are in `docs/operations/server-development.md`, Run the web e2e tests.

## Left to the developer

Names of fixtures and helpers that the plan does not fix, wait intervals, and the split of a scenario into tests where the plan leaves a choice.
