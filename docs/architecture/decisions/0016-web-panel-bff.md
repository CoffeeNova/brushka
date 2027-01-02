# ADR-0016: Backend for frontend for the web panel

Status: Accepted

## Context

The E02-F05-S01 spike ([ADR-0008](0008-identity-openiddict.md)) showed that the framework's Blazor WebAssembly OIDC library keeps the refresh token in `sessionStorage`, where any script running in the page can read it. [Security and privacy](../security-and-privacy.md) section 4 requires that the browser never exposes the refresh token to scripts. A stolen parent refresh token gives full control over the family's children and devices for up to 14 days.

The owner wants a stateless backend and the freedom to replace the web UI later, and wants the frontend developed separately from the backend.

## Decision

- The web panel is its own application: the Blazor WebAssembly SPA plus a small ASP.NET Core **panel host** (`Brushka.Web.Host`) that serves the SPA files and acts as a backend for frontend (BFF). The panel host is not part of the API process and runs in its own container (`web`).
- The panel host signs parents in as an OAuth client of the identity provider (`web-panel`, confidential client, authorization code with PKCE, [ADR-0024](0024-external-identity-provider.md)) through the ASP.NET Core `OpenIdConnect` and `Cookie` handlers.
- Tokens never reach the browser's scripts. The panel host keeps the access, refresh, and ID token inside its own authentication cookie, encrypted with ASP.NET Core Data Protection: HttpOnly, Secure, SameSite=Strict, host-only. No server-side session store: the cookie is the only copy of a session; instances share only the Data Protection keys.
- The SPA calls `/api/*` and `/hubs/*` on its own origin. The panel host forwards them to the API with YARP (MIT) and adds the access token as a bearer header. The API stays a pure resource server: it validates bearer tokens and knows nothing about cookies or the panel.
- The host's [HTTP contract](#http-contract) does not depend on the UI stack. Blazor knowledge stays in one place of the host, the folder `PanelFiles`, and any UI that speaks HTTP can replace the panel.
- Libraries: only ASP.NET Core, YARP (MIT), and for the [session keys](#session-keys) the Azure SDK packages `Azure.Security.KeyVault.Secrets` and `Azure.Identity` (MIT). Commercial BFF libraries are not used unless their license passes [ADR-0011](0011-license-agpl.md).
- Other clients are not affected: the Windows service authenticates at the identity provider with its own key pair, and a future mobile app uses authorization code with PKCE directly against the identity provider with the platform's secure storage.

The sections below were decided with the owner on 2026-12-23 (E09-F11-S01).

## HTTP contract

| Request | CSRF check | Answers |
|---|---|---|
| `GET /auth/login?returnUrl=<local path>` | none | `302` to the provider. After sign-in `302` to `returnUrl`; a missing or non-local value becomes `/`. Any failure (provider unreachable, refused, cancelled, broken state) ends at `/?signIn=failed` |
| `GET /auth/register?returnUrl=<local path>` | none | Like `/auth/login`, but the provider shows its registration page (`prompt=create`) |
| `GET /auth/user` | header | `200 { "name": "Anna" }`, `name` is `null` when the provider sends none; `401` without a session |
| `POST /auth/logout` (form post) | `Origin` | `302` to the provider's end-session address, which returns to `/`. Without a session: `302` to `/`. Provider unreachable: `302` to `/?signOut=incomplete` |
| `/api/{**}`, `/hubs/{**}` | header; `Origin` for WebSocket | The API's answer; `401` without a session; `502` when the API is unreachable |
| other `/auth/{**}` | header | `404`, never the panel's page |
| `GET /health/live` | none | `200` while the process answers |
| `GET /health/ready` | none | `200` when a test value can be encrypted with the session keys, otherwise `503` |
| anything else | none | A panel file, or the panel's `index.html` for a path without a file extension |

- The CSRF header is `X-CSRF: 1`. `Origin` must equal the configured panel origin (`Panel:Origin`) exactly; a missing `Origin` fails. A failed check answers `403` before authentication, so it never triggers a token renewal.
- `503` on `/auth/user`, `/api`, and `/hubs`: the access token has expired and the provider cannot be reached. The panel shows an error and does not start a sign-in.
- `401` and `503` are never redirects. Error bodies are problem details without internals.
- `/auth/*` answers carry `Cache-Control: no-store`.
- The health endpoints need no session and return only the status word. The API and the provider are not part of `/health/ready`: their outage must not take the panel's own error page away.
- Every endpoint of the host declares its CSRF check. A request that reaches an endpoint without a declaration answers `403`, and a test fails for such an endpoint.
- Every answer carries `X-Content-Type-Options: nosniff` and the [Content Security Policy](#content-security-policy). HTTPS answers outside loopback also carry `Strict-Transport-Security`.

Why some requests do not use the header:

- `GET /auth/login` and `GET /auth/register` are browser navigations, which cannot send a header. Another site can only start a sign-in, not plant its own session.
- The [browser's WebSocket API](https://developer.mozilla.org/en-US/docs/Web/API/WebSocket/WebSocket) cannot send custom headers, but the browser always sends `Origin`.
- Sign-out is a plain form post, because its redirect address contains the ID token (`id_token_hint`), and no token may reach scripts. The browser follows the redirect itself. A call that returns the address would expose the ID token.

Redirect addresses are built from `Panel:Origin`, never from the `Host` header.

### Content Security Policy

```
default-src 'self'; script-src 'self' 'wasm-unsafe-eval'; style-src 'self'; img-src 'self'; connect-src 'self'; form-action 'self' <origin of Oidc:Authority>; base-uri 'self'; object-src 'none'; frame-ancestors 'none'
```

- [`wasm-unsafe-eval`](https://learn.microsoft.com/en-us/aspnet/core/blazor/security/content-security-policy?view=aspnetcore-11.0) is required by Blazor WebAssembly. It does not allow JavaScript `eval`.
- `form-action` names the provider, because the sign-out form is redirected there.
- In `Development` only, `connect-src` also allows `http://localhost:*` and `ws://localhost:*` for `dotnet watch`.
- There is no `Referrer-Policy` header. The browser's default sends only the origin to other sites, and `no-referrer` would turn the `Origin` of the sign-out form into `null`, which the host refuses.

## Session

- Cookie `__Host-Http-brushka` (long ones are split by ASP.NET Core, the parts get a suffix), `Path=/`, no `Domain`, persistent for 14 days. A cookie that ends with the browser would protect little: the provider keeps its own session, so a new sign-in may not ask for a password.
- It holds the parent's subject, first name, a random session ID created at sign-in, and the three tokens with their expiry. Everything else the provider sends is dropped before the cookie is written.
- Scopes: `openid profile email offline_access` plus the configured audience scope (`Oidc:AudienceScope`). `offline_access` brings the refresh token; a sign-in without one fails, because the session would end after 15 minutes. `email` is for the API, which reads it from userinfo with the same access token.
- The provider ends a session after a limit of its own, also with daily use: by default 90 days after the sign-in in Zitadel v4.22.0 (`RefreshTokenExpiration`, [2160 hours](https://github.com/zitadel/zitadel/blob/v4.22.0/cmd/defaults.yaml)). The owner keeps it (2026-12-28): a sign-in every three months is acceptable, and a stolen session cannot live forever. That a renewal does not extend this limit was not tested.
- ASP.NET Core sliding expiration is off: it would rewrite the cookie from a late request and put an old refresh token over the new one. A token renewal restarts the 14 days instead.
- There is no default authentication scheme. Only endpoints with the session policy read the cookie, so a request for a file never starts a renewal.

### Token renewal

The host renews tokens, not the panel: this is the usual BFF design ([OAuth 2.0 for Browser-Based Applications](https://datatracker.ietf.org/doc/html/draft-ietf-oauth-browser-based-apps), section 6.1.2.2), and a new UI stack then needs no token code.

- A renewal starts when the access token has 5 minutes or less left. All parallel requests with the same refresh token share one renewal, because the provider accepts a refresh token once. It has its own 10 second timeout, which also covers loading new signing keys, and does not end with the request that started it.
- The result is remembered in memory by the hash of the used refresh token, until the new access token expires. A late request with an old cookie therefore still reaches the newest tokens. A request waits for at most one renewal.
- A failed renewal never deletes the cookie. The request goes on while the old access token is valid. After that it gets `401` when the provider refused, `503` when it could not be reached.

| Provider's answer | Meaning | Remembered |
|---|---|---|
| `200` with valid tokens, including a new refresh token | renewed, cookie rewritten | until the new access token expires |
| `400` with `invalid_grant` or `invalid_request` | refused | 15 minutes |
| `200` whose ID token is invalid or names another parent | refused, logged as Warning | 15 minutes |
| timeout, connection error, `5xx`, `429`, unreadable body | unavailable | 10 seconds |
| `200` without a new refresh token (the host requires a provider that rotates them) | unavailable, logged as Error | 10 seconds |
| other errors, for example `invalid_client` | unavailable, logged as Error | 10 seconds |

The provider may sign a renewed ID token with a key that the cached discovery document does not have yet. The host then loads the document again and validates once more before it refuses, because the used refresh token cannot be sent again. When the new keys cannot be read or do not arrive within the time limit, the renewal is refused.

The host calls the provider's token and revocation endpoints with its own named `HttpClient`, outside the `ApiClient` of [ADR-0025](0025-outbound-http-api-client.md), because the host references no server project. These calls are never retried: a repeated renewal would send a refresh token that the provider may already have replaced.

All calls of this client (discovery and keys, token, userinfo, revocation) are logged as [ADR-0025](0025-outbound-http-api-client.md) does it on the server, instead of the default `HttpClient` logging: method, host, path, status, and duration, a failure as Warning, never a query, header, or body. The path takes the place of the operation name, because the provider's paths are fixed and hold no identifiers. For the same reason the logger has no limit in `WebHostBootstrap`: a limit would remove the records it exists for. A failed sign-in, renewal, or revocation call therefore has two records: this one, with the status when the provider answered, and the host's own one with the meaning.

### Sign-out

1. The session ID is marked as ended for 15 minutes, the longest life of an access token. Requests of that session get `401`. The mark is checked again when an answer starts, so a request that was forwarded before the sign-out does not write its renewed cookie. Neither a copied cookie nor a running request brings the session back.
2. The newest refresh token is revoked at the provider (5 second timeout). A failure is logged and does not stop the sign-out.
3. The cookie is deleted, and the browser goes to the provider's end-session address. When the host cannot load the provider's discovery document, it goes to `/?signOut=incomplete`: the provider's session may still be alive, and the panel can say so.

### Accepted limits

- The browser closes, or the host restarts, after the provider rotated the refresh token and before the browser stored the new cookie: the parent signs in again. Remembering renewals for days would hold tokens in memory to cover a rare case.
- The mark of an ended session is lost on a host restart and unknown to other instances, and a failed revocation leaves the refresh token valid. Both are residual risks in [security and privacy](../security-and-privacy.md) section 4.
- The host keeps the discovery document once it is loaded. When the provider fails after that, `/auth/login` and `/auth/logout` still redirect the browser to it, and the browser shows its own error instead of `/?signIn=failed` or `/?signOut=incomplete`. A sign-out has already ended the session at the host by then.
- With more than one instance, two instances can renew the same token at once, and the loser is refused. The MVP runs one instance.
- The session is checked when a request starts, so a WebSocket that was opened before the sign-out stays open until one side closes it, also after its access token expired. The API has no hub yet. The work that adds the first hub (E11-F01) must end such connections.
- A sign-in while a session exists replaces the cookie without ending the old session: its refresh token is not revoked, and a request of the old session that renewed during the sign-in can write the old cookie over the new one. The panel starts a sign-in only without a session, and ending the old session in `/auth/login` would sign the parent out when the new sign-in is cancelled.

## Session keys

Decided with the owner on 2026-12-27 (E09-F11-S02).

The session cookie is encrypted with the key ring of ASP.NET Core Data Protection. The framework rotates the keys itself: a key lives 90 days, its successor is created at least two days before it expires, and old keys stay readable. Nobody rotates keys by hand.

- In Azure the keys are versions of one Key Vault secret, `panel-session-keys`: the value is the XML of one key, the content type `application/xml`. Reading takes every enabled version. The host never changes or deletes a version; about four are added per year. Key Vault encrypts the values at rest, so the framework's warning "No XML encryptor configured" with every new key is expected.
- The host reads the vault with a user-assigned managed identity (`SessionKeys:VaultUri`, `SessionKeys:ManagedIdentityClientId`). Without these settings the framework's default storage applies (the user profile, in the dev compose a Docker volume). That is allowed only in `Development`; elsewhere the host does not start.
- The application name of Data Protection is fixed (`Brushka.Web.Host`). The default is the content root path, so moving the files in the image would sign everybody out.

This is the owner's exception to two rules: Azure-specific items only in `deploy/azure/` ([ADR-0018](0018-azure-container-apps-shared-vm-postgresql.md)) and no cloud-proprietary service in application code ([overview](../overview.md) section 2). The keys are created at run time, so they cannot arrive as environment variables like other secrets, and every other storage in Azure needs one more resource and a second access path. Azure types stay in the folder `SessionKeys` and its registration in `Bootstrap`; another cloud needs another `IXmlRepository`.

### When Key Vault is unavailable

ASP.NET Core hides these failures: it starts without keys, and it reads a cookie that it cannot decrypt as "no session". A signed-in parent would look signed out. Therefore:

- Only "the secret does not exist" means "no keys". Every other failure of the vault is an error, because the framework would otherwise create a new key and sign everybody out.
- At the start the host encrypts a test value before it accepts requests. When that fails, it logs the error and exits with a non-zero code. The platform starts it again, and in a deploy the old revision keeps serving.
- A running host works from memory and reads the keys again about once a day. When that fails, the framework keeps the old keys but throws in one request. The host therefore tries to decrypt a session cookie twice. An invalid cookie fails twice and answers `401`. Encryption is not repeated: when the failing request writes a cookie (a sign-in or a token renewal), that one request fails.

Accepted limit: in the first 2 minutes after a start, a cookie with an unknown key ID makes the framework read Key Vault again, so invented cookies can cause such reads in that time.

Rejected: Blob storage with a Key Vault key, and an Azure Files volume with a certificate (both need a storage account, the second also a certificate to rotate); a community package for Key Vault (hardly used, for security-critical code); one secret per key (listing them needs access to the names of all secrets in the vault).

### Update 2027-01-02: session keys without Key Vault

The servers of [ADR-0035](0035-docker-compose-servers.md) have no Key Vault and no managed identity. E01-F05-S08 replaces the storage, and until it is done the code works as described above.

- The keys are files in a volume that only the container `web` mounts. The setting `SessionKeys:Directory` names the folder and is required outside `Development`.
- The rules stay: the host checks at the start that it can encrypt, a failed read is an error and never "no keys", and the framework rotates the keys.
- The volume is not in the backups. After the loss of a server every parent signs in again.
- The Azure SDK packages and the exception to the rule against cloud-proprietary services go away.
- Rejected: a Key Vault used from Hetzner. It needs a long-lived Azure secret on the server and a second provider for the panel to start.

## Host structure

One project with a folder per capability, not the layer projects of [ADR-0014](0014-clean-architecture-modules.md): the host has no domain, and every part of it adapts a framework or the provider.

| Folder | Contents | Uses |
|---|---|---|
| `Bootstrap` | Registration and the request pipeline | every folder |
| `SignIn` | `/auth` endpoints and sign-in events | `Sessions`, `Provider`, `Csrf`, `Configuration` |
| `Forwarding` | `/api` and `/hubs` | `Sessions`, `Csrf`, `Configuration`, `ErrorHandling` |
| `PanelFiles` | The panel's files and the Content Security Policy | `Csrf`, `Configuration` |
| `Sessions` | The cookie session and when its tokens are renewed | `Provider`, `ErrorHandling` |
| `Provider` | Calls to the identity provider and their answers | `Configuration` |
| `SessionKeys` | Storage of the session keys, the checks that they are usable, and the second decryption attempt | `Configuration` |
| `Csrf` | The CSRF check | `Configuration`, `ErrorHandling` |
| `Configuration`, `ErrorHandling` | Options, scheme names, problem details | nothing |

Dependencies go only in the direction of the table, never in a circle. The tests in `src/tests/fitness/Brushka.Web.ArchitectureTests` check it, and a folder that is not in the table fails them.

What the host and the panel must both know (the paths under `/auth`, the answer of `/auth/user`, the CSRF header, the query values after a failed sign-in or sign-out) is in `Brushka.Shared.Contracts.Panel`. It is not part of the API's OpenAPI document: a UI in another language takes these values from the [HTTP contract](#http-contract).

## Panel files

The panel runs only through its host, also in development: without it there is no `/auth`, `/api`, or `/hubs`. The panel project therefore has no launch profile, development server package, or page fallback of its own.

The host serves the panel with `MapStaticAssets` and a fallback to `index.html`. The panel's `index.html` has no fingerprint placeholders (`#[.{fingerprint}]`), import map, or preload link: publishing a host that references the panel leaves the placeholders in the page and drops it from the static asset endpoints, so the published panel does not load (observed with SDK 11; the placeholder part is reported in [dotnet/runtime#121993](https://github.com/dotnet/runtime/issues/121993)).

## Alternatives

- Refresh token in `sessionStorage` with a strict Content Security Policy: no extra component, but one XSS bug leaks a long-lived credential.
- Custom OpenIddict handlers that move the refresh token into an HttpOnly cookie on the token endpoint: keeps a pure SPA, but needs custom renewal code in the panel and an API that handles browser cookies.
- BFF inside the API process: less memory, but couples the API to the web UI and to cookie sessions, against the owner's goal of a stateless, UI-agnostic backend.
- A `/refresh` endpoint called by the panel: a timer, a retry after `401`, a request queue, and a lock between tabs in every UI.
- A shared session store: a new component that holds tokens on a server.

## Consequences

- The parent's experience does not change (same sign-in page, same sign-out). The session is shared by all tabs and survives reloads, which `sessionStorage` did not.
- The panel host runs as its own container `web` ([ADR-0035](0035-docker-compose-servers.md)).
- The panel and its host share one origin. The reverse proxy sends the panel's domain to `web`; the API's OAuth and device endpoints stay on `api`.
- The panel's cookie grows with the tokens (several kilobytes, split by ASP.NET Core). The measured size is in the notes of [E09-F11-S01](../../backlog/epics/E09-web-panel.md).
- The panel host references no server project (no module, no building block), and the architecture tests check it ([ADR-0014](0014-clean-architecture-modules.md) Enforcement). Small pieces that the API host also has (configuration sources, logging filters, exception handler, HTTP logger) are therefore written again in the panel host.
- `web-panel` becomes a confidential client: its secret lives in the panel host's environment like other secrets ([security and privacy](../security-and-privacy.md) section 6).
- The host does not run outside `Development` without a Key Vault until E01-F05-S08 replaces it.
- The dev compose runs the host in the profile `web`. There the provider's public address is the container itself, so `Oidc:BackchannelAddress` sends the host's own calls to another address with the original `Host` header, as in the API. It is refused unless `Oidc:AllowInsecureHttp` is `true`.
- Behind the ingress the host sees the parent's address only from the networks in `Proxy:TrustedNetworks`, with the same rules as the API host ([security and privacy](../security-and-privacy.md) section 5), and sends it to the API in `X-Forwarded-For`.
