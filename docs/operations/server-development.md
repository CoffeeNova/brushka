# Server development

How to run the server and the web panel host on a development machine. Shared prerequisites, among them the Docker engine: [local development](local-development.md#prerequisites). To call the API by hand or from an agent, see [API requests](api-requests.md).

Run `dotnet` commands from `src/`, and `docker compose` and `bash build/...` commands from the repository root. Commands that set environment variables are shown for bash and PowerShell, because the API reads configuration only from environment variables.

## Dev environment

[`deploy/compose/docker-compose.dev.yml`](../../deploy/compose/docker-compose.dev.yml) starts the services the API needs and applies migrations with the API image built from your working tree ([`deploy/docker/api.Dockerfile`](../../deploy/docker/api.Dockerfile)). For debugging, run the API on the host (see below); the `api` profile runs the same image in a container, and the `web` profile also runs the panel host in one. All ports are published on `127.0.0.1` only.

| Service | Address | Purpose |
|---|---|---|
| PostgreSQL 18 | `localhost:5432`, database `brushka`, user `postgres`, no password (trust authentication) | Application database; also holds Zitadel's database `zitadel` |
| Mailpit | SMTP `localhost:1025`, web UI [http://localhost:8025](http://localhost:8025) | Mail catcher: accepts every email and shows it in the UI; nothing is delivered |
| `migrate` | none | One-shot: applies the migrations of all modules on every `up`, then exits |
| `api` (profiles `api` and `web`) | [http://localhost:5081](http://localhost:5081) | The API image of your working tree, to check the image itself; starts after `migrate` succeeded |
| `web` (profile `web`) | [http://localhost:5090](http://localhost:5090) | The panel host image of your working tree ([`deploy/docker/web.Dockerfile`](../../deploy/docker/web.Dockerfile)), connected to `api`. Its session keys are in the volume `web-session-keys`, so a rebuild signs nobody out |
| `identity-proxy` (Traefik) | [http://localhost:8080](http://localhost:8080) | Reverse proxy in front of Zitadel and Login V2; the only published port of the identity provider. See [Identity provider](#identity-provider) |
| `zitadel` | through the proxy, console [http://localhost:8080/ui/console](http://localhost:8080/ui/console) | Parent and device identity provider ([ADR-0024](../architecture/decisions/0024-external-identity-provider.md)) |
| `zitadel-login` | through the proxy, [http://localhost:8080/ui/v2/login](http://localhost:8080/ui/v2/login) | Zitadel's Login V2: sign-in and registration pages |
| `zitadel-bootstrap-volume` | none | One-shot: hands the token volumes to the Zitadel user, then exits |

Before the first `up`, create the untracked `deploy/compose/.env` once per clone ([Set up](#set-up), step 1). The file lives in the main checkout, also when you run the script from a worktree, so `docker compose` commands run in a worktree need `--env-file <main checkout>/deploy/compose/.env`:

```
docker compose -f deploy/compose/docker-compose.dev.yml up -d --wait --build    # start, rebuild the API image
docker compose -f deploy/compose/docker-compose.dev.yml --profile api up -d --wait --build    # also run the API container
docker compose -f deploy/compose/docker-compose.dev.yml --profile web up -d --wait --build    # also run the API and the panel host
docker compose -f deploy/compose/docker-compose.dev.yml --profile web down      # stop, keep data
docker compose -f deploy/compose/docker-compose.dev.yml --profile web down -v   # stop and delete data
```

Port 5090 also belongs to the panel host started with `dotnet run`, so the two do not run at the same time. That is intended: cookies ignore the port, so two hosts on `localhost` would overwrite each other's session.

`--wait` returns once the migrations are applied and Zitadel, Login V2, and the proxy are healthy: about a minute on the first start, while Zitadel creates its database. `mailpit` starts only after `migrate` succeeded, so a failed `migrate` makes `up` fail with `service "migrate" didn't complete successfully` (`docker compose -f deploy/compose/docker-compose.dev.yml logs migrate` shows why). The first `--build` takes about a minute; later builds reuse the Docker layer cache. Drop `--build` to start with the image built last time. Every `docker compose` command for this file, `down` included, needs `deploy/compose/.env`.

Database tables and columns are snake_case ([ADR-0020](../architecture/decisions/0020-snake-case-database-naming.md)), so SQL needs no quotes: `SELECT * FROM identity.parents;`.

## Apply migrations

The API never migrates on its own. The dev stack applies migrations through the `migrate` service on every `up` (see above). To apply them without the container, for example after adding a migration while the stack runs, run the `migrate` launch profile (Rider and Visual Studio list it too); running it again when nothing is pending changes nothing:

```
dotnet run --project server/host/Brushka.Host --launch-profile migrate
```

Without launch profiles, set the variables shown in [Run the API](#run-the-api), then pass the command:

```
dotnet run --project server/host/Brushka.Host --no-launch-profile -- migrate
```

The command exits with 0 on success, a non-zero code on any failure, and 2 for an unknown command. Deploys run the same command as a one-shot job before the API starts.

The `migrate` and `cleanup` commands build the same host as the API and validate all its start-validated options, so they need the settings without defaults even though they do not use them: `IdentityProvider__Authority`, `IdentityProvider__Audience`, `IdentityProvider__ParentClientId`, `Notifications__Smtp__Host`, and `Notifications__Smtp__SenderAddress` (see [Run the API](#run-the-api)). The launch profiles and [bootstrap](#identity-provider) provide the local values; the compose file supplies placeholders. A deployed job needs them too ([deployment](../architecture/deployment.md) section 1).

## Run the cleanup job

`cleanup` runs every registered cleanup job and exits ([ADR-0022](../architecture/decisions/0022-scheduled-jobs-as-container-jobs.md)). The Devices job `devices-pairings` deletes unconfirmed pairing requests at least one hour past expiry and confirmed ones at least 24 hours past confirmation. The Devices job `devices-accounts` deletes device accounts 90 days after they were removed from the PC. The job `families-outbox` delivers integration events that are at least 5 minutes old and still stored, because a handler failed or the API stopped before delivery ([ADR-0031](../architecture/decisions/0031-transactional-outbox.md)); every module has such a job, and it does nothing in a module without an outbox table. On a server a timer is to start it as a container (E01-F05-S05); locally you run it by hand with the `cleanup` launch profile (Rider and Visual Studio list it too):

```
dotnet run --project server/host/Brushka.Host --launch-profile cleanup
```

Without launch profiles, set the same variables as for `migrate` and pass `cleanup` instead. A failed job does not stop the others: the command runs them all, logs `Cleanup <job> failed with <exception type>` and the stack trace without the exception message (or `Cleanup <job> failed for <n> rows.` when a job reports failed rows), and exits with 1. It exits with 0 when every job succeeded. `devices-pairings` also fails when the identity provider did not answer for a pairing whose identity must be deactivated; the next run repeats it. A `<schema>-outbox` job fails when an event could not be delivered. Running it again right after deletes nothing more.

## Run the API

With the dev stack running and the [identity provider bootstrap](#identity-provider) applied, run or debug the `Brushka.Host` launch profile ([launchSettings.json](../../src/server/host/Brushka.Host/Properties/launchSettings.json)), then check `http://localhost:5080/health/ready`. Rider and Visual Studio list the profile; from a terminal:

```
dotnet run --project server/host/Brushka.Host
```

The profile sets `ASPNETCORE_ENVIRONMENT=Development`, the URL, the dev connection string, the provider authority, and optional settings; the bootstrap writes the provider audience and parent client ID to User Secrets. Without launch profiles, set the variables yourself, including the provider authority; the examples use the audience and parent client ID written by the bootstrap:

```bash
export ASPNETCORE_ENVIRONMENT=Development ASPNETCORE_URLS=http://localhost:5080
export Database__ConnectionString="Host=localhost;Port=5432;Username=postgres;Database=brushka"
export IdentityProvider__Authority=http://localhost:8080 IdentityProvider__AllowInsecureHttp=true
export Notifications__Smtp__Host=localhost Notifications__Smtp__Security=None Notifications__Smtp__SenderAddress=no-reply@brushka.local
dotnet run --project server/host/Brushka.Host --no-launch-profile
```

```powershell
$env:ASPNETCORE_ENVIRONMENT = "Development"; $env:ASPNETCORE_URLS = "http://localhost:5080"
$env:Database__ConnectionString = "Host=localhost;Port=5432;Username=postgres;Database=brushka"
$env:IdentityProvider__Authority = "http://localhost:8080"; $env:IdentityProvider__AllowInsecureHttp = "true"
$env:Notifications__Smtp__Host = "localhost"; $env:Notifications__Smtp__Security = "None"; $env:Notifications__Smtp__SenderAddress = "no-reply@brushka.local"
dotnet run --project server/host/Brushka.Host --no-launch-profile
```

Required settings (no default; the host does not start without a valid value):

| Variable | Meaning |
|---|---|
| `IdentityProvider__Authority` | Provider issuer URL. Absolute and HTTPS unless `IdentityProvider__AllowInsecureHttp` is `true`. The launch profiles use `http://localhost:8080` |
| `IdentityProvider__Audience` | Expected access token audience, the Zitadel project ID. The bootstrap writes it to User Secrets |
| `IdentityProvider__ParentClientId` | Expected parent token client ID, the Zitadel `web-panel` client ID. The bootstrap writes it to User Secrets |
| `Notifications__Smtp__Host` | SMTP server host. Locally: `localhost` (Mailpit) |
| `Notifications__Smtp__SenderAddress` | The `From` address of every email. Must be an email address |

Optional settings:

| Variable | Default | Meaning |
|---|---|---|
| `Proxy__TrustedNetworks__0` | unset | First trusted proxy CIDR range; add more with consecutive indexes. With none configured, forwarded client addresses are ignored. The value for the servers is set and verified in E01-F05-S06 |
| `Devices__Pairing__MaxPending` | `2000` | Maximum pending, unexpired pairing requests. Must be at least `1`. Start requests at the limit receive `503` with `Retry-After: 60`. The API, `migrate`, and `cleanup` profiles validate it at startup. |
| `IdentityProvider__Management__ServiceAccountKey` | unset | Zitadel service account JSON key. A secret in User Secrets locally; checked at startup when set (empty counts as unset) and required only for provider management operations |
| `IdentityProvider__AllowInsecureHttp` | `false` | Allows plain `http` for the provider authority, discovery, and userinfo endpoints, and allows `IdentityProvider__BackchannelAddress`. Local runs only: the launch profiles and the compose `api` service set `true`; leave it unset in deployed environments, where startup then requires `https` |
| `IdentityProvider__BackchannelAddress` | unset | Origin (no path, query, fragment, or user information) where the API calls the provider when the issuer address does not reach it, as inside the compose network. Requests to the issuer's origin go there with the issuer's host in the `Host` header, so issuer and endpoints stay unchanged. The compose `api` service sets `http://identity-proxy:8080`. Startup rejects it unless `IdentityProvider__AllowInsecureHttp` is `true`; unset on the host; the servers decide it in E01-F05-S04 |
| `Notifications__Smtp__Port` | `1025` | SMTP port, 1 to 65535. The launch profiles set `1025` (Mailpit) |
| `Notifications__Smtp__Security` | `StartTls` | `None`, `StartTls`, or `SslOnConnect`. The launch profiles and the compose file set `None` for Mailpit, which has no TLS |
| `Notifications__Smtp__UserName` | none | Optional SMTP user name. Leave it unset for no authentication; an empty value can trigger authentication, so the launch profiles do not set it |
| `Notifications__Smtp__Password` | empty | SMTP password. A secret: User Secrets locally (`Notifications:Smtp:Password`, see [Local secrets](#local-secrets)), a secret file on the servers; never in `launchSettings.json` |
| `Notifications__Smtp__SenderName` | `Brushka` | Display name of the sender |
| `Notifications__Smtp__Timeout` | `00:00:30` | Timeout of each SMTP operation, from `00:00:01` to `00:10:00` |

Emails are queued in memory (capacity 1000; a full queue drops the message and logs a warning) and sent by a background worker with the `Notifications__Smtp__Timeout` SMTP timeout and up to 3 attempts (waits of 1 s and 5 s). Logs carry only the email kind, a message ID, and the SMTP status code.

Never add `Include Error Detail` or `Log Parameters` to `Database__ConnectionString`: both are off by default ([Npgsql connection string parameters](https://www.npgsql.org/doc/connection-string-parameters.html)) and would put personal data such as emails into logs.

## Run the panel host

The panel host (`Brushka.Web.Host`) serves the web panel, signs parents in, and forwards `/api` and `/hubs` to the API ([ADR-0016](../architecture/decisions/0016-web-panel-bff.md)). With the dev stack running, the [bootstrap](#identity-provider) applied, and the API running on `http://localhost:5080`:

```
dotnet run --project web/host/Brushka.Web.Host
```

Open [http://localhost:5090](http://localhost:5090) and press "Sign in" or "Create account"; the emailed code is in [Mailpit](#read-emails-in-mailpit). Always use `localhost`, not `127.0.0.1`: the redirect addresses are registered for it.

The host reads environment variables, and User Secrets (`brushka-web-host`) in `Development`. It checks all values at startup and names the wrong key:

| Variable | Default | Meaning |
|---|---|---|
| `Oidc__Authority` | none | Provider issuer URL, `https` unless `Oidc__AllowInsecureHttp` is `true`. A query, a fragment, or user information is refused. The bootstrap writes it to User Secrets |
| `Oidc__ClientId`, `Oidc__ClientSecret` | none | The confidential client `web-panel`. The bootstrap writes them to User Secrets |
| `Oidc__AudienceScope` | none | The scope that puts the API's audience into the access token. The bootstrap writes it to User Secrets |
| `Oidc__AllowInsecureHttp` | `false` | Allows plain `http` for the provider. Local runs only; the launch profile sets `true` |
| `Oidc__BackchannelAddress` | unset | Origin where the host calls the provider when the public address does not reach it, as inside the compose network. Issuer and browser redirects stay unchanged. The compose `web` service sets `http://identity-proxy:8080`. Startup rejects it unless `Oidc__AllowInsecureHttp` is `true` |
| `Panel__Origin` | none | The address of the panel in the browser, without a path: `https`, or `http` for a loopback host. Redirect addresses and the `Origin` check use it. The launch profile sets `http://localhost:5090` |
| `Api__BaseAddress` | none | The API's address without a path, `https` unless `Api__AllowInsecureHttp` is `true`. The launch profile sets `http://localhost:5080` |
| `Api__AllowInsecureHttp` | `false` | Sends access tokens to the API unencrypted. Local runs only; the launch profile sets `true` |
| `SessionKeys__VaultUri` | unset | `https` address of the Key Vault that holds the [session keys](../architecture/decisions/0016-web-panel-bff.md#session-keys). Required outside `Development`. When it is unset, the keys are in your user profile (`dotnet run`) or in the volume `web-session-keys` (compose) |
| `SessionKeys__ManagedIdentityClientId` | unset | Client ID (GUID) of the managed identity that reads the vault. Set both or neither |
| `Proxy__TrustedNetworks__0` | unset | First trusted proxy CIDR range; add more with consecutive indexes. Only from these networks does the host take the parent's address from `X-Forwarded-For`. With none configured the header is ignored |

`http://localhost:5090/health/live` and `/health/ready` answer `200` when the host runs and its session keys are usable.

For work on the panel and its host alone, `web.slnf` builds only them, their tests, and the shared projects they use.

### Work on the panel only

You need Docker and one `dotnet` command, and no build of the backend on your machine. Set up the [identity provider](#set-up) once, then:

1. From the repository root, start the API container: `docker compose -f deploy/compose/docker-compose.dev.yml --profile api up -d --wait --build`. The service `web` must not run, because it uses the same port (`--profile web stop web`).
2. From `src/`, start the panel host with hot reload. The launch profile `compose-api` differs from the default one only in the API's address, `http://localhost:5081`:

```
dotnet watch --project web/host/Brushka.Web.Host --launch-profile compose-api
```

3. Open [http://localhost:5090](http://localhost:5090) and edit.

What happens after you save (checked on 2026-12-27 with SDK 11.0.101):

- A `.razor` file: the open page shows the change within a second or two, without a reload.
- Code of the host that runs for a request: the running host uses it, without a restart.
- Code of the host that runs only at the start (service registration, options, order of the pipeline): press Ctrl+R in the terminal to restart the host.

### Check the panel on an Android phone

On an emulator or a real phone, by hand or by an agent: [Check the panel on Android](android-check.md).

### End all panel sessions

Emergency step for a deployed environment, when the session keys or many session cookies may have leaked:

1. Disable every version of the Key Vault secret `panel-session-keys`. Do not delete the secret: a deleted name [stays reserved](https://learn.microsoft.com/en-us/azure/key-vault/general/soft-delete-overview) until it is purged.
2. Restart the app `web`. It finds no usable key and creates a new one.

Every parent then has to sign in again. The refresh tokens in the old cookies stay valid at the identity provider; end the sessions there too when the tokens may have been read.

## Test environment

For testing the server by hand without touching your development data: a separate, empty database `brushka_test`, the API of the current checkout, verified parents, and simulated PCs. It needs the [identity provider set up](#set-up) once and Node.js for the Bruno CLI. Agents use it through the skill [manual-test](../../.agents/skills/manual-test/SKILL.md). From `src/`, also in a worktree:

```
dotnet run ../deploy/compose/scripts/dev-test.cs -- <command>
```

| Command | What it does |
|---|---|
| `up` | Starts what is missing of the dev stack, creates `brushka_test`, builds the API from the current checkout, applies the migrations, and starts the API on `http://localhost:5080`. Run it again to rebuild and restart the API; the data stays |
| `parent [--no-family]` | Creates a parent with a verified email, an account, and a family, without a browser or an email, and prints the email and password for signing in to the panel |
| `fake-device [--parent <n>]` | Pairs a simulated PC with the family of a parent. To the server a PC is a key and a device record; no Windows runs |
| `fake-device --start-only` | Only starts a pairing and prints its ID and the code that a PC would show. The parent who confirms it decides the family |
| `fake-device --finish <n>` | Gets the token of a PC whose pairing was confirmed |
| `bru <request> [--parent <n>] [--device <n>] [--var <name>=<value>]... [--collection <folder>]` | Runs one request of the [Bruno collection](api-requests.md) with valid tokens, which it renews itself. `baseUrl` and `identityProviderUrl` cannot be changed, so the tokens stay on this machine |
| `cleanup` | Runs the [cleanup job](#run-the-cleanup-job) against `brushka_test` |
| `status` | Shows the environment, its parents, and its PCs |
| `down` | Removes the API process, the database, and the Zitadel users it created, and stops the services that `up` started. It keeps the user of a PC that the database `brushka` knows too, in case a copy of it was loaded into `brushka_test` |

`<n>` counts from 1 in the order of creation; the default is the last one created. Exit codes: 0 success, 1 failure, 2 wrong usage; `bru` and `cleanup` return the code of the program they run.

- One environment per machine: the containers, ports, and database are shared by all worktrees, so `up` from another checkout is refused until `down`. Port 5080 is also the port of the `Brushka.Host` launch profile: stop that API first.
- The state, the published API, and `api.log` are in `.scratch/dev-test/` of the main checkout. `state.json` holds tokens and private keys of the test users: never print or share it.
- `down` stops the services that did not run before the first `up`. If you started using the dev stack after that, start it again.
- If the state folder is lost, `down` still removes the users of the PCs and drops the database, but the parents stay. In the [console](#use), delete the users named `dev-test-...`.

Security: `parent` signs in with the token of `login-client`, the service account of Login V2, which can sign in as any user of this local Zitadel without a password. The token must never exist outside a development machine.

## Read emails in Mailpit

With the dev stack running, every email lands in Mailpit at [http://localhost:8025](http://localhost:8025); nothing is delivered. Today only Zitadel sends emails (verification codes at registration, password reset), through the SMTP settings the bootstrap applies. The API's Notifications module has no caller since the built-in registration was removed.

## Identity provider

Parents and devices sign in with Zitadel ([ADR-0024](../architecture/decisions/0024-external-identity-provider.md)). The dev compose runs Zitadel v4.22.0, its Login V2, and a Traefik proxy; only the proxy is published, on `127.0.0.1:8080`, and Zitadel's external address is `http://localhost:8080`. Zitadel keeps all its state in the database `zitadel` of the `postgres` service, so `down -v` resets it together with the application data.

### Set up

From `src/`, with Docker running:

1. `dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs -- init` creates `deploy/compose/.env` with a random masterkey (`ZITADEL_MASTERKEY`), console admin password (`ZITADEL_ADMIN_PASSWORD`), and Login V2 cookie secret (`ZITADEL_LOGIN_COOKIE_SECRET`). The file is git-ignored. `init` only adds the settings that are missing and never changes a line that exists, so run it again after an update that needs a new setting. It refuses to generate a masterkey or admin password while the Docker volume `brushka-dev_zitadel-bootstrap` exists, because Zitadel already ran and a new value does not fit its data: see [When .env is lost](#when-env-is-lost).
2. Start the stack (see [Dev environment](#dev-environment)). On the first start Zitadel creates its database, the organization `Brushka`, the console user `admin`, and two machine users with tokens in Docker volumes: `bootstrap` (instance owner, used only by the next step) and `login-client` (used by Login V2).
3. `dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs -- apply` configures the instance and writes the generated values into User Secrets (table below). Run it again whenever you like: it changes only what differs and prints `unchanged` for the rest.
4. `apply` also writes the API's audience, parent client ID, and service account key into `deploy/compose/.env` (`IDENTITY_PROVIDER_AUDIENCE`, `IDENTITY_PROVIDER_PARENT_CLIENT_ID`, `IDENTITY_PROVIDER_SERVICE_ACCOUNT_KEY`) and the panel's client secret (`IDENTITY_PROVIDER_PARENT_CLIENT_SECRET`) for the compose services `api` and `web`. Recreate them afterwards: `docker compose -f ../deploy/compose/docker-compose.dev.yml --profile web up -d --build api web`. Without these entries `api` starts with placeholders and rejects parent tokens, and `web` exits and names `Oidc:ClientSecret` in its log.
5. `apply` also writes `bruno/.env` (git-ignored) with `IDENTITY_PROVIDER_PROJECT_ID`, `WEB_PANEL_CLIENT_ID`, and `WEB_PANEL_CLIENT_SECRET` for the Bruno `Identity provider` requests. Other lines in that file stay as they are. Bruno reads these values from it, so after a new bootstrap nothing needs copying by hand.

`apply` sets:

- Instance: access tokens 15 minutes, refresh tokens 14 days idle, lockout off, "Ignore unknown usernames" on, password complexity (at least 8 characters with a digit; the product policy cannot be expressed in Zitadel), SMTP to Mailpit (`mailpit:1025`, sender `no-reply@brushka.local`), allowed languages `en`, `ru`, `es`, `pt`, `zh`, `it`, `fr` with `en` as default. Zitadel has no regional tags: `pt` is used for `pt-BR` and `zh` (Simplified Chinese) for `zh-Hans`.
- Project `Brushka`; its ID is the API audience. A parent or device token carries it in `aud` when the client asks for the scope `urn:zitadel:iam:org:project:id:<project ID>:aud`.
- Confidential client `web-panel` of the panel host: authorization code with PKCE (the client sends `S256`), client secret by HTTP Basic, refresh tokens, JWT access tokens, redirect URIs `http://localhost:5090/signin-oidc` (panel host) and `https://oauth.usebruno.com/callback` (Bruno System Browser sign-in), post-logout redirect URI `http://localhost:5090/signout-callback-oidc`. Dev mode is on because the URIs use `http`.
- Machine user `brushka-api` for the API's calls to the management API, with the role `ORG_USER_MANAGER` in the organization `Brushka` only (create, change, and delete users, their keys and metadata, and end their sessions) and one JSON key. Keys other than the one in User Secrets are removed.

For parent API calls, request `openid profile email urn:zitadel:iam:org:project:id:<project ID>:aud` from `web-panel`. The API reads the verified flag from the access token or userinfo; without `email` a missing flag is treated as false. Without `profile` the parent's login (the first name) is not copied. Both the API on the host and the compose `api` container accept parent tokens. Inside the container `http://localhost:8080` is the container itself, so it reaches Zitadel through `IdentityProvider__BackchannelAddress` and reads the audience and client ID from `deploy/compose/.env` (step 4 above).

### Generated values in User Secrets

`apply` writes these with `dotnet user-secrets set ... --id <id>` ([Local secrets](#local-secrets)). It keeps a stored client secret or key that still matches Zitadel, and creates a new one only when it is missing: delete the entry and run `apply` again to rotate it.

| User Secrets ID | Key | Value |
|---|---|---|
| `brushka-host` (API) | `IdentityProvider:Authority` | `http://localhost:8080` |
| `brushka-host` | `IdentityProvider:Audience` | ID of the project `Brushka` |
| `brushka-host` | `IdentityProvider:ParentClientId` | Client ID of `web-panel` |
| `brushka-host` | `IdentityProvider:Management:ServiceAccountKey` | JSON key of the machine user `brushka-api` (secret) |
| `brushka-web-host` (panel host) | `Oidc:Authority` | `http://localhost:8080` |
| `brushka-web-host` | `Oidc:Audience` | ID of the project `Brushka`, for the e2e tests; the panel host does not read it |
| `brushka-web-host` | `Oidc:AudienceScope` | `urn:zitadel:iam:org:project:id:<project ID>:aud`, the scope that puts the API's audience into the access token |
| `brushka-web-host` | `Oidc:ClientId` | Client ID of `web-panel` |
| `brushka-web-host` | `Oidc:ClientSecret` | Client secret of `web-panel` (secret) |

### Use

- Console: [http://localhost:8080/ui/console](http://localhost:8080/ui/console), user `admin@brushka.localhost`, password `ZITADEL_ADMIN_PASSWORD` from `deploy/compose/.env`.
- Registration and sign-in run on Login V2. Registration asks for first and last name (required by Login V2 v4.22.0, no setting turns it off), then sends a verification code to Mailpit; sign-in continues only after the code is entered.
- The proxy allows 1 request per 10 seconds per client IP on every password step (`POST` to a Login V2 page with `password` in its path, and the Session API) and answers `429` beyond it; reset requests and set-password submissions count as password steps. Wait 10 seconds between password attempts. `/ui/login` (Login V1) answers `403`. Scenarios: [identity-provider.md](test-scenarios/e2e/server/identity-provider.md).
- Healthchecks run every 60 seconds, and every 5 seconds until a container is healthy ([ADR-0024](../architecture/decisions/0024-external-identity-provider.md): each Zitadel check starts the whole binary).

### Troubleshooting

- `required variable ZITADEL_MASTERKEY is missing a value`: run the `init` step.
- Never change `ZITADEL_MASTERKEY` while Zitadel's data exists: Zitadel cannot read its encrypted secrets with another key. The symptom is `zitadel-login` exiting with `Errors.Token.Invalid (AUTH-7fs1e)` in its logs, because the token files in the Docker volumes were encrypted with the old key. See [When .env is lost](#when-env-is-lost).
- Removing containers (in Docker Desktop or with `docker rm`) does not remove volumes: the database and the token files stay, and so do their old keys.
- `apply` fails with `docker exited with 1`: the stack is not running, or it was started from another directory with another project name.

### When .env is lost

Restore the old file if you have it. Otherwise the Zitadel data has to go, because no new masterkey fits it. This deletes the application database, the Zitadel users, and the token volumes. `docker compose` needs the three variables even for `down`, so give them dummy values for that one command (bash, then PowerShell):

```bash
ZITADEL_MASTERKEY=x ZITADEL_ADMIN_PASSWORD=x ZITADEL_LOGIN_COOKIE_SECRET=x docker compose -f deploy/compose/docker-compose.dev.yml --profile web down -v
```

```powershell
$env:ZITADEL_MASTERKEY = "x"; $env:ZITADEL_ADMIN_PASSWORD = "x"; $env:ZITADEL_LOGIN_COOKIE_SECRET = "x"
docker compose -f deploy/compose/docker-compose.dev.yml --profile web down -v
Remove-Item Env:ZITADEL_MASTERKEY, Env:ZITADEL_ADMIN_PASSWORD, Env:ZITADEL_LOGIN_COOKIE_SECRET
```

Then run `init`, start the stack, and run `apply` as in [Set up](#set-up). Deploying new code never needs this: `up -d --wait --build` keeps the volumes.

## Run the server e2e tests

The suite runs the [server scenarios](test-scenarios/e2e/README.md) against the built API image, PostgreSQL, Mailpit, and the real Zitadel. It needs the stack for itself, so the scenarios run only with the environment variable `E2E_RUN=true`:

- It writes test users and families into the dev database.
- The `SRV-PAIR-09` tests stop Zitadel and start it again, once per test. Nobody else can sign in meanwhile.
- One pairing waits for its real expiry, up to 10 minutes. The whole suite takes about 23 minutes.
- Run only one e2e suite on the stack at a time, server or web, also from other worktrees. The proxy limits password steps per address, and each run paces only its own.
- The panel host must not run, because the tests expect no listener on port 5090: `docker compose -f deploy/compose/docker-compose.dev.yml --profile web stop web`.

Start the stack with the overlay [`docker-compose.e2e.yml`](../../deploy/compose/docker-compose.e2e.yml). It lets the API trust `X-Forwarded-For`, so each simulated PC has its own network address; without it the API limits the tests after 20 pairings. Run the block from `src/`:

```
dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs -- init
docker compose -f ../deploy/compose/docker-compose.dev.yml -f ../deploy/compose/docker-compose.e2e.yml up -d --wait --build
dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs -- apply
docker compose -f ../deploy/compose/docker-compose.dev.yml -f ../deploy/compose/docker-compose.e2e.yml --profile api up -d --wait --build
dotnet test --project tests/e2e/Brushka.Server.E2ETests/Brushka.Server.E2ETests.csproj -e E2E_RUN=true
```

`init` and `apply` keep what exists, so the order is the same for a new and an existing stack. Add `--filter "Name~SRV_DEV"` to run one area. `dotnet test --solution linux.slnf` runs only the helper tests of the project; `server.slnf` leaves the project out.

Scenario tests are inconclusive when `E2E_RUN` is not `true`, when required settings are missing, or when the provider, Mailpit, or the API is unreachable, and the message names the reason; helper tests still run. In GitHub Actions the same state fails them. The first run downloads Chromium if necessary. Password steps are paced to respect the proxy rate limit. Other setup failures fail the run.

A run that was killed during an outage test can leave Zitadel stopped. Start it again:

```
docker compose -f deploy/compose/docker-compose.dev.yml start zitadel
```

Environment variables override the `brushka-web-host` User Secrets written by the bootstrap:

| Setting | Default or source |
|---|---|
| `E2E__Api__BaseUrl` | `http://localhost:5081` |
| `E2E__IdentityProvider__Authority` | `http://localhost:8080` |
| `E2E__Mailpit__BaseUrl` | `http://localhost:8025` |
| `Oidc:ClientId` | `brushka-web-host` User Secrets |
| `Oidc:ClientSecret` | `brushka-web-host` User Secrets |
| `Oidc:Audience` | `brushka-web-host` User Secrets, the project ID |

Use `Oidc__ClientId`, `Oidc__ClientSecret`, and `Oidc__Audience` to override the corresponding secret keys through environment variables.

## Run the web e2e tests

The suite runs the [web scenarios](test-scenarios/e2e/README.md) in Chromium against the built panel host and API images and the real Zitadel. Like the server suite, it needs the stack for itself and runs its scenarios only with `E2E_RUN=true`:

- It writes test users into the dev database.
- The `WEB-SHL-04` tests stop the API and start it again, once per test.
- `WEB-SIG-03` waits until a session is 10.5 minutes old. The whole suite takes about 15 minutes. When the test starts more than 14 minutes after the sign-in at the start of the run, it signs in again and waits the full time.

Run the block from `src/`. `SOURCE_COMMIT` is built into the panel, and the `WEB-SHL-03` tests compare it with the same variable, so set it before the build and keep it for the tests. In PowerShell, replace the first line with `$env:SOURCE_COMMIT = git rev-parse HEAD`:

```bash
export SOURCE_COMMIT=$(git rev-parse HEAD)
dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs -- init
docker compose -f ../deploy/compose/docker-compose.dev.yml -f ../deploy/compose/docker-compose.e2e.yml up -d --wait --build
dotnet run ../deploy/compose/scripts/zitadel-bootstrap.cs -- apply
docker compose -f ../deploy/compose/docker-compose.dev.yml -f ../deploy/compose/docker-compose.e2e.yml --profile web up -d --wait --build
dotnet test --project tests/e2e/Brushka.Web.E2ETests/Brushka.Web.E2ETests.csproj -e E2E_RUN=true
```

In a worktree, the compose commands need `--env-file` ([Dev environment](#dev-environment)), and both suites call compose themselves without it: after `apply`, copy `deploy/compose/.env` from the main checkout to the same place in the worktree. Never generate a second one.

Scenario tests are inconclusive or fail under the same conditions as those of the server suite; the panel host must also answer on port 5090, which has no setting because the redirect addresses are registered for it. Without a full commit in `SOURCE_COMMIT`, only `WEB-SHL-03` is inconclusive. The suite reads the three `E2E__` addresses above and no secret.

A run that was killed during an outage test can leave the API stopped. Start it again:

```
docker compose -f deploy/compose/docker-compose.dev.yml --profile web start api
```

To keep a screenshot and a trace of every failed test, set `E2E_EVIDENCE_DIR` to an absolute folder. Open a trace with `pwsh tests/e2e/Brushka.Web.E2ETests/bin/Debug/net11.0/playwright.ps1 show-trace <file>.zip`. A trace holds typed passwords, emailed codes, and session cookies in clear text: never set the variable for a run against a stack with real accounts.

## Nightly e2e run

The workflow [`e2e.yml`](../../.github/workflows/e2e.yml) builds the images from the commit under test and runs both suites every night at 02:17 UTC, in the parallel jobs `Server e2e` and `Web e2e` with a stack each. It does not run on pull requests and is not a required check. Start it by hand in GitHub under Actions, `E2E`, `Run workflow`, or with `gh workflow run e2e.yml`. A failed test names its scenario ID. A failed job keeps artifacts for 7 days: the service logs as `service-logs-server` or `service-logs-web`, and the screenshots and traces of failed web tests as `browser-evidence`.

GitHub sends the failure mail of a scheduled run to [whoever last changed its cron line](https://docs.github.com/en/actions/concepts/workflows-and-actions/notifications-for-workflow-runs), and [disables a schedule in a public repository after 60 days without activity](https://docs.github.com/en/actions/reference/workflows-and-actions/events-that-trigger-workflows#schedule); enable it again on the workflow's page.

## Local secrets

Settings that are secret go into .NET User Secrets, never into the repository or `launchSettings.json` ([ADR-0019](../architecture/decisions/0019-local-development-configuration.md)). Use the configuration key with `:` as the separator:

```
dotnet user-secrets set <Section>:<Key> <Value> --project server/host/Brushka.Host
dotnet user-secrets list --project server/host/Brushka.Host
```

The values are stored in plain text in `%APPDATA%\Microsoft\UserSecrets\brushka-host\secrets.json` (Windows) or `~/.microsoft/usersecrets/brushka-host/secrets.json` (Linux, macOS); you can also edit that file directly. The host reads it only when `ASPNETCORE_ENVIRONMENT` is `Development`, and an environment variable with the same key (`<Section>__<Key>`) overrides it. Integration tests run in the `Testing` environment and never read it.

## Add a migration

Each module keeps its migrations in `src/server/modules/<module>/Brushka.<Module>.Infrastructure/Data/Migrations`. After changing a module's entities or their configuration, with `Database__ConnectionString` set as in [Run the API](#run-the-api) (no connection is made):

```
dotnet ef migrations add <Name> --project server/modules/<module>/Brushka.<Module>.Infrastructure --startup-project server/host/Brushka.Host --context <Module>DbContext --output-dir Data/Migrations
```

Migrations must keep the previous release working (expand/contract): see the migration rules in [backend.md](../../.agents/rules/backend.md).

## Update the OpenAPI document

Every build of `Brushka.Host` (also through `server.slnf` or `linux.slnf`) regenerates the API contract [src/server/host/openapi/brushka-api-v1.json](../../src/server/host/openapi/brushka-api-v1.json) from the endpoints under `/api/v1` ([ADR-0017](../architecture/decisions/0017-independent-web-panel.md)). No database or environment variables are needed. Commit the file together with the endpoint change: the `API contract` workflow fails when the committed file differs from a fresh build.

Within `/api/v1` only additive changes pass. To check a change against `main` before pushing, install [oasdiff](https://github.com/oasdiff/oasdiff/releases/tag/v1.41.0) (the version pinned in `.github/workflows/api-contract.yml`) on `PATH` and run from Git Bash or Linux:

```
git fetch origin
bash build/check-openapi-breaking.sh origin/main
```

Exit code 0 means no breaking change. An intended breaking change needs `/api/v2` or the owner's approval through the pull request label `api-breaking-approved`.
