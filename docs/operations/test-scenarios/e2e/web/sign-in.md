# Sign-in through the panel host (web)

A parent signs in at the identity provider through the panel host and uses the API without the browser's scripts seeing a token ([ADR-0016](../../../../architecture/decisions/0016-web-panel-bff.md)). Source story: [E09-F11-S01](../../../../backlog/epics/E09-web-panel.md). Format: [catalog README](../README.md). Setup: the dev compose, the bootstrap, the API, and the panel host ([local development](../../../server-development.md#run-the-panel-host)).

Send the requests below from the browser's developer console on a page of the panel, for example `await fetch('/auth/user', { headers: { 'X-CSRF': '1' } })`.

Each scenario uses a verified parent with the first name `E2E`. Wait at least 10 seconds between two password steps from the same machine: the proxy in front of the provider allows one per 10 seconds per client IP.

### WEB-SIG-01 Sign in and call the API through the host

Status: Automated: WEB_SIG_01_GetUser_Returns401_WhenSignedOut, WEB_SIG_01_OpenSection_ShowsWelcomePage_WhenSignedOut, WEB_SIG_01_SignIn_ReturnsToSection_WhenPasswordIsCorrect
Source: E09-F11-S01, E09-F01-S01

Preconditions:
- The browser has no session at the panel or the provider.

Steps:
- When the browser requests `GET /auth/user` with the header `X-CSRF: 1`
- Then the answer is `401`
- When the browser opens `/devices`
- Then the panel shows the welcome page, and the address is still `/devices`
- When the parent presses "Sign in" and signs in with email and password
- Then the browser is at `/devices` of the panel, which shows the Devices section and the name `E2E`
- And `GET /auth/user` with the header answers `200` with exactly `{"name":"E2E"}`
- And `POST /api/v1/parents` with the header answers with a success status
- And `document.cookie`, the local storage, and the session storage hold no token

Observation: the browser's address, the answers, and the browser's cookie list: every cookie whose name starts with `__Host-Http-brushka` is HttpOnly, Secure, and SameSite=Strict, and expires in 14 days.

### WEB-SIG-02 The session survives a browser restart

Status: Automated: WEB_SIG_02_OpenPanel_KeepsSession_WhenBrowserRestarted
Source: E09-F11-S01

Preconditions:
- The parent is signed in (`WEB-SIG-01`).

Steps:
- When the browser is closed completely and started again with the same profile
- And it opens the panel
- Then `GET /auth/user` with the header answers `200` without a new sign-in

Observation: the answer.

### WEB-SIG-03 Parallel requests around a renewal keep the session

Status: Automated: WEB_SIG_03_SendTogether_KeepsSession_WhenRenewalIsDue
Source: E09-F11-S01

Preconditions:
- The parent signed in more than 10 minutes ago, so the access token (15 minutes) has less than 5 minutes left, and sent no request in the last 5 minutes.

Steps:
- When the browser sends 20 requests at the same time, half to `/auth/user` and half to `/api/v1/parents`
- Then every answer has a success status
- When the browser sends the same 20 requests again
- Then every answer has a success status
- And the session cookie has a new value and expires in 14 days

Observation: the answers and the browser's cookie list. The panel host's log shows one request to the provider's token endpoint for the renewal.

### WEB-SIG-04 After sign-out the next sign-in asks for the password

Status: Automated: WEB_SIG_04_SignOut_EndsSession_WhenSignedIn, WEB_SIG_04_SignIn_AsksForPassword_WhenParentSignedOut
Source: E09-F11-S01

Preconditions:
- The parent is signed in (`WEB-SIG-01`).
- The browser was not restarted after the sign-in: the provider keeps its account list in a cookie that ends with the browser session, and without it the username page appears instead of the list.

Steps:
- When the parent presses "Sign out"
- Then the browser ends at `/` of the panel and shows the welcome page without a message
- And it has no cookie whose name starts with `__Host-Http-brushka`
- And `GET /auth/user` with the header answers `401`
- When the parent presses "Sign in"
- Then the provider shows its account list instead of returning to the panel
- And choosing the account opens the password page, as in `SRV-SIG-06`

Observation: the browser's address, cookie list, and the provider's pages.

### WEB-SIG-05 Create an account

Status: Automated: WEB_SIG_05_CreateAccount_ReturnsToSection_WhenCodeIsEntered
Source: E09-F01-S01

Preconditions:
- The browser has no session at the panel or the provider.
- The email address has no account.

Steps:
- When the browser opens `/rules` and the parent presses "Create account"
- Then the provider shows its registration page
- When the parent registers with the first name `E2E` and a password, and enters the emailed code
- Then the browser is at `/rules` of the panel, which shows the Rules section and the name `E2E`

Observation: the browser's address and page. The code comes from the mail catcher.

### WEB-SIG-06 A sign-in that does not finish

Status: Automated: WEB_SIG_06_GoBack_ShowsWelcomePage_WhenSignInIsLeft, WEB_SIG_06_OpenRefusedSignIn_ShowsMessage_WhenProviderRefuses, WEB_SIG_06_SignIn_OpensFamily_WhenEarlierSignInFailed
Source: E09-F01-S01

Preconditions:
- The browser has no session at the panel or the provider.

Steps:
- When the browser opens `/`, the parent presses "Sign in", and goes back with the browser's back button on the provider's page
- Then the panel shows the welcome page without a message
- When the provider sends the browser back without a sign-in (open `/signin-oidc?error=access_denied`)
- Then the browser is at `/?signIn=failed`, and the welcome page says that the sign-in did not work
- When the parent presses "Sign in" and signs in
- Then the browser is at `/family`, and the message is gone

Observation: the browser's address and page.

### WEB-SIG-07 The session ends while the panel is open

Status: Automated: WEB_SIG_07_OpenSection_ShowsWelcomePage_WhenSessionIsLost, WEB_SIG_07_SignIn_ReturnsToSection_WhenSessionWasLost
Source: E09-F01-S01, E09-F07-S01, E09-F03-S01

Preconditions:
- The parent is signed in (`WEB-SIG-01`).

Steps:
- Given the panel is loaded at the unknown address `/no-such-page`
- When the cookies whose name starts with `__Host-Http-brushka` are deleted, and the parent opens the section Family
- Then the panel shows the welcome page with the message that the session has ended
- And the address is `/family`, and the browser did not go to the provider
- When the parent presses "Sign in" and signs in again
- Then the browser is at `/family`, which shows the family or the form to create one

Observation: the browser's address and page. Load the panel at an unknown address: "Page not found" has the navigation, but every section loads the family, which the panel then keeps, so opening Family would send no request.
