# Panel host container

Story: E09-F11-S02
Communication: comm/e09-f11-s02

## Intent

The panel host (`Brushka.Web.Host`) runs only with `dotnet run` today. This story puts it into a container image, runs it in the dev compose, and makes it ready for Azure Container Apps: sessions survive restarts and deploys, the API can learn the parent's address, and the platform can probe the host.

## Goals

- One image for `linux/amd64` and `linux/arm64`, built, scanned, and pushed like the API image.
- A restart or deploy of the host signs nobody out. Keys rotate without anybody doing anything.
- When the keys cannot be read, the host reports an error. It never treats a signed-in parent as signed out because of it.
- A panel developer needs Docker and one `dotnet` command, and no build of the backend on their machine.

Non-goals: Bicep, role assignments, and checks on real Azure (E01-F05), deployment (E01-F06), the panel's screens (E09-F01), more than one instance of the host.

Anti-goals: manual key rotation, a storage account or certificate only for keys, development shortcuts (fake credentials, trust in a self-signed certificate) in production code.

## Behavior

### Session keys

The session cookie is encrypted with the ASP.NET Core Data Protection key ring. The framework creates and rotates the keys itself: a key lives 90 days, its successor is created at least two days before it expires, and old keys stay readable.

1. Setting `SessionKeys:VaultUri`, the address of the Key Vault: an `https` origin without a path. Setting `SessionKeys:ManagedIdentityClientId`, the client ID of the user-assigned managed identity.
2. Both set: the keys are in Key Vault. The host signs in only with that managed identity (`ManagedIdentityCredential`, not `DefaultAzureCredential`, which tries many sources).
3. Neither set: allowed only in `Development`, where the framework's default storage applies (the user profile with `dotnet run`, a volume in compose). In any other environment the host does not start and names the missing key.
4. Only one set, or an invalid address: the host does not start, in every environment.
5. All keys are versions of one secret, `panel-session-keys`. The value is the XML of one key, the content type `application/xml`. Reading takes all enabled versions; a disabled version is skipped. A secret that does not exist yet means "no keys". Every other failure is thrown, never read as "no keys", because the host would then create a new key and sign everybody out.
6. The host never deletes or changes a version. About four are added per year.
7. The application name of Data Protection is fixed: `Brushka.Web.Host`. The default is the content root path, so a move of the files in the image would sign everybody out.

Emergency: to end all sessions at once, disable all versions of the secret and restart the host. It then creates a new key. This is written in the operations documentation.

### Unavailable Key Vault

ASP.NET Core hides these failures in two places: its startup service logs a failed key load and lets the host start ([source](https://github.com/dotnet/aspnetcore/blob/release/11.0/src/DataProtection/DataProtection/src/Internal/DataProtectionHostedService.cs)), and the cookie format turns every error into "no session" ([source](https://github.com/dotnet/aspnetcore/blob/release/11.0/src/Security/Authentication/Core/src/SecureDataFormat.cs)). A parent would see a sign-out. Therefore:

1. At startup the host encrypts a test value before it accepts requests. When that fails, it logs the error and exits with a non-zero code. The platform starts it again, and in a deploy the old revision keeps serving.
2. Once started, the host works from memory. The framework reads the keys again about once a day. When that read, or storing a new key, fails, the framework logs an error, keeps the old keys for 2 more minutes, and throws in exactly one request ([source](https://github.com/dotnet/aspnetcore/blob/release/11.0/src/DataProtection/DataProtection/src/KeyManagement/KeyRingProvider.cs)). That request must not lose its session: when the session cookie cannot be decrypted, the host tries once more, and the second attempt uses the kept keys.
3. A cookie that is really invalid fails twice and answers `401` as before.
4. A Key Vault call has a network timeout of 5 seconds per attempt and the SDK's default of 3 retries, so a failed start is reported within about 30 seconds.

Accepted: in the first 2 minutes after a start, a cookie with an unknown key ID makes the framework read Key Vault again. Somebody can cause such reads with invented cookies, but only in these 2 minutes.

### Client address

1. Setting `Proxy:TrustedNetworks`, a list of CIDR ranges, empty by default. The same behavior as in the API host: only `X-Forwarded-For`, only from these networks, only the last entry. An invalid range stops the start; a range that covers every address logs a warning. With an empty list the header is ignored.
2. This runs first in the pipeline. The forwarding to the API stays unchanged: it already drops the browser's forwarding headers and sends the address of the connection, which is now the parent's.
3. Nothing is trusted in the dev compose.

Known for E01-F05: the ingress of Container Apps [appends an address to `X-Forwarded-For`](https://learn.microsoft.com/en-us/azure/container-apps/ingress-overview). If the host calls the API through its ingress, the API receives "parent, host" and its limit of one hop yields the host. The API then needs a second trusted hop. This is a hypothesis until it is measured on `dev`.

### Provider address

Setting `Oidc:BackchannelAddress`, an origin, optional. In the compose network `http://localhost:8080` is the container itself. Server calls to the provider's origin go to this address with the original `Host` header, so issuer and browser redirects stay unchanged. It is refused unless `Oidc:AllowInsecureHttp` is `true`. Same behavior as `IdentityProvider:BackchannelAddress` of the API.

### Health

| Endpoint | Answers `200` when | Otherwise |
|---|---|---|
| `/health/live` | the process answers | no answer |
| `/health/ready` | a test value can be encrypted with the session keys | `503` |

The API and the provider are not part of `ready`: their outage must not take the panel's own error page away. Both endpoints declare the CSRF check `None`, need no session, and return only the status word.

### Image

- `deploy/docker/web.Dockerfile` with its own `.dockerignore`, built from the repository root, same pinned base images and non-root user as the API image. It copies only `src/web`, `src/shared`, and the build files, so a change in the server does not rebuild it.
- The publish output has no native files, so it is built once, without `-a`, for both architectures.
- The folder `/home/app/.aspnet/DataProtection-Keys` exists and belongs to the app user. A new Docker volume takes over its owner; without it the volume would belong to root and the host could not write.

### Dev compose

- Service `web`, profile `web`, `127.0.0.1:5090:8080`, memory limit 256 MB, keys in the volume `web-session-keys`. `api` gets the profile `web` too, so `--profile web` starts both. `web` waits for `api` to start and for `identity-proxy` to be healthy.
- Same port as `dotnet run`, so nothing changes in Zitadel. The two do not run at the same time. That is intended: cookies ignore the port, so two hosts on `localhost` would overwrite each other's session.
- The bootstrap's `apply` also writes `IDENTITY_PROVIDER_PARENT_CLIENT_SECRET` into `deploy/compose/.env`. Without it the host does not start and names `Oidc:ClientSecret`; other services are not affected.

### Frontend loop

A second launch profile, `compose-api`, equals the first except for `Api__BaseAddress=http://localhost:5081`. The documented loop is `--profile api up` once, then `dotnet watch` on the panel host with this profile. The developer checks by hand that a changed `.razor` file and a changed host file reach the browser, and documents what really happens, including when a page reload is needed.

### CI

`images.yml` gets the jobs `Build and scan web image` and `Push web image` (`brushka-web`, tags as for the API). Each push waits only for its own scan. The shared build and scan steps move into a local composite action. The name `Build and scan API image` does not change, because it is a required check.

## Acceptance criteria and tests

| Criterion | Proof | Level |
|---|---|---|
| Image for both architectures, non-root, scanned and pushed | `Images` workflow on the PR; the push is seen only after the merge | CI |
| Panel works through compose | `WEB-SIG-01` to `WEB-SIG-04` against `--profile web`; `docker compose restart web` and `up --build` keep the session | Manual |
| Key is created and stored | Empty emulator: after the start one version exists, with content type | Integration, emulator |
| Session survives a restart | Sign in, stop the host, start a second one on the same vault: still signed in | Integration, emulator |
| Old cookies work after a rotation | Sign in, add a newer key, start a second host: the old cookie works and a new sign-in uses the new key | Integration, emulator |
| Disabled version is skipped | Repository with a substituted `SecretClient`: the disabled version is neither read nor returned | Unit |
| Unavailable vault stops the start | Vault address where nothing listens: the start fails, the log names the cause | Integration |
| A failed refresh does not end a session | Cookie format whose first attempt fails: session read; two failures: none; no second attempt after a success | Unit |
| Vault failure is never "no keys" | Repository with a substituted `SecretClient`: `403` and `500` are thrown, `404` is empty | Unit |
| Settings of the session keys | Every combination in and outside `Development`; one wrong value at the host start | Unit, integration |
| Parent's address reaches the API | Trusted sender: `StubApi` receives the forwarded address; untrusted sender and empty list: the connection's address; two entries: the last one | Integration |
| Proxy and backchannel settings | Validators; backchannel handler: provider origin redirected with `Host` kept, other origins untouched | Unit |
| Backchannel is wired | Backchannel address where nothing listens: the sign-in fails although the authority is reachable. The compose check proves the success | Integration, manual |
| Health | `live` `200`; `ready` `200`, and `503` when encrypting fails; both without a session and CSRF header | Integration |
| No key material in logs | Log test over start, sign-in, and a failed vault call: no key XML, no secret value | Integration |
| Frontend loop | Followed on a machine from the documentation | Manual |

There is no family data, so cross-family tests do not apply.

Emulator: [`james-gould/azure-keyvault-emulator`](https://github.com/james-gould/azure-keyvault-emulator) (Apache-2.0) through plain `Testcontainers`, image pinned by digest, one container per test, because the secret name is fixed and each test needs an empty vault. The test project creates the self-signed certificate, trusts exactly that certificate, and replaces the host's `SecretClient`. All other tests of the panel host replace the key storage and still need no Docker.

Tried on 2026-12-27 with `Azure.Security.KeyVault.Secrets` 4.12.0 and image digest `sha256:0c4edcd9fa9bc183da2ff5aec63c472527395a1cc9611a6446d72a0ad0da970b`: 30 versions were stored and listed, a disabled one was reported as disabled, and an unknown secret listed zero versions. Real Key Vault was not tried. The client needs `DisableChallengeResourceVerification = true` and gets its token from `/token`. A trial image without the Key Vault code served the panel and wrote its key into a volume as the app user.

## Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| Keys as versions of one Key Vault secret, own small repository class | No extra resource, one place for all secrets. Azure code in the host | Chosen by the owner |
| Blob storage plus a Key Vault key (Microsoft's packages) | No own class, but a storage account and a second access path | Rejected by the owner |
| Azure Files volume, encrypted with a certificate | No Azure code, but a storage account and a certificate to rotate | Rejected by the owner |
| Community package `Cogito.Azure.KeyVault.DataProtection` | Hardly used, for security-critical code | Rejected |
| One secret per key | Listing needs access to the names of all secrets in the vault | Rejected |

## Decisions

Owner, 2026-12-27:

- Automatic key rotation of ASP.NET Core. No manual rotation.
- Key Vault is the only storage in Azure. This is an exception to "Azure-specific items only in `deploy/azure/`" and to the anti-goal in the overview about cloud-proprietary services. It is limited to one folder of the panel host; another cloud needs another `IXmlRepository`.
- Emulator in tests and CI, a Docker volume in compose, the real Key Vault only in Azure.
- Port 5090 and profile `web` in compose, the backchannel setting, trusted networks, both health endpoints, the second launch profile, and two independent images in CI.

Designer, for the owner to check:

- The host does not start without readable keys, instead of starting and answering `503`.
- One more decryption attempt covers a failed daily refresh.
- Emergency sign-out of everybody by disabling the versions.
- The framework logs the warning "No XML encryptor configured" with every new key. It stays: Key Vault encrypts the value at rest, and hiding the category would hide real problems.

New dependencies: `Azure.Security.KeyVault.Secrets` 4.12.0 and `Azure.Identity` 1.21.0 (MIT) in the host, `Testcontainers` 4.17.0 (MIT) in its integration tests. The license check covers what they bring along.

Cost: a few hundred Key Vault operations per day at most, inside the existing row of the cost model (below $0.05). No new resource, no new kind of child data.

Open, for the owner after the merge: make `Build and scan web image` a required check in the repository settings.

## Architecture

- `SessionKeys/` (new folder of the host): the Key Vault repository (`IXmlRepository`), the startup check, the readiness check, and the second decryption attempt. It uses `Configuration` only. Azure types appear only here and in the registration of this folder in `Bootstrap`.
- `Configuration/`: `SessionKeysOptions`, `ProxyOptions`, their validators, and the new property of `OidcOptions`.
- `Provider/`: the backchannel handler on the existing `identity-provider` client.
- `Bootstrap/`: registration and pipeline order. The category `ForwardedHeadersMiddleware` joins the log limits, because it logs addresses.

The proxy options, their validator, and the backchannel handler exist in the API host. They are written again here, because the panel host references no server project (ADR-0016, Consequences).

`IXmlRepository` is synchronous, so the repository uses the synchronous methods of `SecretClient`.

## Documentation to change

- ADR-0016: storage and protection of the keys, the owner's exception, behavior without Key Vault, health endpoints in the HTTP contract, folder `SessionKeys`; the "is decided in E09-F11-S02" line is replaced.
- ADR-0018 (Decision: application code reads only environment variables), `overview.md` section 2 (anti-goal), and `.agents/rules/deploy.md` (Azure-specific items): the exception, with a link to ADR-0016.
- `security-and-privacy.md`: section 4, what the keys protect (with the keys and a stolen cookie its tokens can be read); section 5, the panel host's trusted networks; section 6, the keys, their rotation, and a link to the emergency step.
- `deployment.md`: probes and settings of `web`, the `Images` paragraph, Key Vault as an Azure-specific part of the code in section 5.
- `cost-model.md`: the Key Vault row names the session keys.
- `server-development.md`: service `web`, new settings, the frontend loop, the new `.env` value, the emergency step.
- `.agents/rules/tests.md`: the emulator fixture; the panel host tests are no longer all "no Docker".
- Backlog: E09-F11-S02 (status, notes). E01-F05 notes: `SessionKeys` and `Proxy` settings of `web`; a user-assigned managed identity of its own for `web`, and rights on single secrets instead of the vault, so that `api` cannot reach the session keys and `web` cannot reach the secrets of the API (approved by the owner; how to scope the roles is worked out and checked there); probes; the check of the forwarded address over both hops, and that real Key Vault behaves like the emulator for a missing secret.

## Left to the builder

Names and private structure of the classes, log wording, and the inputs of the composite action.
