# Panel shell and sign-in

Story: E09-F01-S01
Communication: comm/e09-f01-s01

The channel is local (`story-comm.sh init --local`): the developer works in this clone or one of its worktrees.

## Intent

The panel is an empty page today. This story gives it the frame that every M1 screen is built into: a parent can sign in, create an account, see who is signed in, move between the sections, and sign out, on a phone and on a computer, in English and Russian. It also fixes the borders between the folders of the panel and its host with tests, because several agents will add screens in parallel.

## Goals

- A parent always understands what is going on: signed out, session ended, sign-in failed, service not available. The panel never leaves the page without the parent pressing a button.
- One place handles a lost session. A screen that is added later gets it without any code.
- No token reaches scripts, and the browser runs only the panel's own scripts.
- Every page links to the source code of exactly the deployed panel.

Non-goals: content of the Family, Devices, and Rules screens (E09-F07, E09-F06, E09-F03), the approved design (E09-F01-S02), a language or theme switch (E09-F08, E10-F02), live updates (`Live`, E11-F01), automated browser tests (E15-F03-S01), an Android emulator (E01-F03-S10).

Anti-goals: an automatic redirect to the sign-in page, automatic retries, texts in markup, literal colors or sizes.

## Behavior

### Start

1. Until .NET runs, `index.html` shows the product name only. It needs no translation.
2. The panel asks `GET /auth/user`, then sends `POST /api/v1/parents`. It does so at every start with a session: the call is idempotent, creates the account after the first sign-in, and refreshes email and login. No screen is shown before it succeeded, because other API calls need the account.
3. The result is one of these states:

| State | Cause | The parent sees |
|---|---|---|
| Starting | No answer yet | A short loading text |
| Signed out | `401` at the start | Welcome page |
| Session ended | `401` on any later request | Welcome page with "Your session has ended, sign in again" |
| Unavailable | At the start: `503`, any other `5xx`, no connection, timeout, or an unexpected answer | "Service not available" with "Try again", which repeats the start. The text says that the PCs keep following the rules |
| Signed in | Both calls succeeded | The requested page |

A `401` on `POST /api/v1/parents` during the start counts as "Session ended".

### Welcome page

- Replaces the content of every address, also an unknown one, while the parent is not signed in. The address does not change.
- One or two sentences about Brushka, the buttons "Sign in" and "Create account".
- `?signIn=failed` shows that the sign-in did not work. `?signOut=incomplete` shows that the parent may still be signed in at the sign-in page. Unknown values show nothing. A signed-in parent sees neither message.
- The buttons open `/auth/login` or `/auth/register` with `returnUrl` set to the current path and query, without `signIn` and `signOut`. A scanned pairing link therefore survives the sign-in. It does not survive a failed one, because the host returns to `/?signIn=failed`; the parent opens the link again.
- What was typed into a form is lost when the session ends. Accepted, because it is rare: a session ends after 14 days without use, and about 90 days after the sign-in even with daily use. The 90 days are Zitadel's default `RefreshTokenExpiration` ([2160 hours in v4.22.0](https://github.com/zitadel/zitadel/blob/v4.22.0/cmd/defaults.yaml)), which the bootstrap does not change. That a renewal does not extend them is an assumption that was not tested.

### Create account

- New host endpoint `GET /auth/register?returnUrl=<local path>`. It behaves like `/auth/login` in every way (no CSRF check, return address rules, failures end at `/?signIn=failed`, `Cache-Control: no-store`) and adds `prompt=create` to the authorization request. Zitadel then [shows its registration page](https://zitadel.com/docs/guides/integrate/onboarding/end-users).
- To verify by hand on Zitadel v4.22.0: the registration page opens, and after the emailed code the parent is signed in to the panel. If it does not, stop and ask.

### Frame

- Navigation: Family (`/family`), Devices (`/devices`), Rules (`/rules`). At the bottom on a phone, at the side from 768 px. The current section is marked by more than color and with `aria-current`. Visible only when signed in.
- Header: product name, the parent's first name (nothing when it is `null`), "Sign out".
- Sign-out is a plain HTML form with the method `post` to `/auth/logout`. No script sends it.
- `/` leads a signed-in parent to `/family` and leaves no extra entry in the browser history.
- The three sections are screens in their feature folders with only a heading and "This page is not ready yet". Later stories replace them.
- An unknown address shows "Page not found" with a link to the start.
- The footer is on every page, also when signed out: "Source code".
- An unhandled error in the panel shows a fixed bar with a request to reload. Its text is in `index.html` in both languages, because .NET may not run. The same bar appears when the panel's files cannot be loaded. If Blazor does not show it for a failed start by itself, a small script file of the panel starts Blazor and shows it.

### Errors for later screens

- `Api` turns every answer into a value: the content, "session lost" (`401`), "unavailable" (`5xx`, no connection, timeout after 30 seconds), or "refused" with the status code and the problem type (other `4xx`). It repeats nothing.
- `Api` reports `401` through an interface that `Session` implements. The state changes to "Session ended" for the whole panel.
- `Ui` has a component for an error with a title, a text, and an optional "Try again". It gets its texts as parameters. The "Service not available" page uses it.

### Language

- Russian when the browser's first language is Russian (any region), otherwise English. Dates and numbers follow the browser's culture.
- `<html lang>` is set to the language of the texts.
- Texts are read with `IStringLocalizer<T>`. Each folder with texts has one marker class and its files, for example `ShellText`, `ShellText.resx`, `ShellText.ru.resx`. In components the localizer is always called `Text`, so that the key test finds its uses.
- A new language needs only new `.resx` files.

### Style

Temporary styles until E09-F01-S02, with theme tokens only: `data-theme="light"` on `<html>`, `themes/light.css`, CSS isolation per component. The only literal sizes are the breakpoint (CSS variables do not work in media queries) and the width of borders and focus outlines (there is no token). Usable at 360 px without horizontal scrolling, targets at least 44 px high, visible focus, everything works with the keyboard.

### Content Security Policy

The host sends one policy with every answer, instead of `frame-ancestors 'none'` alone:

```
default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self'; img-src 'self'; connect-src 'self'; form-action 'self' <origin of Oidc:Authority>; base-uri 'self'; object-src 'none'; frame-ancestors 'none'
```

- [`wasm-unsafe-eval`](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/content-security-policy?view=aspnetcore-11.0) is required by Blazor WebAssembly. It does not allow JavaScript `eval`.
- `form-action` names the provider, because the sign-out form is redirected there.
- In `Development` only, `connect-src` also allows `http://localhost:*` and `ws://localhost:*` for `dotnet watch`.
- The policy lives in the host folder `PanelFiles`, the one place that knows Blazor. `PanelFiles` may therefore use `Configuration`.
- No `Referrer-Policy` header: the browser default sends only the origin to other sites and keeps `Origin` on the sign-out form. The "Source code" link has `rel="noreferrer"`.

### Version and source link

- The .NET SDK writes the commit into the informational version when it finds the Git repository. The images have no `.git`, so both Dockerfiles take a build argument `SOURCE_COMMIT` and pass it as `SourceRevisionId`. The two composite actions of the images workflow pass `github.sha`.
- The footer links to `<repository>/tree/<commit>` with the commit of the panel's own assembly. Without a commit it links to the repository. The repository address is assembly metadata of the panel project, as in the agent.
- `GET /api/v1/version` answers `200 { "commit": "<40 hex characters>" }`, or `null` when the build has none. It is anonymous, touches no database, and lives in the API host, not in a module. Through the panel host it needs a session like every `/api` call. The panel does not use it: panel and API are deployed separately, so their commits can differ.
- Reading the commit out of the informational version exists in the agent (`BuildInfo`). The panel and the API host each get their own few lines, because the three may not reference each other and `Brushka.Shared.Contracts` holds no behavior. Name this reason in the PR.

## Structure

- Panel folders as in ADR-0032: `Bootstrap`, `Shell`, `Session`, `Api`, `Ui`, `Features/Family`, `Features/Devices`, `Features/Rules`. `Pages/` and `Layout/` are removed. `Live` is not created before it has content.
- The welcome, "Service not available", and "Page not found" pages are in `Shell`. The state and the start of a sign-in are in `Session`.
- Only `Session` navigates to `/auth/login` and `/auth/register`, with a full page load.
- What the panel and its host both know (the paths under `/auth`) goes into `Brushka.Shared.Contracts.Panel`.
- `HttpClient` comes from `IHttpClientFactory`; the CSRF header is added in one message handler.

### Border tests

New test project `src/tests/fitness/Brushka.Web.ArchitectureTests`, in `web.slnf`, `linux.slnf`, and `Brushka.slnx`, with its own step in the `Linux unit` job. It is separate from `Brushka.ArchitectureTests` because that project belongs to `server.slnf`, and backend work must not need to build the panel.

- It loads the assemblies of the panel and the host with ArchUnitNET and checks the folder tables of ADR-0032 and ADR-0016.
- A type in a folder that the table does not name is a violation, except the files that ADR-0032 allows in the root of the panel and `Program` of the host.
- A table that finds no types fails.
- Planted violations: one per table, one feature that uses another feature in C#, and one component used only in the markup of another feature.
- To verify first: that ArchUnitNET sees a component used only in markup (it appears in the compiled code as a type argument of `OpenComponent<T>`). If it does not, read the compiled code another way and record the reason in the ADR. The planted violation stays.

## Acceptance criteria and tests

| Criterion | Proof | Level |
|---|---|---|
| Start states | Session with a substituted client: each row of the table, `401` at each of the two calls, "Try again" after a failure | Unit |
| `503` starts no sign-in, `401` does not navigate either | Session and shell with a fake navigation: no navigation after either; navigation only after a click | Unit, bUnit |
| Lost session | A `401` on any later request changes the state once, also for parallel requests | Unit |
| Translation of answers, CSRF header, no retry | `Api` over a scripted HTTP handler: each kind of answer, a timeout, a lost connection; exactly one request | Unit |
| Shell | bUnit: every state, navigation with the current section, name and missing name, sign-out form (method, address), footer with and without a commit, page not found | Unit, bUnit |
| Messages | bUnit: `signIn=failed`, `signOut=incomplete`, unknown value, signed-in parent | Unit, bUnit |
| Return address | Path and query kept, `signIn` and `signOut` removed, value escaped | Unit |
| Both languages | Every key used in a folder exists in its `.resx`; English and Russian have the same keys and placeholders; `ru`, `ru-KZ`, `en-GB`, `fr` choose the expected language | Unit |
| `/auth/register` | Redirect to the provider with `prompt=create`, `S256`, and state; complete sign-in through the fake provider; foreign return address becomes `/`; unavailable provider; `/auth/login` still sends no `prompt` | Integration |
| CSRF declaration | The existing endpoint test lists `/auth/register` among the endpoints without a check | Integration |
| Policy | Exact header on a page, an API answer, and an error, with the provider's origin; the additions exist only in `Development` | Unit, integration |
| Files of the panel | The page, the script, the theme, and the scoped styles are served; `index.html` has no inline script or style | Integration |
| `/api/v1/version` | `200` without a token, 40 characters or `null`; parsing of versions with, without, and with a malformed commit; endpoint on the anonymous allowlist | Unit, integration |
| Folder borders | The rules on the real assemblies and on the planted violations | Fitness |
| `.razor` in the inspection gate | A planted violation in a component is reported. Result in ADR-0015. If it is not reported, stop and ask | Manual |
| Commit in the images | Build both with `SOURCE_COMMIT`: the footer link and `/api/v1/version` show it. Build without it: link to the repository, `null` | Manual |

There is no family data and no new endpoint with personal data, so cross-family and log tests do not apply. The existing log tests of the panel host cover `/auth/user`; one more covers a sign-in through `/auth/register`.

### Checks in a browser

The developer agent runs these with Playwright against the panel host and the real API and Zitadel of the dev stack. It keeps the scripts and screenshots in `.scratch/`.

1. Chromium at 360 x 800 with touch and at 1440 x 900, English and Russian: every state and page. No horizontal scrolling, no text cut off, no message about the policy in the console.
2. The same pages in WebKit with an iPhone profile. WebKit may [not keep `Secure` cookies on `http://localhost`](https://bugs.webkit.org/show_bug.cgi?id=281149), so the answers of `/auth/user` and `/api` are scripted there. Real sign-in in Safari stays unverified until the deployment to `dev`; write this into the story's notes.
3. Chromium, the whole path: create an account, sign out, sign in, `WEB-SIG-01` to `WEB-SIG-04`. The sign-out form must pass the policy and reach the provider.
4. The published image: the panel loads, with the policy and without console errors.
5. `dotnet watch` still updates the page.

### Check on the owner's phone (required)

The story is not done without it. The agent runs the check, the owner connects the phone.

1. The agent asks the owner to connect the Android phone by USB, to turn on USB debugging, and to accept the PC. `adb` comes from Google's platform tools; the owner agrees before it is installed.
2. `adb reverse` for the ports `5090` (panel), `8080` (Zitadel), and `8025` (Mailpit). The phone opens `http://localhost:5090`; no setting changes.
3. The agent drives Chrome on the phone through its [remote debugging port](https://developer.chrome.com/docs/devtools/remote-debugging). It opens a tab of its own, never reads or closes the owner's tabs, uses a test account, and signs out at the end.
4. Checked: loading, welcome page, create account, sign-in, the three sections, turning the phone, sign-out, and the time of the first load. Screenshots go to `.scratch/`.
5. The owner looks at the panel on the phone and confirms.
6. At the end the agent removes the port forwarding. The result is written into the story's notes, without personal data.

These steps become a short section "Check the panel on an Android phone" in `docs/operations/server-development.md`.

## Approaches

| Question | Options | Outcome |
|---|---|---|
| A visitor without a session | Page with buttons; automatic redirect; page plus a dialog over the open screen when the session ends | Page with buttons. A redirect would hide the messages after a failed sign-in and send the parent back to the sign-in after a sign-out. The dialog costs more states than a rare case is worth |
| "Create account" | Now; only "Sign in" | Now. A new parent looks for it first |
| Texts | `IStringLocalizer`; static class as in the agent; generated properties | `IStringLocalizer`, the documented way for Blazor. A test replaces the compiler check of the keys |
| Phone check | Browser emulation; real phone; Android emulator | Emulation in two engines and the owner's phone now, the emulator as E01-F03-S10. An iPhone simulator needs a Mac |

## Decisions

Owner, 2026-12-28:

- Welcome page instead of a redirect; ADR-0032 is made more precise.
- "Create account" with `GET /auth/register` is added to the story.
- The source link uses the panel's own commit. `/api/v1/version` is anonymous. The commit reaches the images as a build argument.
- Placeholder pages for the three sections; `/` leads to Family.
- `IStringLocalizer`, two languages for now. The MVP scope names English and Russian; the other languages of the agent can follow with files only.
- `POST /api/v1/parents` at every start.
- The policy, the border tests on compiled assemblies, navigation at the bottom on a phone and at the side on wide screens.
- The developer agent checks the panel itself. The check on the owner's phone is required in this story.
- The Android emulator is a story of its own, before the first screens with forms.
- The provider's limit of 90 days for a session stays: a sign-in every three months is acceptable, and a stolen session cannot live forever.
- The whole specification, including the designer's decisions below, is approved.

Designer, approved by the owner:

- "Session ended" replaces the whole page content, also when only one of several requests got `401`.
- A separate project for the border tests of the web part.
- A `401` of `POST /api/v1/parents` at the start shows "Session ended".
- The error bar in `index.html` has both languages at once and is an exception to "all strings from resource files".
- No `Referrer-Policy` header.

New dependencies, all MIT: `Microsoft.Extensions.Localization` 11.0.1 and `Microsoft.Extensions.Http` 11.0.1 in the panel, `bunit` 2.16.3 in its tests. No new kind of child data. No hosting cost.

## Documentation to change

- ADR-0032: the parent starts the sign-in with a button, `Session` performs it; the states; `IStringLocalizer` and the name `Text`; Enforcement names the new test project.
- ADR-0016: `/auth/register` in the HTTP contract, the policy, `PanelFiles` uses `Configuration`, Host structure is checked by tests, the 90-day limit of the provider next to the 14 days (marked as Zitadel's default, not tested).
- ADR-0014: Enforcement and the project layout name the new test project and its rules.
- ADR-0015: the result for `.razor` files.
- `security-and-privacy.md`: section 4 (`/auth/register` has no CSRF check, same reason as `/auth/login`), section 5 (the policy).
- `overview.md` section 6.4 if it contradicts any of this. `deployment.md`: the build argument.
- `server-development.md`: sign-in through the page, the phone section. `AGENTS.md` and `.agents/rules/web.md`: the test project, `Text`, the welcome page. `.agents/rules/tests.md`: new shared test helpers.
- `bruno/`: a request for `/api/v1/version`. The OpenAPI document is regenerated.
- `docs/operations/test-scenarios/e2e/web/`: `sign-in.md` uses the buttons, plus scenarios for creating an account, a cancelled or failed sign-in, and an ended session; a new file for the shell (languages, navigation, source link, service not available).
- Backlog: status and notes of E09-F01-S01. E11-F01 notes: the policy's `connect-src 'self'` must be checked with WebSockets in Safari.

## Left to the builder

Names and private structure of types and components, exact wording of the texts in both languages, appearance within the rules above, and the layout of the browser scripts in `.scratch/`.
