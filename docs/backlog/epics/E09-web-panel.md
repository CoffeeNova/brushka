# E09 Parent web panel

Goal: everything a parent does, from any device, phone first.

Architecture: [ADR-0007](../../architecture/decisions/0007-blazor-wasm-web-panel.md), [ADR-0016](../../architecture/decisions/0016-web-panel-bff.md), [ADR-0024](../../architecture/decisions/0024-external-identity-provider.md) (sign-in through an external OIDC provider), [ADR-0032](../../architecture/decisions/0032-web-panel-structure.md) (folders and dependency rules of the panel).

| ID | Feature | Description | Release | Priority | Depends on |
|---|---|---|---|---|---|
| E09-F01 | Panel shell | Blazor WASM app, sign-in through the panel host, navigation, responsive layout, localization (English, Russian), CSP | MVP | Must | E09-F11, E10-F02 |
| E09-F02 | Dashboard | Per child: time left today, active device, live updates | MVP | Must | E09-F01, E11-F01 |
| E09-F03 | Policy editor | Device and shared limits, allowed windows, grants, lock now | MVP | Must | E05-F02, E05-F03, E05-F05 |
| E09-F04 | Usage reports | Per child per day for 7 and 30 days, per device breakdown | MVP | Must | E09-F01, E05-F09 |
| E09-F05 | Time request inbox | Live list of requests, approve or decline | MVP | Should | E05-F06 |
| E09-F06 | Devices screens | Pairing (enter code), account mapping, status, unpair, admin warning | MVP | Must | E04-F01 |
| E09-F07 | Family screens | Children, members, invitations, PINs, audit log | MVP | Must | E03-F01 |
| E09-F08 | Account settings | Profile, language, theme, external logins, sessions, export and deletion | MVP | Must | E02-F04 |
| E09-F09 | Alerts view | Tamper events and silent devices | MVP | Must | E08-F04 |
| E09-F10 | PWA and web push | Installable panel, web push notifications to parents | Post-MVP | Should | E09-F01 |
| E09-F11 | Panel host (BFF) | ASP.NET Core host in its own container: serves the SPA, signs parents in as a confidential OAuth client of the identity provider, keeps tokens in an encrypted HttpOnly cookie, forwards `/api` and `/hubs` to the API with YARP, CSRF protection ([ADR-0016](../../architecture/decisions/0016-web-panel-bff.md)) | MVP | Must | E02-F05 |

Notes on E09-F03: "lock now" is part of it only when E05-F07 (`Should`) ships.

## Stories

### E09-F11-S01 Panel host with BFF sign-in
Milestone: M1 | Status: Done | Depends on: E02-F05-S02, E02-F05-S06

Acceptance criteria:
- A `Brushka.Web.Host` project serves the Blazor WASM panel and offers `/auth/login`, `/auth/logout`, and `/auth/user` (the signed-in parent's first name, never tokens).
- Sign-in uses the `OpenIdConnect` handler against the identity provider (Zitadel in the dev compose, [ADR-0024](../../architecture/decisions/0024-external-identity-provider.md)) as the confidential `web-panel` client with code + PKCE (`S256`); provider-specific values (authority, the scope that puts the API audience into the access token) come only from configuration. Tokens are saved in the encrypted authentication cookie (HttpOnly, Secure, SameSite=Strict, host-only). No server-side session store.
- `/api/*` and `/hubs/*` (including WebSocket) are forwarded to the API with YARP and carry the access token as a bearer header; requests without a session get 401, never a redirect.
- The access token is refreshed before expiry and the rotated refresh token is written back into the cookie; concurrent requests do not revoke the session (test with parallel requests).
- Requests to `/auth/*`, `/api/*`, and `/hubs/*` without the CSRF header are rejected (test). Exceptions: `GET /auth/login` has no check, and `POST /auth/logout` and WebSocket connections are checked by `Origin` ([ADR-0016](../../architecture/decisions/0016-web-panel-bff.md), HTTP contract).
- Integration tests cover sign-in, forwarding, refresh, sign-out (end session at the provider and cookie deleted), and the CSRF check; the cookie size after sign-in is recorded in the notes.

- Architecture tests classify the host as a web project and fail when the panel or the host references a server project or `Brushka.Shared.Policy` ([ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md) Enforcement); the panel's existing `Brushka.Shared.Policy` reference is removed.
- Solution filter `web.slnf` (panel, host, their tests, and the shared projects they reference) builds on Linux ([ADR-0017](../../architecture/decisions/0017-independent-web-panel.md)).

Notes: YARP is MIT; check the license job.
- Request the scopes `openid profile email offline_access` plus the project audience scope: without `offline_access` there is no refresh token, and without `profile` the API cannot copy the parent's login (E02-F01-S08, [ADR-0024](../../architecture/decisions/0024-external-identity-provider.md)).
- Sign-out through `/auth/logout` must end the provider session; check the next authorization as in `SRV-SIG-06`.
- Verified manually on 2026-12-24 with the published host, the API, and Zitadel v4.22.0 from the dev compose, in headless Microsoft Edge 159: `/` and `/family/children` load the panel (the second shows its "Not found" page until the screen exists), and [`WEB-SIG-01` to `WEB-SIG-04`](../../operations/test-scenarios/e2e/web/sign-in.md) behave as described. For `WEB-SIG-03`, two rounds of 20 parallel requests after the renewal time all answered `200` and the cookie was rewritten.
- The session cookie takes 3439 bytes (name and value, one cookie, no extra chunks) after the sign-in and after a renewal.
- Zitadel v4.22.0 answers `invalid_request` with status 400 for a refresh token that was already used; the host treats it like `invalid_grant`.

### E09-F11-S02 Panel host container
Milestone: M1 | Status: Done | Depends on: E09-F11-S01, E01-F04-S05

Acceptance criteria:
- `deploy/docker/web.Dockerfile` builds a non-root image for `linux/amd64` and `linux/arm64` from pinned base images; the images workflow builds, scans, and (on `main`) pushes it like the API image.
- Dev compose runs `web` next to `api`; the panel works end to end through it.
- The Data Protection key ring survives container restarts and deploys; where it is stored and how it is protected is recorded in ADR-0016.
- Behind the ingress, the host sends the API the parent's address, not the ingress's: it accepts `X-Forwarded-For` only from configured trusted networks, like the API host's `Proxy` setting.
- [Local development](../../operations/server-development.md) documents the frontend loop: API from dev compose, panel host with hot reload against it, no backend build needed.

Notes:
- After the merge the owner makes `Build and scan web image` a required check in the repository settings, and after the first push checks that the package `brushka-web` is public (GitHub may [create it private](https://docs.github.com/en/packages/learn-github-packages/configuring-a-packages-access-control-and-visibility)).
- Verified manually on 2026-12-27 against the compose service `web`, in headless Chromium: [`WEB-SIG-01` to `WEB-SIG-04`](../../operations/test-scenarios/e2e/web/sign-in.md) behave as described, and the session survives `docker compose restart web` and `up --build --force-recreate web`. Without the client secret in `.env` only `web` stops, and its log names `Oidc:ClientSecret`.
- Verified manually on 2026-12-27: with a vault address that does not resolve, the host exits with a non-zero code after 14 seconds and never listens. The frontend loop works as documented.
- Not verified: the reverse proxy of a server (E01-F05); a real Key Vault is no longer needed (E01-F05-S08).

### E09-F11-S03 Stricter provider address and quieter HTTP logs in the panel host
Milestone: M1 | Status: Done | Depends on: E09-F11-S02

Two small differences between the panel host and the API, found in a comparison of the code bases (E01-F01-S14).

Acceptance criteria:
- The panel host refuses a query, a fragment, or user information in `Oidc:Authority`, as the API does for `IdentityProvider:Authority` (unit tests that fail before the change). The local and compose values stay valid.
- The panel host does not use the default `HttpClient` logging for its calls to the identity provider. No token, code, or address with a query reaches the log (test), and its own records of failures stay.

Notes:
- What the default logging wrote, measured on 2026-12-31 with every log level on: four `Information` records per call with the full address and, on `Trace`, the header names with hidden values. No token, code, or secret appeared in a sign-in and a sign-out. No provider address had a query, so its handling was not observed.
- The host's own record of a failed sign-in has no status, so a `503` could not be told from a timeout without the default logging. A logger like the server's therefore replaces it ([ADR-0016](../../architecture/decisions/0016-web-panel-bff.md), Token renewal).

### E09-F01-S01 Panel shell and sign-in
Milestone: M1 | Status: Done | Depends on: E09-F11-S01, E10-F01-S01

Acceptance criteria:
- Blazor WebAssembly app served by the panel host; sign-in and sign-out through its `/auth` endpoints; no token in browser storage or JavaScript-readable memory; API calls send the CSRF header.
- A visitor without a session sees a page with "Sign in" and "Create account"; the panel never redirects to the sign-in by itself. "Create account" opens the registration of the identity provider through `GET /auth/register` of the panel host (owner decision of 2026-12-28).
- Responsive layout usable at 360 px width; navigation: Family, Devices, Rules.
- All strings from resource files (English, Russian); language follows the browser.
- CSP without `unsafe-inline` for scripts.
- Footer shows a "Source code" link to the repository at the deployed commit SHA (AGPL section 13); the API exposes the commit SHA at `/api/v1/version`.
- `.razor` coverage of the inspection gate is checked (a planted violation in a component is reported) and the result is recorded in [ADR-0015](../../architecture/decisions/0015-code-inspection.md) (moved from E01-F04-S06).
- The panel has the folders of [ADR-0032](../../architecture/decisions/0032-web-panel-structure.md); `Pages/` and `Layout/` are gone.
- `401` and `503` are handled as in ADR-0032: only `Session` starts a sign-in, and a test shows that `503` starts none.
- Component tests with bUnit cover the shell and the messages for a failed sign-in and an incomplete sign-out.
- Architecture tests check the folder dependencies of the panel (ADR-0032) and of the host ([ADR-0016](../../architecture/decisions/0016-web-panel-bff.md), Host structure). A planted violation is reported for each, including a component used in the markup of another feature. ADR-0014 (Enforcement) and ADR-0016 are updated.
- The panel is checked by the developer agent in Chromium and WebKit at 360 px and 1440 px in both languages, and in Chrome on the owner's Android phone; the owner confirms the phone check (owner decision of 2026-12-28).

Notes (from E09-F11-S01, contract in [ADR-0016](../../architecture/decisions/0016-web-panel-bff.md)):
- Show a message for `/?signIn=failed` and for `/?signOut=incomplete` (the parent may still be signed in at the provider). On `503` show an error and do not start a sign-in.
- Sign-out is a plain HTML form post to `/auth/logout`, not a script call.
- Call `POST /api/v1/parents` after a sign-in; the host does not.
- The CSP needs the provider's origin in `form-action`, because the sign-out form is redirected there. Do not use `Referrer-Policy: no-referrer`: it would turn the `Origin` of the form post into `null`, and the host would refuse the sign-out. Verify both.
- The host already sends `Content-Security-Policy: frame-ancestors 'none'`. Extend that header with the panel's policy instead of adding a second one.
- The .NET SignalR client in the browser cannot set headers on a WebSocket; the host checks `Origin` there. Its negotiate request needs the CSRF header.

Checked on 2026-12-28, with Playwright on Windows:
- Chromium and WebKit (iPhone profile), 360 px or phone width and 1440 px, English and Russian, with scripted answers: every session state, the three sections, "Page not found", and the error bar. No sideways scrolling, no cut text, no console error from the panel. In Chromium every control is reachable with the keyboard and shows its focus.
- Chromium with the real API and Zitadel v4.22.0: [`WEB-SIG-01` to `WEB-SIG-07`](../../operations/test-scenarios/e2e/web/sign-in.md), [`WEB-SHL-04` and `WEB-SHL-05`](../../operations/test-scenarios/e2e/web/shell.md). `prompt=create` opens the registration page and ends signed in at the panel, and the sign-out form passes the policy.
- The image, on the same PC: the source link has the commit with `SOURCE_COMMIT` and leads to the repository without it, Russian texts work, and the first load took about 0.6 seconds. The welcome page also loads with the stricter policy that applies outside `Development`.
- `dotnet watch` shows a changed component within a second, without a reload.
- Chrome 155 on the owner's phone (Android 14) with the published image: creating an account, the three sections, landscape, sign-out, and sign-in work, without sideways scrolling or console errors. The first load took 4 to 5 seconds, a load with a filled cache about 3.5 seconds, both through the debugging connection over Wi-Fi. The owner confirmed the panel on the phone. How to repeat it: [check the panel on Android](../../operations/android-check.md#use-a-real-phone).
- Follow-up: measure the load time on a phone after the deployment to `preprod`.
- Follow-up: `Api` reports a successful answer without a body as "unavailable". E09-F01-S03 changes this.
- Not verified: sign-in in real Safari, until the deployment to `preprod`. WebKit may [not keep `Secure` cookies on `http://localhost`](https://bugs.webkit.org/show_bug.cgi?id=281149).

### E09-F01-S02 Apply the design to the panel
Milestone: M2 | Status: Todo | Depends on: E09-F01-S01, E09-F07-S01, E09-F06-S01, E09-F06-S02, E09-F03-S01, E07-F09-S02, E07-F09-S03

The M1 screens of the panel start with temporary styles, so that they do not wait for the designer (owner decision of 2026-12-27). This story gives them the approved design.

Acceptance criteria:
- The components in `Ui` and every M1 screen follow the approved Figma design at 360 px and 1440 px, with all listed states.
- Only theme tokens are used, no literal colors or sizes.
- Logo, browser icon, and loading screen are in place.
- The sign-in pages of the identity provider have the approved logo, colors, and font through its branding settings ([ADR-0024](../../architecture/decisions/0024-external-identity-provider.md)).
- A screen reader announces the heading of a page also when the page loads the family first, and when a form is replaced by another view. Blazor moves the focus before that heading exists, so nothing is announced today (found in E09-F07-S01).

### E09-F01-S03 Common base for the panel's screens
Milestone: M1 | Status: Done | Depends on: E09-F01-S01, E03-F02-S01

The family, devices, and rules screens can be built side by side: they share the API client, the parent's family, the addresses, and the message for an unavailable service instead of each building its own.

Acceptance criteria:
- `IApiClient` has one method, `Send`, which takes an `ApiRequest` and sends `GET`, `POST`, `PUT`, and `DELETE`, with or without a JSON body (a `GET` only without: browsers refuse one). A successful answer without a body (`204`) is a success, not "unavailable".
- An answer carries its `ETag`, and a `PUT` can send it back in `If-Match`. A `412` reaches the caller as a refusal with its status.
- The field errors of a `400` reach the caller by field name.
- A `503` with problem details keeps their extension members, so that a screen can read `remainingAttempts`. Every other `5xx`, a lost connection, and a timeout stay "unavailable" without details.
- Tests over the scripted handler cover each point above, and show that a `PUT`, `POST`, or `DELETE` is never repeated and that no body or query string is logged.
- The folder `CurrentFamily` gives every feature the parent's family: ID, name, time zone, and children. It loads the family when a screen first asks for it, shares one load between parallel callers, and loads again when a feature reports a change. Tests cover the outcomes "family", "no family yet", and "unavailable", that a failed load can be tried again, and that a lost session is passed on as such and not as "unavailable".
- The folder `Addresses` holds the address of every screen. The routes of the screens, the navigation, and the start page use it, and `PanelSections` is gone.
- `Ui` has one message for an unavailable service with its own texts (English and Russian). The page "Service not available" uses it, and its texts are gone from `ShellText`.
- The folder table in `Brushka.Web.ArchitectureTests` matches [ADR-0032](../../architecture/decisions/0032-web-panel-structure.md). Planted violations are reported for `CurrentFamily` using a feature and for `Session` using `CurrentFamily`. `.agents/rules/web.md` has the new folders and says that a screen shows nothing for a lost session.

Notes:
- Nothing changes for the parent, except the browser tab title of the page "Service not available", which is now "Brushka": the sections still show their placeholders. The first screens that use the base are E09-F07-S01 and E09-F06-S01.
- The API needs no change: `GET /api/v1/families`, then `GET /api/v1/families/{familyId}`, which includes the children. In the MVP a parent has at most one family (E03-F01-S01), but the list can hold more later, so only `CurrentFamily` picks one.
- `@page` takes only a literal. A route from a constant is written as `@attribute [Route(...)]`.
- The two users of the new answers: `PUT /api/v1/children/{childId}/policy` needs `If-Match` (E09-F03-S01), and `POST /api/v1/devices/pairings` answers `503` with `remainingAttempts` (E09-F06-S01).
- Out of scope: creating or changing a family (E09-F07-S01), live updates (E11-F01), and a choice between several families.
- Accepted limit (owner decision of 2026-12-28): a change of the family made in another browser or by the other parent is visible only after a page load. E11-F01 changes this.
- Checked on 2026-12-28 in headless Chromium with the published (trimmed) panel, the API, and Zitadel v4.22.0: creating an account sends `POST /api/v1/parents` with success, and the three sections and "Page not found" open by link and by address. "Service not available" and "Try again" were checked with a scripted `503` of `/auth/user`, not with a stopped API.
- Not verified: a JSON body sent by the published panel, because no screen sends one yet. Trimming can break JSON that is written by reflection, and unit tests do not show it. E09-F07-S01 is the first story that can check it.

### E09-F07-S01 Family setup screens
Milestone: M1 | Status: Done | Depends on: E09-F01-S01, E09-F01-S03, E03-F02-S01, E01-F03-S10

Acceptance criteria:
- A parent without a family is guided to create one (name, time zone preselected from the browser).
- Children list with add, rename, remove (with confirmation).
- The panel reads and writes JSON through a source-generated `JsonSerializerContext`, as the server does, and a type missing from it fails the build. The JSON is the same as before. A request with a JSON body and its answer are checked in the published (trimmed) panel.

Notes: the JSON criterion comes from E01-F01-S14 (owner decision of 2026-12-29), because this story sends the first JSON bodies.

Owner decisions of 2026-12-31:
- No avatar choice yet: every child has the same placeholder picture. The keys are stored in the database, and keys invented now may not fit the designer's drawings. The choice is E09-F07-S02. Renaming a child keeps a stored key.
- After creating the family the parent sees its page with one main button, "Add a child". With the first child and no device, a hint names the next step. No wizard.
- Adding and changing a child have pages of their own, so that "Back" on a phone closes the form and not the section. Removing is a step of the child's page.
- The panel's texts say "device" and name no platform, because Brushka will support more of them.
- Names of families and children are not unique, and the panel never says that a name is taken.

Behavior worth knowing:
- After a lost answer the parent repeats by hand. Only adding can create a duplicate, so that message says that the child may already be in the list.
- Messages of the API's own validation are English in both languages. The panel checks names first, so a parent rarely sees them.

Checked on 2026-12-31, with Playwright on Windows:
- The published (trimmed) panel with the real API and Zitadel v4.22.0, in Chromium: creating a family, adding, renaming, and removing a child send the expected JSON and succeed. The browser's zones `Asia/Tokyo` and `Europe/Kiev` were selected, and the API accepted both; .NET's own list in the browser lacks `Europe/Kiev`.
- Chromium at 360 px and 1440 px, English and Russian, with scripted answers: every state of the screens, with names of 60 and 40 wide letters. No sideways scrolling and no cut text. The flow works with the keyboard only.
- Chrome 149 on the Android emulator: the three forms in portrait and landscape with the open keyboard. The focused field is visible, and the submit button can be reached by scrolling.
- The text for an unconfirmed email was checked with a scripted `403`, because the provider asks for the emailed code before it finishes a sign-in.
- A type that is missing in `PanelJsonContext` fails the build (`CS1061`), shown with a planted type.
- Known limit: when the parent leaves a form during a running save, the page of the family shows the state from before the save until it is opened again. Live updates (E11-F01) remove this.

### E09-F07-S02 Avatars of children
Milestone: M2 | Status: Todo | Depends on: E09-F07-S01, E07-F09-S02

Acceptance criteria:
- The designer's set of avatars (about 12) is in the panel, with licenses that [ADR-0011](../../architecture/decisions/0011-license-agpl.md) allows.
- A parent chooses an avatar when adding and when changing a child.
- A child without an avatar, or with a key that the panel does not know, has the placeholder picture.
- The keys are fixed and listed in one place, because they are stored in the database.
- The e2e scenarios cover the choice.

### E09-F06-S01 Add a device
Milestone: M1 | Status: Done | Depends on: E09-F01-S01, E09-F01-S03, E04-F01-S02, E09-F07-S01

Acceptance criteria:
- "Add a device" page: short install instructions, user code entry (accepts lowercase and spaces), device name; success shows the new device.
- The verification URL shown on the PC opens this page directly with the code prefilled.
- Before confirming, the page asks the parent to check that the PC is in front of them and that it shows the same code, also when the code came prefilled. It warns not to confirm a code that someone else sent ([RFC 8628, section 5.4](https://www.rfc-editor.org/rfc/rfc8628#section-5.4)).

Notes:
- The install instructions show a short address that a parent can type on the child's device, because the panel is usually open on a phone (E12-F05).

Notes (from E04-F01-S02):
- Preview is its own step: after the code is entered, call `POST /api/v1/devices/pairings/preview` and show the start time, OS version, and client version before asking for the name. Only the start time is reliable; the PC chooses the other two. Show them as unverified.
- Never retry a confirmation automatically: each `503` uses one of 3 attempts, so a short provider outage would use them all. Show `remainingAttempts` and let the parent retry by hand; at 0 the PC shows a new code.
- Apply the device name rules (no control, format, or separator characters) in the form before sending.
- The API has no per-network limit for preview and confirm because it sees the panel host's address. Once the panel host forwards the client address through a trusted proxy, bring the per-network limit back (see E01-F05).

Notes (from E09-F07-S01):
- The page needs the family like the Family screens do. Do not copy `FamilyLoader` or `ReplaceWithFamily` from `Features/Family`: move both to `CurrentFamily`, and let `CurrentFamily` use `Ui` and `Addresses` in the folder table of [ADR-0032](../../architecture/decisions/0032-web-panel-structure.md) and in its architecture test.

Owner decisions of 2026-12-31:
- The install instructions and the code field are on one page, so a parent who has installed Brushka enters the code at once.
- Visible placeholders stand for what does not exist yet: the download link (E12-F05), and the choice of the child and the list of devices (E09-F06-S02).
- The PC shows a QR code (E07-F07-S01) with the link `<panel>/devices/add?code=XXXX-XXXX`. The panel has no scanner, because the camera of the phone does the same. The code is in the query, because it survives the sign-in there. The panel removes it from the address after reading it.
- One screen with steps that leave an entry in the history of the browser, so "Back" on a phone returns to the code.
- The example of a name is "Potato PC", in Russian "Кабачковый ПК". It is a joke to adapt to each language, not to translate.
- Accepted risk: a copied pairing window ([security and privacy](../../architecture/security-and-privacy.md), section 4).

Behavior that is easy to miss:
- The API keeps the name of the first confirmation and ignores a later one. After an unfinished confirmation the name can therefore not be changed, and the same code returns to that step without a new preview.
- A `429` or an unconfirmed email is refused before the API stores the name. On the first confirmation of a code the name field therefore stays.
- The check shows only the start time, without an age, when the clock of the phone is behind or the age would be over 20 minutes.
- A reload on a later step shows the code step. The next "Back" can stay on it once, because the history already has a marked entry.
- When the family cannot be loaded again after a `404`, the message for an unavailable service replaces the step. "Try again" brings the step back with its input.

Checked on 2026-12-31, with Playwright on Windows:
- The published (trimmed) panel with the real API and Zitadel, in Chromium: a PC connected from its link with a sign-in in between, and by typing the code in small letters; a well-formed code that no PC has. Markup in a device name is shown as text.
- "Back", "Forward", and reload on every step, the returns of the screen to the code step, and "Back" and leaving the page during a running confirmation, with scripted answers. A defect was found and fixed: Blazor does not know the state of the history entry after a reload, so "Back" stayed on the check.
- Chromium at 360 px and 1440 px, English and Russian, with scripted answers: every failure, and a name of 60 wide letters without spaces. No sideways scrolling and no cut text. The flow works with the keyboard only.
- Chrome 149 on the Android 17 emulator with the real API: the code and name steps in portrait and landscape with the open keyboard. The focused field is visible, and the submit button can be reached by scrolling. The "Back" button of Android returns from the check and from the last step to the code.

### E09-F06-S02 Device list and account mapping
Milestone: M1 | Status: Done | Depends on: E09-F06-S01, E04-F02-S01, E04-F03-S01

Acceptance criteria:
- Device list with name and last sync time. The device page shows the accounts of each child, lets the parent add and remove them, and lists the others as "Not managed".
- `GET /api/v1/devices/{deviceId}` returns one device of the parent's family (cross-family test).
- Accounts with admin rights show an "admin" badge (full warning flow is M2).

Notes: use `GET /api/v1/families/{familyId}/devices`, `GET /api/v1/devices/{deviceId}/accounts`, and `PUT /api/v1/devices/{deviceId}/accounts/{accountId}` (E04-F02-S01). `childId: null` unmaps, and the property is required. Show a placeholder when `displayName` is `null`. The last sync time is `lastSyncAt` of the device list; null means that the PC has never synced (E04-F03-S01).

Owner decisions of 2027-01-01:
- The device page is grouped by child, not by account. With 10 accounts of which one is a child's, ten selectors in a row hide the one that matters.
- "Not managed" is the state of every account until a parent links a child. Nobody has to choose it.
- Linking saves at once. Taking an account from a child asks for a confirmation, so that a slip of the finger never lifts a limit.
- There is no "change the child" step. The parent removes the account from the first child and adds it to the second.
- The confirmation mentions the limit only when it is the child's last account on this device, because only then it is reset.
- The last step of adding a device leads to the page of that device, because no limit applies before an account is linked.
- The API got `GET /api/v1/devices/{deviceId}` for the name and the last contact, instead of searching the list of the family.
- The web scenarios `WEB-DEV-07` to `10` are written here and automated in E15-F03-S02, because that story builds the family and the simulated PC for the web tests.

Accepted limits:
- Two parents who link the same free account at the same time: the later one wins, and the first child's limit for this device is reset when it was the child's last account. The API has no version for a mapping.
- The sentence about the limit looks at the accounts that the parent sees. The server also counts an account that left the device but is still linked ([ADR-0027](../../architecture/decisions/0027-device-and-shared-daily-limits.md)), so in that rare case the limit stays although the text says that it is reset.

Known limit, found in the code review: the page reads the accounts when it opens and after a change, not when a question opens. If the other parent gives an account to another child meanwhile, a page that was opened before still shows the old child, and "Remove" there takes the account from the new one. Live updates (E11-F01) make this rare.

Checked on 2027-01-01, with Playwright on Windows:
- The published (trimmed) panel with the real API and Zitadel, in Chromium, with a simulated PC: adding a device up to its page, "Check again" after the PC reported its accounts, linking, and removing the last account, which reset the limit for the device. Markup in a device name is shown as text, and the device and account names are in no log.
- Changes made elsewhere while the page was open: a removed child leads to "The data has changed", and a child that was added and linked elsewhere appears with its account. A second session of the same parent stood for the other parent.
- Chromium at 360 px and 1440 px, English and Russian, with scripted answers: every state, 10 accounts, and names of 60 wide letters without spaces. No sideways scrolling and no cut text. The flow works with the keyboard only.

### E09-F06-S03 Spike: where Brushka suggests playful names
Milestone: M2 | Priority: Could | Status: Todo | Depends on: E09-F06-S01

Acceptance criteria:
- A list of the places in the project where a suggested name helps, device names first, each with a yes or no of the owner.
- A decision where the generator lives, and how names are adapted to each language instead of translated.
- Rules for the words: friendly to children, no personal data, no brands.
- The follow-up stories are written or corrected, E09-F06-S04 included.

### E09-F06-S04 Suggest playful names for a new device
Milestone: M2 | Priority: Could | Status: Todo | Depends on: E09-F06-S03

Acceptance criteria:
- The name step suggests a random playful name. The parent can take it, change it, or ask for another one.
- A name that a device of the family already has is not suggested (test).
- Every language of the panel has names of its own, adapted and not translated.
- Every name that can be suggested passes the name rules (test).

### E09-F03-S01 Daily limit editor
Milestone: M1 | Status: Done | Depends on: E09-F07-S01, E05-F02-S01, E05-F02-S02, E04-F03-S01, E09-F06-S02

Acceptance criteria:
- For each device of a child: a limit per weekday (hours and minutes, or no limit), several days at once with "Select all days", save with validation messages.
- Today's usage and time left of each device as returned by the child status endpoint, with the last contact; the panel computes nothing itself ([ADR-0017](../../architecture/decisions/0017-independent-web-panel.md)).
- A change made elsewhere in the meantime is never overwritten silently, and the parent's input stays.

Notes: `PUT /api/v1/children/{id}/policy` needs the `ETag` of the last read in `If-Match` (E05-F02-S01). The numbers of the child status are from the last contact of each device (E04-F03-S01). "No limit today" comes from `isUnlimited`, and today is the `localDate` of the status, not the date of the browser.

Owner decisions of 2027-01-01:
- Only limits per device. The shared limit is E09-F03-S02, because until E05-F04 each PC counts only its own time, so a shared limit would not do what its name says.
- Devices can have different limits. A switch at the top chooses the device, so one device is shown at a time.
- The week is a list of days, because most visits are a look and not a change. A press on a day opens a form with an address of its own, so "Back" on a phone closes it. "Save" applies at once.
- The schedule of allowed hours is E09-F03-S03, with its rules in E05-F03.
- An only child opens at once, without the list of children. After a save the page says that the device applies the limit when it is in contact. After a conflict the input stays. 0 minutes show a hint that the device cannot be used on this day. The limits can be changed also when today's numbers cannot be loaded.
- The web scenarios [`WEB-RUL-01` to `04`](../../operations/test-scenarios/e2e/web/rules.md) are written here and automated in E15-F03-S02, because that story builds the family and the simulated PC for the web tests.
- Changes between summer and winter time need no work here: the family's day already respects them ([ADR-0028](../../architecture/decisions/0028-nodatime-time-zone-rules.md)), and the panel takes the day from the server.

Behavior that is easy to miss:
- Every save sends the whole policy as it was read, with the shared limit and the other devices unchanged.
- When a save answers `412` and the policy read again already has the chosen values, it counts as saved: the answer of an earlier save was lost.

Accepted limits:
- The numbers do not change while the page is open, until E11-F01.
- A `412` also comes when a device was linked or unlinked, so the message does not name the other parent.
- A shared limit that was set through the API lowers the time left, and the panel does not explain it until E09-F03-S02.
- After a reload of the form, closing it can leave two equal pages in the history once, because Blazor does not know the state of the entry after a reload.

Checked on 2027-01-02, with Playwright on Windows:
- The published (trimmed) panel with the real API and Zitadel, in Chromium, with a simulated PC: a limit set for all days, changed for one day, and lifted for another; the time used and left after the PC uploaded its usage. In a conflict the input stayed, and both changes were there after the second save. A second session of the same parent stood for the other parent.
- Chromium at 360 px and 1440 px, English and Russian, with scripted answers: every state, five devices, and names of 60 wide letters without spaces. No sideways scrolling and no cut text. The flow works with the keyboard only, and after a switch of the device the focus stays on the switch.
- Chrome on the Android emulator with the real API: the form in portrait and landscape with the open keyboard. The focused field is visible, and "Save" is visible or can be reached by scrolling. The "Back" button of Android closes the form, and after a save it leaves the limits at once.
- On the last code commit before the merge, a debug build in Chromium at 360 px with the real API, Zitadel, and two simulated PCs: `WEB-RUL-01` to `04` by hand. The input stayed when the API was stopped before a save, and "Try again" saved it after the restart. A save whose answer was lost counted as saved. A device unlinked while the form was open, a lost session, and a parent of another family were handled as designed. "Today" followed the family's day when the browser had another date. No defects found.

### E09-F03-S02 Shared limit in the limit editor
Milestone: M2 | Status: Todo | Depends on: E09-F03-S01, E05-F04

Acceptance criteria:
- A parent sets a limit per weekday for all devices of the child together.
- The page explains that the smaller of the two remainders counts.
- A shared limit that was set through the API becomes visible.

### E09-F03-S03 Schedule of allowed hours
Milestone: M2 | Status: Todo | Depends on: E09-F03-S01, E05-F03

Acceptance criteria:
- The form of a day gets one or more time ranges, which can be added and removed.
- Overlapping ranges are merged, and the page says so.
- The list of days shows the ranges.
- Usable at 360 px.
