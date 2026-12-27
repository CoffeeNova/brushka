# Panel Host Container Implementation Plan

Story: E09-F11-S02
Communication: branch `comm/e09-f11-s02`, file `communication.md`, script `.agents/scripts/story-comm.sh`

> **For agentic workers:** REQUIRED SUB-SKILL: Use superpowers:subagent-driven-development (recommended) or superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** Run the panel host as a container image whose sessions survive restarts, in the dev compose and ready for Azure Container Apps.

**Architecture:** The Data Protection keys are versions of one Key Vault secret behind an own `IXmlRepository`; the host refuses to start without readable keys. Trusted proxies and the provider backchannel repeat the behavior of the API host. The image, the compose service, and the CI jobs follow the API's.

**Tech Stack:** .NET 11, ASP.NET Core Data Protection, Azure.Security.KeyVault.Secrets, Azure.Identity, Testcontainers, Docker, GitHub Actions.

**Spec:** `docs/superpowers/specs/2026-12-27-panel-host-container-design.md`

## Global Constraints

- Read `.agents/rules/csharp.md`, `csharp-style.md`, `tests.md` before code, and `deploy.md` before `deploy/` and `.github/`.
- Run `dotnet` from `src/`. English only, no em-dashes, no hard-wrapped Markdown. Nothing outside `docs/superpowers/` mentions the spec or this plan.
- New packages, exactly: `Azure.Security.KeyVault.Secrets` 4.12.0, `Azure.Identity` 1.21.0 (host), `Testcontainers` 4.17.0 (panel host integration tests). Any other new package: ask the designer.
- Secret name `panel-session-keys`, content type `application/xml`, application name `Brushka.Web.Host`.
- The panel host references no server project. Copy small pieces from the API host instead.
- Azure types appear only in the host's `SessionKeys` folder and `Bootstrap/SessionKeysBootstrap.cs`.
- Never log key XML, secret values, tokens, or client addresses.
- Paths below: `HOST` = `src/web/host/Brushka.Web.Host`, `UNIT` = `src/tests/unit/Brushka.Web.Host.UnitTests`, `INT` = `src/tests/integration/Brushka.Web.Host.IntegrationTests`.
- Test commands: `dotnet test --project tests/unit/Brushka.Web.Host.UnitTests/Brushka.Web.Host.UnitTests.csproj` and `dotnet test --project tests/integration/Brushka.Web.Host.IntegrationTests/Brushka.Web.Host.IntegrationTests.csproj`, with `--filter "FullyQualifiedName~<Class>"` for one class.

## Review Focus

1. A vault call fails with `403` or `500`: the host must not treat it as "no keys" and create a new key (Task 2).
2. `SessionKeys__VaultUri` is set to an empty string, as compose does for an unset variable: counts as unset (Task 1).
3. A browser sends its own `X-Forwarded-For` through the trusted proxy: the API gets the last entry, not the invented one (Task 5).
4. `apply` was not run again after the update, so `.env` has no client secret: only `web` fails, and it names `Oidc:ClientSecret` (Task 8).
5. A new Docker volume must be writable for the non-root user (Task 7).

---

### Task 1: Settings of the session keys

**Files:**
- Create: `HOST/Configuration/SessionKeysOptions.cs`, `HOST/Configuration/SessionKeysOptionsValidator.cs`
- Modify: `HOST/Bootstrap/WebHostBootstrap.cs` (register with `AddValidatedOptions`), `INT/PanelHostFactory.cs` (valid default settings)
- Test: `UNIT/Configuration/SessionKeysOptionsValidatorTests.cs`, `INT/ConfigurationTests.cs`

**Interfaces:**
- Produces: `internal sealed class SessionKeysOptions` with `const string SectionName = "SessionKeys"`, `string? VaultUri { get; init; }`, `string? ManagedIdentityClientId { get; init; }`, `bool UsesKeyVault` (true when `VaultUri` is not blank). `SessionKeysOptionsValidator(IHostEnvironment environment) : IValidateOptions<SessionKeysOptions>`.

- [ ] **Step 1: Write the failing unit tests**

| Test | Environment | VaultUri | ManagedIdentityClientId | Result |
|---|---|---|---|---|
| `Validate_Succeeds_WhenBothAreSet` | `Production`, `Development` | `https://keys.vault.azure.net` | a GUID | success |
| `Validate_Succeeds_WhenBothAreMissingInDevelopment` | `Development` | null, `""` | null, `""` | success |
| `Validate_Fails_WhenBothAreMissingOutsideDevelopment` | `Production`, `Testing` | null, `""` | null, `""` | names `SessionKeys:VaultUri` |
| `Validate_Fails_WhenVaultUriIsNotAnHttpsOrigin` | `Production`, `Development` | `http://keys.test`, `keys.test`, `https://keys.test/path` | a GUID | names `SessionKeys:VaultUri` |
| `Validate_Fails_WhenClientIdIsNotAGuid` | `Production`, `Development` | valid | null, `""`, `web` | names `SessionKeys:ManagedIdentityClientId` |
| `Validate_Fails_WhenOnlyClientIdIsSet` | `Production`, `Development` | null | a GUID | names `SessionKeys:VaultUri` |

Each failure is a single entry (`ShouldHaveSingleItem`). `IHostEnvironment` is a substitute.

- [ ] **Step 2: Run them.** Expected: does not compile, the types are missing.
- [ ] **Step 3: Implement** the options and the validator with the existing `HttpAddress` helper.
- [ ] **Step 4: Run the unit tests.** Expected: pass.
- [ ] **Step 5: Wire it.** Register the options in `AddPanelHost`. Add `SessionKeys:VaultUri=https://keys.test` and `SessionKeys:ManagedIdentityClientId=00000000-0000-0000-0000-000000000001` to the default settings of `PanelHostFactory`. Turn `Start_Throws_WhenSettingIsMissing` into a test with the cases `Oidc:ClientSecret` and `SessionKeys:VaultUri`.
- [ ] **Step 6: Run the integration tests of the panel host.** Expected: pass.
- [ ] **Step 7: Commit** `feat: Add the settings of the panel's session keys`.

### Task 2: Keys in Key Vault

**Files:**
- Create: `HOST/SessionKeys/KeyVaultKeyRepository.cs`, `HOST/Bootstrap/SessionKeysBootstrap.cs`
- Create: `UNIT/SessionKeys/KeyVaultKeyRepositoryTests.cs`, `INT/SessionKeys/KeyVaultEmulator.cs`, `INT/SessionKeys/SessionKeyStorageTests.cs`
- Modify: `src/Directory.Packages.props`, the three project files, `HOST/Bootstrap/WebHostBootstrap.cs`, `INT/PanelHostFactory.cs`, `INT/PanelTestHost.cs`

**Interfaces:**
- Consumes: `SessionKeysOptions` (Task 1).
- Produces:
  - `internal sealed class KeyVaultKeyRepository(SecretClient) : IXmlRepository` (explicit constructor, `public const string SecretName = "panel-session-keys"`).
  - `services.AddSessionKeys()` in `SessionKeysBootstrap`.
  - `KeyVaultEmulator : IAsyncDisposable` with `static Task<KeyVaultEmulator> Start()` and `SecretClient Client`.
  - `PanelHostFactory` and `PanelTestHost.Start` take an optional `SecretClient? vault = null`.

- [ ] **Step 1: Write the failing unit tests** over `Substitute.For<SecretClient>()`, `Pageable<SecretProperties>.FromPages`, and `SecretModelFactory`:
  - `GetAllElements_ReturnsEveryKey_WhenVersionsAreEnabled`: two versions, two elements.
  - `GetAllElements_SkipsVersion_WhenItIsDisabled`: one element, and `GetSecret` is not called for the disabled version (Key Vault refuses to read it).
  - `GetAllElements_ReturnsNothing_WhenSecretDoesNotExist`: `RequestFailedException` with status 404 while listing.
  - `GetAllElements_Throws_WhenVaultFails` for 403 and 500: the same `RequestFailedException` comes out.
  - `StoreElement_AddsVersion_WhenKeyIsNew`: `SetSecret` receives name `panel-session-keys`, content type `application/xml`, and a value that parses to the same element.
  - `StoreElement_Throws_WhenVaultFails` for 403.
- [ ] **Step 2: Run them.** Expected: does not compile.
- [ ] **Step 3: Implement the repository** with the synchronous methods of `SecretClient`. Only status 404 while listing means "no keys".
- [ ] **Step 4: Run the unit tests.** Expected: pass.
- [ ] **Step 5: Implement `AddSessionKeys`:**
  - `AddDataProtection().SetApplicationName("Brushka.Web.Host")`.
  - `SecretClient` as a singleton factory: `ManagedIdentityCredential` with `ManagedIdentityId.FromUserAssignedClientId`, `Retry.NetworkTimeout` 5 seconds on the client and on the credential, the default number of retries.
  - `IXmlRepository` as a singleton, and `KeyManagementOptions.XmlRepository` set from it only when `UsesKeyVault`.
- [ ] **Step 6: Change the test hosts.** Without `vault`, `PanelHostFactory` keeps the ephemeral provider and registers a substituted `IXmlRepository` that returns no elements, so that no test calls the network. With `vault`, neither replacement is made, in `PanelTestHost` too, and the given client replaces the host's `SecretClient`.
- [ ] **Step 7: Write the emulator helper.** Image `jamesgoulddev/azure-keyvault-emulator@sha256:0c4edcd9fa9bc183da2ff5aec63c472527395a1cc9611a6446d72a0ad0da970b`, port 4997 (HTTPS) on a random host port. It creates a self-signed RSA 2048 certificate for `localhost` and `127.0.0.1`, copies it as `/certs/emulator.pfx` with password `emulator` (`WithResourceMapping`), and waits for the port. The client: an `HttpClientTransport` that accepts exactly this certificate by thumbprint, `DisableChallengeResourceVerification = true`, and a private `TokenCredential` that returns the text of `GET /token` without quotes. This exact setup worked on 2026-12-27.
- [ ] **Step 8: Write the integration tests** (`SessionKeyStorageTests`, one emulator per test):
  - `Start_StoresKey_WhenVaultIsEmpty`: exactly one version with content type `application/xml`.
  - `GetUser_KeepsSession_WhenHostRestarts`: sign in, dispose the first host, start a second one with the same vault, `NewBrowser(cookies)`, `AssertSignedIn`, still one version.
  - `GetUser_KeepsSession_WhenKeyWasRotated`: sign in, `IKeyManager.CreateNewKey(now, now + 90 days)` on the first host, dispose it, start a second one. The old cookie is signed in. A new sign-in's cookie carries the ID of the new key (bytes 4 to 19 of the decoded payload are the key's GUID).
  - `SignIn_LogsNoKeyMaterial_WhenKeysAreInVault`: start and sign-in; no log text contains a `<value>` text of a stored key; `AssertLogsArePrivate`.
- [ ] **Step 9: Run both test projects.** Expected: pass; Docker is needed only by `SessionKeyStorageTests`.
- [ ] **Step 10: Run the license check** from `docs/operations/local-development.md`. Expected: pass. A package that is not on the allowlist: stop and ask the designer.
- [ ] **Step 11: Commit** `feat: Store the panel's session keys in Key Vault`.

### Task 3: No silent sign-out when the keys are unavailable

**Files:**
- Create: `HOST/SessionKeys/ISessionKeyProbe.cs`, `SessionKeyProbe.cs`, `SessionKeyStartup.cs`, `RetryingTicketFormat.cs` (same folder)
- Modify: `HOST/Bootstrap/SessionKeysBootstrap.cs`, `HOST/Bootstrap/SignInBootstrap.cs`
- Test: `UNIT/SessionKeys/RetryingTicketFormatTests.cs`, `INT/SessionKeys/UnavailableVaultTests.cs`

**Interfaces:**
- Produces: `internal interface ISessionKeyProbe { void EncryptTestValue(); }` (throws `CryptographicException` when no key is usable), `SessionKeyStartup : IHostedService`, `RetryingTicketFormat(ISecureDataFormat<AuthenticationTicket> inner) : ISecureDataFormat<AuthenticationTicket>`.

- [ ] **Step 1: Write the failing unit tests** with a substituted inner format, for both overloads of `Unprotect`:
  - `Unprotect_ReturnsTicket_WhenFirstAttemptFails`: inner returns null, then the ticket.
  - `Unprotect_ReturnsNull_WhenBothAttemptsFail`: exactly two calls.
  - `Unprotect_CallsInnerOnce_WhenTicketIsRead`.
- [ ] **Step 2: Run them.** Expected: does not compile.
- [ ] **Step 3: Implement `RetryingTicketFormat`** and wrap `TicketDataFormat` in a `PostConfigure` for the scheme `PanelSchemes.Cookie`, registered after `AddCookie`, so the framework has set the inner format. One comment says why a second attempt helps: a failed refresh of the key ring throws in one request and keeps the old keys for the next.
- [ ] **Step 4: Write the failing integration test** `Start_Throws_WhenVaultIsUnavailable`: a `SecretClient` for `https://127.0.0.1:1` with `MaxRetries = 0` and a credential with a fixed token. `Should.Throw` on the start of the host; the log contains an error of the key ring. Run it. Expected: fails, because the host starts.
  Add `Start_LogsNoKeyMaterial_WhenKeyCannotBeStored`: a substituted `SecretClient` that lists no versions and answers `SetSecret` with status 403 while keeping the value it received. The start throws, the received value is a key, and no log text contains its `<value>` text.
- [ ] **Step 5: Implement** `SessionKeyProbe` (`IDataProtectionProvider`, purpose `Brushka.Web.Host.SessionKeys.Probe`, protects one byte) and `SessionKeyStartup`, whose `StartAsync` calls the probe and lets the exception stop the host.
- [ ] **Step 6: Run both test projects.** Expected: pass.
- [ ] **Step 7: Check the exit code by hand** from `src/`, in PowerShell:

```powershell
dotnet build web/host/Brushka.Web.Host
$env:ASPNETCORE_ENVIRONMENT="Production"; $env:Oidc__Authority="https://id.invalid"; $env:Oidc__ClientId="x"; $env:Oidc__ClientSecret="x"; $env:Oidc__AudienceScope="x"; $env:Panel__Origin="https://panel.invalid"; $env:Api__BaseAddress="https://api.invalid"
$env:SessionKeys__VaultUri="https://keys.invalid"; $env:SessionKeys__ManagedIdentityClientId="00000000-0000-0000-0000-000000000001"
Measure-Command { dotnet run --no-build --no-launch-profile --project web/host/Brushka.Web.Host | Out-Default }; $LASTEXITCODE
```

  Expected: an error that names the key ring, a code other than 0, and no "Now listening". Write the measured time into the PR. Much more than 30 seconds: ask the designer.
- [ ] **Step 8: Commit** `feat: Stop the panel host when its session keys are unavailable`.

### Task 4: Health endpoints

**Files:**
- Create: `HOST/SessionKeys/SessionKeysHealthCheck.cs`
- Modify: `HOST/Bootstrap/WebHostBootstrap.cs`, `INT/Csrf/CsrfEndpointTests.cs`
- Test: `INT/HealthTests.cs`

**Interfaces:**
- Consumes: `ISessionKeyProbe` (Task 3).

- [ ] **Step 1: Write the failing tests**, all without a session and CSRF header:
  - `GetLive_ReturnsOk_WhenHostRuns`: `200`, body `Healthy`.
  - `GetReady_ReturnsOk_WhenKeysAreUsable`: `200`.
  - `GetReady_ReturnsServiceUnavailable_WhenKeysAreUnusable`: a substituted `IDataProtector` that works at the start and then throws `CryptographicException`; `503`, body `Unhealthy`; `/health/live` still answers `200`.
- [ ] **Step 2: Run them.** Expected: fail, because the panel's page answers these paths.
- [ ] **Step 3: Implement** the check (catches only `CryptographicException`) and map `/health/live` (no checks) and `/health/ready` (tag `ready`) with `RequireCsrf(CsrfCheck.None)`. In `Endpoints_DeclareCsrfCheck_WhenHostIsBuilt`, the endpoints with `None` are now exactly `/auth/login`, `/health/live`, and `/health/ready`.
- [ ] **Step 4: Run the integration tests.** Expected: pass.
- [ ] **Step 5: Commit** `feat: Add health endpoints to the panel host`.

### Task 5: Parent's address behind the ingress

**Files:**
- Create: `HOST/Configuration/ProxyOptions.cs`, `HOST/Configuration/ProxyOptionsValidator.cs`
- Modify: `HOST/Bootstrap/WebHostBootstrap.cs`
- Test: `UNIT/Configuration/ProxyOptionsValidatorTests.cs`, `INT/Forwarding/TrustedProxyTests.cs`

- [ ] **Step 1: Write the failing tests.** Unit: an empty list, `10.0.0.0/8`, and `::1/128` pass; `10.0.0.0/33` and `proxy` fail and name `Proxy:TrustedNetworks`. Integration, reading `X-Forwarded-For` at the `StubApi`; the test client's address is loopback:
  - `GetApi_SendsForwardedAddress_WhenSenderIsTrusted`: trusted `127.0.0.0/8` and `::1/128`, header `203.0.113.9`, API gets `203.0.113.9`.
  - `GetApi_SendsLastForwardedAddress_WhenBrowserSentItsOwn`: header `198.51.100.1, 203.0.113.9`, API gets `203.0.113.9`.
  - `GetApi_SendsConnectionAddress_WhenSenderIsNotTrusted`: trusted `10.0.0.0/8`, API gets `127.0.0.1` or `::1`.
  - `Start_LogsWarning_WhenAllNetworksAreTrusted`: `0.0.0.0/0`.
  - `Start_Throws_WhenTrustedNetworkIsInvalid`: `10.0.0.0/33`, `OptionsValidationException` that names `Proxy:TrustedNetworks`.
  - `GetApi_LogsNoAddress_WhenProviderEnablesDebug`: as in the API host's `TrustedProxyTests`, value `203.0.113.88-invalid`.

  The empty list is covered by the existing `SendApi_ReplacesClientHeaders_WhenBrowserSendsThem`.
- [ ] **Step 2: Run them.** Expected: fail.
- [ ] **Step 3: Implement** as `UseTrustedProxies` of the API's `HostBootstrap` does (`XForwardedFor` only, `ForwardLimit = 1`, cleared default networks and proxies). It is the first middleware of `UsePanelHost`. Add `Microsoft.AspNetCore.HttpOverrides.ForwardedHeadersMiddleware` with `Warning` to `_categoryLimits`. `ApiRequestTransformer` does not change.
- [ ] **Step 4: Run both test projects.** Expected: pass.
- [ ] **Step 5: Commit** `feat: Send the API the parent's address behind a trusted proxy`.

### Task 6: Provider address inside the compose network

**Files:**
- Create: `HOST/Provider/BackchannelHandler.cs`
- Modify: `HOST/Configuration/OidcOptions.cs` (`string? BackchannelAddress`), `HOST/Configuration/OidcOptionsValidator.cs`, `HOST/Bootstrap/SignInBootstrap.cs`
- Test: `UNIT/Provider/BackchannelHandlerTests.cs`, `UNIT/Configuration/OidcOptionsValidatorTests.cs`, `INT/SignIn/SignInFailureTests.cs`

- [ ] **Step 1: Write the failing tests.**
  - Handler: the three tests of the API's `BackchannelHandlerTests` with their values (redirected with `Host` `localhost:8080`; unchanged when unset; unchanged for another port, scheme, or host).
  - Validator: null and `""` pass; `http://identity-proxy:8080` passes with `AllowInsecureHttp`, fails without it; `http://identity-proxy:8080/path` and `identity-proxy` fail. Failures name `Oidc:BackchannelAddress`.
  - Integration, `SignIn_ReturnsToPanelWithFailure_WhenBackchannelIsUnreachable`: `Oidc:BackchannelAddress=http://127.0.0.1:1` with a running `FakeProvider`: `/auth/login` answers `302` to `/?signIn=failed`.
- [ ] **Step 2: Run them.** Expected: fail.
- [ ] **Step 3: Implement** the handler and add it to the `identity-provider` client, which both the framework's handler and `ProviderTokenClient` use. Check that no other code of the host calls the provider.
- [ ] **Step 4: Run both test projects.** Expected: pass.
- [ ] **Step 5: Commit** `feat: Let the panel host reach the provider through another address`.

### Task 7: Image

**Files:**
- Create: `deploy/docker/web.Dockerfile`, `deploy/docker/web.Dockerfile.dockerignore`

- [ ] **Step 1: Write the Dockerfile** after `api.Dockerfile`: same two base images and digests, same copied build files, then `src/web/` and `src/shared/`; `dotnet publish web/host/Brushka.Web.Host/Brushka.Web.Host.csproj -c Release --no-self-contained -p:UseAppHost=false -o /app` without `-a`; the final stage copies `/app` and an empty folder to `/home/app/.aspnet/DataProtection-Keys` with `--chown=$APP_UID:$APP_UID`; `USER $APP_UID`; entry point `dotnet Brushka.Web.Host.dll`. Comments only for why there is no `-a` and why the folder exists. The ignore file equals the API's with `src/server/` in place of `src/web/`.
- [ ] **Step 2: Build both architectures** from the repository root: `docker buildx build -f deploy/docker/web.Dockerfile --platform linux/amd64,linux/arm64 .` Expected: success.
- [ ] **Step 3: Check that the output is portable:** load the amd64 image and list `/app` (`docker create`, `docker export <id> | tar -tf -`). Expected: no `app/runtimes/linux-*` folder and no `.so` file. If the Azure packages add one, stop and ask the designer.
- [ ] **Step 4: Check the user:** `docker image inspect <image> --format '{{.Config.User}}'`. Expected: `1654`.
- [ ] **Step 5: Commit** `build: Add the panel host image`.

### Task 8: Dev compose and the frontend loop

**Files:**
- Modify: `deploy/compose/docker-compose.dev.yml`, `deploy/compose/scripts/zitadel-bootstrap.cs`, `HOST/Properties/launchSettings.json`, `docs/operations/server-development.md`

- [ ] **Step 1: Bootstrap.** `apply` also writes `IDENTITY_PROVIDER_PARENT_CLIENT_SECRET` into `deploy/compose/.env`, from the User Secret `Oidc:ClientSecret` of `brushka-web-host`. Never print the value. Format the script with the command in `deploy.md`.
- [ ] **Step 2: Compose.** Service `web`: build and image `brushka-web:dev` like `api`; `profiles: [web]`; `127.0.0.1:5090:8080`; volume `web-session-keys:/home/app/.aspnet/DataProtection-Keys`; memory 256m; `depends_on` `api` (`service_started`) and `identity-proxy` (`service_healthy`). `api` gets `profiles: [api, web]`. Environment:

```yaml
ASPNETCORE_ENVIRONMENT: Development
Oidc__Authority: http://localhost:8080
Oidc__AllowInsecureHttp: "true"
Oidc__BackchannelAddress: http://identity-proxy:8080
Oidc__ClientId: ${IDENTITY_PROVIDER_PARENT_CLIENT_ID:-web-panel}
Oidc__ClientSecret: ${IDENTITY_PROVIDER_PARENT_CLIENT_SECRET:-}
Oidc__AudienceScope: urn:zitadel:iam:org:project:id:${IDENTITY_PROVIDER_AUDIENCE:-brushka-api}:aud
Panel__Origin: http://localhost:5090
Api__BaseAddress: http://api:8080
Api__AllowInsecureHttp: "true"
```

- [ ] **Step 3: Check the missing secret.** Before running `apply`, start with `--profile web` and an `.env` copy without the new line. Expected: `web` exits and its log names `Oidc:ClientSecret`; `api` runs.
- [ ] **Step 4: Check the panel.** Run `apply`, start with `--profile web up -d --wait --build`, and go through `WEB-SIG-01` to `WEB-SIG-04` (`docs/operations/test-scenarios/e2e/web/sign-in.md`) against `http://localhost:5090`. Then, signed in: `docker compose ... restart web`, and `up -d --build --force-recreate web`. Expected: still signed in after each.
- [ ] **Step 5: Launch profile** `compose-api`: a copy of `Brushka.Web.Host` with `Api__BaseAddress` `http://localhost:5081`.
- [ ] **Step 6: Check the loop.** With `--profile api` running and no `web`: `dotnet watch --project web/host/Brushka.Web.Host --launch-profile compose-api`. Change text in a `.razor` file and in a host file. Write down what reaches the browser by itself, after a reload, or only after a restart. If a `.razor` change never arrives without stopping the command, ask the designer.
- [ ] **Step 7: Document** in `server-development.md`: the service `web` and its profile, that it and `dotnet run` share port 5090 and do not run together, the new settings (`SessionKeys__VaultUri`, `SessionKeys__ManagedIdentityClientId`, `Proxy__TrustedNetworks__0`, `Oidc__BackchannelAddress`), the new `.env` line, `--profile web` in the `down` commands, and a section "Work on the panel only" with the loop as observed.
- [ ] **Step 8: Commit** `feat: Run the panel host in the dev compose`.

### Task 9: CI

**Files:**
- Create: `.github/actions/build-and-scan-image/action.yml`
- Modify: `.github/workflows/images.yml`

- [ ] **Step 1: Move the steps** "Build amd64 image" to "List vulnerabilities" into the composite action, with the same pins, names, conditions, and Grype settings. Inputs: `image` (`brushka-api`), `dockerfile`, `cache-scope` (`api`, which keeps the cache names `api-amd64` and `api-arm64`).
- [ ] **Step 2: Jobs.** `scan-api` (`Build and scan API image`, name unchanged because it is a required check), `scan-web` (`Build and scan web image`), `push-api` (`Push API image`, needs `scan-api`), `push-web` (`Push web image`, needs `scan-web`, pushes `brushka-web`). Permissions, conditions, and tags as today.
- [ ] **Step 3: Check the syntax** with `docker run --rm -v "${PWD}:/repo" -w /repo rhysd/actionlint:latest`. Expected: no output. The first real run is the PR; a critical finding in the web image goes to the owner, never into the ignore file.
- [ ] **Step 4: Commit** `ci: Build, scan, and push the panel host image`.

### Task 10: Documentation and final checks

**Files:**
- Modify: `docs/architecture/decisions/0016-web-panel-bff.md`, `docs/architecture/decisions/0018-azure-container-apps-shared-vm-postgresql.md` (the exception, with a link to ADR-0016), `docs/architecture/overview.md`, `docs/architecture/security-and-privacy.md`, `docs/architecture/deployment.md`, `docs/architecture/cost-model.md`, `docs/operations/server-development.md`, `.agents/rules/deploy.md`, `.agents/rules/tests.md`, `docs/backlog/epics/E09-web-panel.md`, `docs/backlog/epics/E01-platform.md`

- [ ] **Step 1: Write what the spec lists** under "Documentation to change". ADR-0016 gets a section "Session keys" (storage, rotation, the owner's exception of 2026-12-27 and its reason, start and refresh without Key Vault, accepted limit of the first 2 minutes, rejected approaches), the two health rows in the HTTP contract, and `SessionKeys` in the folder table. The emergency step stands in `docs/operations/server-development.md`, in the section on the panel host, and `security-and-privacy.md` section 6 links to it. In `deployment.md` the resource group rows get the second managed identity.
- [ ] **Step 2: Backlog.** E09-F11-S02: status `Done`, notes with the manual checks and their date, and that `Build and scan web image` must become a required check. E01-F05: the notes the spec lists.
- [ ] **Step 3: Compare every new code comment with ADR-0016** and delete what it already says (`csharp-style.md`, Comments).
- [ ] **Step 4: Final checks** from `src/`, each without warnings or failures: `dotnet build web.slnf`, `dotnet test --solution web.slnf`, `dotnet test --project tests/fitness/Brushka.ArchitectureTests/Brushka.ArchitectureTests.csproj`, `dotnet csharpier check .`, `dotnet test --project tests/fitness/Brushka.QualityTests/Brushka.QualityTests.csproj`.
- [ ] **Step 5: Commit** `docs: Record the panel host container and its session keys`.
