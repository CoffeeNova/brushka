# Web panel e2e harness

Story: E15-F03-S01
Communication: comm/e15-f03-s01

The channel is local (`story-comm.sh init --local`): the developer works in this clone or one of its worktrees. The file is `communication.md`, the script `.agents/scripts/story-comm.sh`. The story branch `test/e15-f03-s01-web-panel-e2e-harness` is checked out in `E:\Repository\game-over-worktrees\E15-F03-S01`.

## Intent

The panel, its host, the API, and Zitadel are checked together only by hand. A Zitadel upgrade, a trimmed panel, or a changed cookie can break sign-in while every other test stays green. This story runs the web scenarios of the catalog every night in a real browser against the built images.

## Goals

- The 12 scenarios `WEB-SIG-01` to `07` and `WEB-SHL-01` to `05` are automated, in the wording they have after E09-F07-S01 and E09-F06-S01 are merged.
- The nightly workflow runs the server and the web suite side by side. A failure names its scenario and leaves a screenshot, a trace, and service logs.
- The next panel story can automate its scenarios without building helpers first.

## Non-goals

- `WEB-FAM-*` and the device scenarios: new story E15-F03-S02.
- Production code changes. No limit or lifetime changes for a test.
- Runs on pull requests, a required check, browsers other than Chromium, Android.

## Anti-goals

- A green run that tested nothing.
- A test that checks the texts of temporary screens more closely than its scenario does.
- Copies of the server suite's helpers.

## Decisions of the owner (2026-12-31)

1. E09-F07-S01 and E09-F06-S01 probably reach `main` first, and this story builds on them. Their own scenarios are automated in a separate story, E15-F03-S02.
2. A project of its own for the web suite, a shared library, and two parallel jobs in one workflow (approach A below).
3. The channel is local, because the developer works on this PC.

Proposed by the designer, approved with this spec:

4. Screenshots and traces are kept only for failed tests, only when a folder for them is configured (CI does), for 7 days.
5. The pull request proves the workflow through a temporary `pull_request` trigger, as E15-F02-S01 did.
6. The workflow is renamed from `Server e2e` to `E2E`. Its file name and cron line stay.

## Approaches

The server suite is written for a client origin `localhost:5090` without a listener: `RedirectCapture`, `ClientPageWatch`, and `ClientNavigationWatch` record the redirect and expect the navigation to end there. The web suite needs the real panel host on that address, because the redirect URIs are registered for it. So the two suites do not share a running stack. Checked on 2026-12-31 with Playwright 1.66.0: a redirect from another server to a routed origin is not intercepted and reaches a real listener there.

| Approach | Trade-off | Outcome |
|---|---|---|
| A. Project `Brushka.Web.E2ETests`, shared library, two jobs with a stack each | Independent failures, no order between suites, separate password limits. Shared code moves out of the server project, images are built twice | Chosen by the owner |
| B. One project, one job: server tests, then start `web`, then web tests | No code moves, one build. The order is easy to break locally, longer run, a broken stack fails both | Rejected |

Copying the helpers into a second project is ruled out by `.agents/rules/tests.md`.

## Order of work

The developer starts after E09-F07-S01 and E09-F06-S01 are in `origin/main`, and merges `origin/main` into the story branch first. Then they read `web/sign-in.md` and `web/shell.md` again: the merged wording is what gets automated. Known changes from the spec of E09-F07-S01: the text in `WEB-SHL-04`, and `WEB-SIG-07` ends the session by deleting the cookie and using a screen. E09-F06-S01 had no spec when this was written. The parents of these tests have no family. When a merged section needs one to show what a scenario expects, the setup creates it through the panel's own form; E15-F03-S02 then reuses that step. If a merged change contradicts this spec, ask on the channel.

## Projects

`src/tests/e2e/Brushka.E2ETests.Support`: a library, not a test project (it overrides `IsTestProject`, `OutputType`, and the NUnit runner of `src/tests/Directory.Build.props`). It holds what both suites use, moved, not copied:

| Part | Change |
|---|---|
| `LoginV2`, `LoginPageState`, `PasswordPacer`, `SecondResponseWatch`, and the watches `LoginV2` needs | `LoginV2` no longer knows `AuthorizationRequest`; the server suite passes the address |
| `Mailpit`, `MailMessage` | None |
| `ComposeStack`, `ProcessRunner`, `Polling`, `RepositoryPaths` | `ComposeStack` can also read the logs of a service |
| `ProviderOutage` | Becomes an outage of any service, with the same guarantee: the service is always started again |
| `StackRequirement`, the reachability check of `StackProbe`, `Cleanup`, the Chromium installation | None in behavior |
| Settings both suites use (provider, Mailpit, and API addresses, client origin) | The settings with the client secret stay in the server project |

Everything about OIDC as a client, `RedirectCapture`, API callers, simulated PCs, and `ZitadelAdmin` stays in `Brushka.Server.E2ETests`. The tests of moved helpers stay there too. The server scenarios keep their names and behavior.

`src/tests/e2e/Brushka.Web.E2ETests`: the web suite. It references only the library, no product project.

Both go into `Brushka.slnx` and `linux.slnf`. Neither goes into `server.slnf` or `web.slnf`, for the reason ADR-0014 already gives. No new package.

## Web suite

- **Stack check.** `E2E_RUN=true` is required, then the provider, Mailpit, the API, and the panel host (`/health/ready` on port 5090) must answer. Otherwise the tests are inconclusive locally and fail in GitHub Actions. New setting `E2E__Panel__BaseUrl` is not offered: the redirect URIs fix the address.
- **Browser session.** One browser context per test, with a chosen language and window size. Default: `en-US`, 1440 x 900.
- **Parent.** Created through the panel: "Create account", registration in Login V2, code from Mailpit. This leaves the parent signed in. When Login V2 shows its known error after it created the user (notes of E15-F02-S01), the setup signs in instead. `WEB-SIG-05` itself stays strict.
- **Panel page.** A helper opens addresses, presses "Sign in", "Create account", and "Sign out", sends `fetch` requests with `X-CSRF: 1` from the page, and lists cookies. Elements are found by role and name.
- **Rules.** Name: scenario ID, then `Method_Outcome_WhenCondition`. One act per test: a scenario with several acts becomes several tests with the same ID, and its status lists all of them. No test depends on another or on the order. Tests run one after another. Messages never contain a token, a code, a cookie value, or an email.

### Scenarios that need care

| Scenario | How |
|---|---|
| `WEB-SIG-01` | The parent is created in one context and signs in from a second, empty one |
| `WEB-SIG-02` | A persistent Chromium profile in a temporary folder, closed and started again. A saved storage state is no restart |
| `WEB-SIG-03` | A parent signs in at the start of the run and their page stays open and idle. The test waits until the session is between 10.5 and 14 minutes old, so a renewal is due and the token is still valid. The panel must not be reloaded before the 20 requests, because its own request would renew the token. The host's log has exactly one more `POST` to the token endpoint after both rounds than before them. An older session fails with a message that says so |
| `WEB-SIG-04` | Ends on the password page, without a password step |
| `WEB-SHL-01` | The language of the browser context, three cases: `ru-RU`, `en-US`, `fr-FR` |
| `WEB-SHL-02` | Positions of the navigation from its box; no sideways scrolling means that the page's scroll width is not larger than its client width, on every section |
| `WEB-SHL-03` | The overlay passes `SOURCE_COMMIT` as a build argument to `web`. The test reads the same variable. Unset, it is inconclusive locally and fails in GitHub Actions |
| `WEB-SHL-04` | Stops the service `api`, and always starts it again and waits for `/health/ready`, also after a failure |

## Evidence of a failure

- When `E2E_EVIDENCE_DIR` is set, every context records a trace. A failed test writes a full-page screenshot and the trace, named after the test. A passed test writes nothing. Exception: the first browser of `WEB-SIG-02` is closed by the test itself, before the result is known, so only the second one leaves evidence.
- Failing to write evidence never hides the failure of the test.
- What a trace can contain: a random address on `example.com`, the test password (public in the source), emailed codes, and cookies, among them the encrypted session cookie. All belong to a stack that exists only on that runner. The client secret and the admin token never pass through the browser. The stack is gone when the artifact can be used.
- Artifacts of a public repository [can be downloaded by signed-in GitHub users](https://docs.github.com/en/actions/managing-workflow-runs/downloading-workflow-artifacts), so the variable must never be set for a run against a stack with real accounts. The guide says so.

## Workflow

`.github/workflows/e2e.yml`, one job with a matrix of two suites, `fail-fast: false`, so both run in parallel on runners of their own and no step is written twice:

| | Server | Web |
|---|---|---|
| Job name | `Server e2e` | `Web e2e` |
| Compose profile | `api` | `web` |
| Limit of the test step | 45 minutes | 30 minutes |

- `SOURCE_COMMIT` is `github.sha` for the job.
- The web suite also waits for the panel host.
- `--minimum-expected-tests 1` stays for both.
- On failure or cancellation: service logs as today, plus `web` for the web suite. Artifact names contain the suite, because two artifacts of a run cannot share a name. `browser-evidence` holds screenshots and traces for 7 days.
- Never upload `.env`, User Secrets, or resolved compose configuration.
- Not a required check. Standard runners cost nothing for a public repository, so the budget does not change.

The new matrix cannot be proven on `main` before the merge. The developer adds a temporary `pull_request` trigger, both jobs must be green, and the commit is reverted before the merge. One run with a deliberately failing web test must show that the screenshot and trace arrive as an artifact; that commit is reverted too.

## Acceptance criteria and tests

E2e tests in `Brushka.Web.E2ETests` unless noted.

| Criterion | Proof |
|---|---|
| The e2e stack starts the panel host image, pointed at the real API image | The service `web` of the dev compose already does; the overlay adds the build argument. The green job `Web e2e` |
| A project under `src/tests/e2e/` runs the web scenarios with Playwright; browsers installed in CI; names contain IDs | Test names in the catalog, the job |
| Every web scenario at story start is automated | The 12 scenarios have the status `Automated: ...`; the others `Planned: E15-F03-S02` |
| Screenshots and traces as artifacts on failure | The run with the deliberate failure. Helper tests without a stack: a failed test keeps evidence, a passed one does not, no folder means none |
| Same workflow, schedule and manual dispatch | `e2e.yml` |
| The server suite is unchanged | All its tests pass in the job `Server e2e` |

Security-relevant and negative behavior is in the scenarios: `401` without a session, no token readable by scripts, cookie attributes, sign-out at the provider, a refused sign-in, a lost session.

## Documentation

- `docs/operations/test-scenarios/e2e/`: statuses in `sign-in.md` and `shell.md`; every scenario of E09-F07-S01 and E09-F06-S01 with `Planned: E15-F03-S01` becomes `Planned: E15-F03-S02`; `README.md` names the web project, the job, and the panel host.
- `docs/backlog/epics/E15-e2e-scenarios.md`: this story `Done` with notes. Its criterion "Every web scenario in the catalog when the story starts is automated" becomes "The scenarios `WEB-SIG-01` to `07` and `WEB-SHL-01` to `05` are automated, and their status is updated; the scenarios of E09-F07-S01 and E09-F06-S01 follow with E15-F03-S02" (decision 1), and E09-F07-S01 and E09-F06-S01 join its dependencies. New story E15-F03-S02 "Family and device scenarios of the panel", Milestone M1, Todo, depends on E15-F03-S01, E09-F07-S01, E09-F06-S01. Criterion: every scenario planned for it is automated and its status updated. `docs/backlog/README.md`: the story in the web track after E15-F03-S01, and the M1 count.
- `docs/operations/server-development.md`: how to run the web suite, that the service `web` must be stopped for the server suite, that only one suite runs at a time, `SOURCE_COMMIT`, `E2E_EVIDENCE_DIR`, the `WEB-SHL-04` outage, and the workflow's new name and artifacts.
- `docs/architecture/deployment.md`: its text about the workflow `Server e2e`.
- `docs/operations/test-scenarios/manual-regression.md`: only if its web row no longer fits.
- ADR-0014, Solution filters: both e2e projects and the library, and that `web.slnf` leaves them out.
- `.agents/rules/tests.md`: the library, the web suite, and the moved helpers. `AGENTS.md`: the command of the web suite.

## Approvals

- ADR: one changed sentence in ADR-0014. Rules: the helper list in `tests.md`.
- New dependency, new kind of data about children, hosting cost: none.
- Open: nothing.

## Notes for the developer

- The dev stack on this PC is shared with other sessions. Tell the owner before a full run.
- A worktree has no `deploy/compose/.env`; the bootstrap reads and writes the one of the main checkout ([server development](../../operations/server-development.md#dev-environment)). The tests call `docker compose` in their own checkout, so copy the file into the worktree after `apply`. It is git-ignored. Never generate a second one.
- Checked on 2026-12-31 with a throwaway program against a small server of its own, not against the panel: a `__Host-Http-` cookie with `Max-Age` survives closing and starting Chromium with the same persistent profile, on `http://localhost`, and Playwright reports its attributes. A trace holds cookie values and typed passwords in clear text.

## Left to the developer

Names of classes and files, grouping into fixtures, wait intervals within the limits above, and which namespaces the library uses.
