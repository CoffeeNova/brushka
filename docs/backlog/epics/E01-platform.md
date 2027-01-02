# E01 Platform foundation

Goal: a repository, build, and hosting platform that one developer and AI agents can work in safely, within 15 euros per month for preprod and prod ([ADR-0035](../../architecture/decisions/0035-docker-compose-servers.md)).

Architecture: [overview](../../architecture/overview.md), [deployment](../../architecture/deployment.md), [cost model](../../architecture/cost-model.md).

| ID | Feature | Description | Release | Priority | Depends on |
|---|---|---|---|---|---|
| E01-F01 | Solution skeleton | `.editorconfig`, solution and project structure per the repository layout, module skeletons, shared projects, architecture tests that enforce module boundaries, AGENTS.md commands | MVP | Must | |
| E01-F02 | Load test of the server | Simulated load of 10 families on a server of the type of prod for at least 3 days; record CPU, memory, disk, and latency in the cost model; must finish before prod is created | MVP | Must | E01-F05, E01-F06, E11-F01, E06-F06, E09-F11 |
| E01-F03 | Local development environment | Docker Compose for dev, one-command start, Windows client pointing to local API | MVP | Must | E01-F01 |
| E01-F04 | CI pipeline | Build, unit and integration tests (Testcontainers), formatting check, code inspection gate, vulnerability scan, multi-arch images to GitHub Container Registry, OpenAPI contract check | MVP | Must | E01-F01 |
| E01-F05 | Servers | One Linux server per environment with Docker Compose from `deploy/server/` (ADR-0035): reverse proxy with TLS, PostgreSQL, Zitadel, `web`, `api`, and jobs. First `dev` in Azure on demand, then `preprod` at a host in the EU before the family beta, then `prod` before the first external family joins, after E01-F02-S01, never earlier | MVP | Must | E01-F04 |
| E01-F06 | Deployment pipeline | CD workflow with GitHub environments and one restricted SSH key each, `migrate` before the app update, `cleanup` updated before `api` and rolled back after it (ADR-0031), switch without a visible pause, smoke test, promotion of the same tag from preprod to prod with owner approval, rollback by image tag without down migrations (ADR-0002); `web` and `api` deploy and roll back independently (ADR-0017) | MVP | Must | E01-F04, E01-F05 |
| E01-F07 | Backups and restore | Nightly encrypted dump of our database and of Zitadel's, stored at another provider in the EU, fully gone within 21 days; monthly restore test, never into a running environment; offline copy of Zitadel's masterkey: without it parents and PCs cannot sign in after a loss | MVP | Must | E01-F05, E02-F05 |
| E01-F08 | Observability | Alerts to the owner from outside the server (uptime, jobs, disk, memory, certificates), OpenTelemetry SDK with the exporter chosen in the host composition, structured logs without personal data, client error reports endpoint | MVP | Must | E01-F06 |
| E01-F09 | Operations runbooks | Operate and rebuild a server, rotate secrets, move to another host, account recovery support process (E01-F09-S03, written before the closed beta) | MVP | Should | E01-F06, E01-F07 |

Notes on E01-F05: the notes collected from other stories are now the criteria of E01-F05-S02 to E01-F05-S06. The stories were rewritten on 2027-01-02, when [ADR-0035](../../architecture/decisions/0035-docker-compose-servers.md) replaced Azure Container Apps.

Notes on running two or more `api` replicas (from E04-F01-S02, owner decision of 2026-12-22): move the rate limit counters to a store shared by all replicas before adding the second one. All limits are in memory per instance (pairing start, poll, preview, confirm, and device client reports), so N replicas allow up to N times each limit. No story is needed while prod runs one replica ([scaling stages](../../architecture/deployment.md#6-scaling-stages)).

Notes on E01-F03: E01-F03-S03 (Dev seed data, a `seed-dev` host command) was dropped before implementation (owner decision of 2026-12-23); the ID is not reused. It predates [ADR-0024](../../architecture/decisions/0024-external-identity-provider.md): parents sign in at Zitadel, so rows in our database alone give no usable parent, and the API should not get code that creates people at the provider only for development. If creating a test parent by hand slows down the panel work (E09), plan a development script next to `deploy/compose/scripts/zitadel-bootstrap.cs` instead.

## Stories

### E01-F01-S01 Repository basics
Milestone: M0 | Status: Done | Depends on: none

Repository files every later story relies on.

Notes: the CSharpier check in CI is wired by E01-F04-S03. A repository `nuget.config` limits package sources to nuget.org, so machine-level feeds never affect the build.

Acceptance criteria:
- `LICENSE` with the full AGPL-3.0 text ([ADR-0011](../../architecture/decisions/0011-license-agpl.md)); `README.md` with project summary, license, and links to `docs/` and `AGENTS.md`.
- `CONTRIBUTING.md`: contributions under AGPL-3.0-or-later with DCO sign-off (`Signed-off-by`), link to the dependency license rules.
- `.editorconfig` (C#, XAML/AXAML, Razor, JSON, YAML, Markdown, Bicep), `.gitignore`, `.gitattributes` (LF for scripts and YAML, CRLF not forced).
- `global.json` pins the .NET 11 SDK feature band ([ADR-0012](../../architecture/decisions/0012-dotnet-11-csharp-15.md)); `Directory.Build.props` enables nullable, implicit usings, analyzers, `TreatWarningsAsErrors`; `Directory.Packages.props` enables central package management.
- `.config/dotnet-tools.json` pins CSharpier; `.csharpierrc` sets `printWidth: 120`; `dotnet tool restore` followed by `dotnet csharpier check .` passes and runs in CI ([csharp-style.md](../../../.agents/rules/csharp-style.md)).
- `dotnet build` of the empty solution succeeds on Windows and Linux.

### E01-F01-S02 Server solution structure
Milestone: M0 | Status: Done | Depends on: E01-F01-S01

Acceptance criteria:
- Projects per [ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md): API host; building blocks `Domain` (including `IError` and shared error records), `Contracts`, `Application`, `Infrastructure`, `Api`; for each module (Identity, Families, Devices, Policies, Usage, Security, Notifications, Realtime) only the layers it needs among `Domain`, `Application`, `Infrastructure`, `Api`, `Contracts`; `Shared/Contracts`. Solution folders mirror directories; `server.slnf` builds on Linux.
- Tests under `tests/` mirror modules: one unit test project and one integration test project per module.
- Each module exposes a registration entry point (services, endpoints, its own `DbContext` with its own PostgreSQL schema) called by the host.
- Mediator source generator wired in the host; a sample command in one module passes through the logging and transaction behaviors (test). The two open points of ADR-0014 (internal handlers across assemblies, error detection in the transaction behavior) are resolved and the outcome recorded in the ADR.
- Generic `IRepository<T>`, `IReadRepository<T>`, and `IUnitOfWork` implemented in `BuildingBlocks` with Ardalis.Specification and an evaluator without `IgnoreQueryFilters`; integration test against PostgreSQL.
- API serves `/health/live` (process up) and `/health/ready` (database reachable); integration test covers both.
- Configuration bound from environment variables only; startup fails fast with a clear message when a required setting is missing (tested).

Notes:
- Realtime has only `Application` and `Api` (no tables, no callers). Module test projects start empty; `tests/Directory.Build.props` ignores the zero-tests exit code.
- `Devices/Diagnostics/Ping` is a sample command for the pipeline tests; remove it with the first real Devices slice and move its tests to that slice.
- Domain events use an own dispatcher (`IDomainEventHandler<TEvent>`), not Mediator; see the resolved open points in ADR-0014.
- Linux verification needs Docker access for Testcontainers: `docker run --rm -v "${PWD}:/src" -v /var/run/docker.sock:/var/run/docker.sock -e TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal -w /src mcr.microsoft.com/dotnet/sdk:11.0 sh -c "dotnet tool restore && dotnet csharpier check . && dotnet build server.slnf && dotnet test server.slnf"`.

### E01-F01-S03 Shared and Windows project structure
Milestone: M0 | Status: Done | Depends on: E01-F01-S01

Acceptance criteria:
- Projects: `Shared/Policy`, `Shared/Theming`, the Windows client layers per [ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md) (`Brushka.Windows.Domain`, `.Application`, `.Infrastructure`, `.Contracts`, `.Service` as host, `.Agent` with Avalonia), `Web/Panel` (Blazor WASM). Shared libraries and the panel have one test project each; the Windows client has `Brushka.Windows.UnitTests`, `Brushka.Windows.IntegrationTests`, and `Brushka.Windows.Agent.UnitTests`.
- `Windows.Infrastructure`, `Windows.Service`, and `Windows.Agent` target `net11.0-windows`; `Windows.Domain`, `Windows.Application`, and `Windows.Contracts` target `net11.0` so their tests run on Linux. The Agent references only `Windows.Contracts` and `Shared.Theming`.
- Solution filters: `server.slnf` (server and shared), `linux.slnf` (everything that builds on Linux), `windows.slnf` (shared and Windows client). `linux.slnf` and `server.slnf` build on Linux without Windows projects.
- The service host and the agent start; the panel publishes.

Notes:
- The structure mirrors server modules so that server and client code read the same way (owner decision, recorded in ADR-0014).
- The .NET 11 `blazorwasm` template uses `Microsoft.AspNetCore.Components.Gateway` (MIT) instead of the dev server package; E09-F11-S01 removed it, because the panel host serves the panel. The panel skeleton has no CSS, sample pages, or `HttpClient` registration; E09 and E10 add them.
- Agent and panel test projects use plain NUnit. bUnit or Avalonia headless testing is added with the first component (see ADR-0012 on `Avalonia.Headless.NUnit` and NUnit 5).
- Linux verification: `docker run --rm -v "${PWD}:/src:ro" -v /var/run/docker.sock:/var/run/docker.sock -e TESTCONTAINERS_HOST_OVERRIDE=host.docker.internal mcr.microsoft.com/dotnet/sdk:11.0 sh -c "mkdir /w && cd /src && tar --exclude=bin --exclude=obj --exclude=TestResults --exclude=.git -cf - . | tar -xf - -C /w && cd /w && dotnet tool restore && dotnet csharpier check . && dotnet build linux.slnf && dotnet test linux.slnf"`. Copying into the container keeps Windows `obj` folders out of the Linux build.

### E01-F01-S04 Architecture tests and code inspection
Milestone: M0 | Status: Done | Depends on: E01-F01-S02, E01-F01-S03

Acceptance criteria:
- Tests fail on every rule in the Enforcement section of [ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md) (layer dependencies inside a module, references to another module other than its `Contracts`, `Api` using `Infrastructure` outside `Bootstrap`, `IgnoreQueryFilters` in specifications, Mediator handlers referenced outside their module, Windows client layer rules), when `Shared` references `Server`, `Web`, or `Windows`, or when the Agent references anything except `Windows.Contracts` and `Shared.Theming`.
- A deliberately broken reference in a test fixture proves each rule fails.
- Code inspection gate ([ADR-0015](../../architecture/decisions/0015-code-inspection.md)): `JetBrains.ReSharper.GlobalTools` is pinned in `.config/dotnet-tools.json`; `tests/Brushka.QualityTests` runs `inspectcode` on `Brushka.slnx` and fails on any warning or error, listing rule, file, and line; the SARIF reader is unit-tested (levels, location mapping, empty and broken reports); a deliberately planted violation makes the gate fail.
- The solution passes the gate: no warnings or errors. ReSharper rule settings live in `.editorconfig`.
- The definition of done in [workflow](../../../.agents/workflow.md) and the agent rules require the gate.

Notes:
- `tests/Brushka.ArchitectureTests/` (`net11.0`) is in `linux.slnf` and `server.slnf`, not in `windows.slnf`. Reference rules read every `src/**/*.csproj` (so Windows projects are covered on Linux); code rules use ArchUnitNET 0.13.5 (Apache-2.0) on the server assemblies. Projects and modules are discovered, never listed, and an unclassified project under `src/` fails a test.
- Reference rules are tested against the real project graph plus one planted change; code rules against fixture types under their own namespace roots (`Brushka.ArchitectureTests.Fixtures`, `.QueryFilterFixtures`, `.HandlerFixtures`).
- `IgnoreQueryFilters` is banned in all server code without exemption. The story of the first cross-family job updates ADR-0014 and adds a narrow exemption.
- Agents must not change or weaken these tests without a new or updated ADR; see [ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md) Enforcement.
- Beyond the listed rules: types must live in the namespace of their layer assembly (namespace-based rules cannot be dodged), and `Api` may not use `BuildingBlocks.Infrastructure` either.
- Gap closure after a mutation review: real-graph tests fail when the graph lacks the project kinds a rule checks; module `Contracts` projects may not reference any package or framework; handlers outside a module are documented as unchecked. Each new test was verified by a mutation of the rule code in a scratch copy.
- `tests/Brushka.QualityTests` is in `Brushka.slnx` only, not in any `.slnf`, because one run takes one to two minutes (it builds the solution, then inspects it). Run it with `dotnet test --project tests/Brushka.QualityTests/Brushka.QualityTests.csproj`. CI runs it in the `Code inspection` job (E01-F04-S06).
- Cleanup done to reach zero findings: redundant braces and `record class` removed, `AuditInterceptor` rewritten without an `else if` chain (IDE0011 and RemoveRedundantBraces contradicted each other), `NotAccessedPositionalProperty.Global` switched off (positional records are the standard for DTOs, errors, and events), `CheckNamespace` off for architecture-test fixtures, `PartialTypeWithSinglePart` off for `*.axaml.cs`. Cosmetic edits in `tests/Brushka.ArchitectureTests/` do not change what the rules check.

### E01-F01-S05 Agent commands
Milestone: M0 | Status: Done | Depends on: E01-F01-S02, E01-F01-S03

Acceptance criteria:
- `AGENTS.md` "Commands" lists tool restore, build, test, and format. [Local development](../../operations/local-development.md) lists start dev environment, run API locally, and run Windows service in console mode; `AGENTS.md` links to it.
- Each listed command was executed successfully on a clean clone.

Notes:
- Commands are plain `dotnet` and `docker` CLI calls, no wrapper scripts. Lines that set environment variables are given for bash and PowerShell, because the API reads configuration only from environment variables.
- The dev environment is an interim `docker run` of `postgres:18-alpine` (the integration test image) with trust authentication, published on `127.0.0.1` only, so no password or secret is in the repository. E01-F03-S01 replaces it with the compose stack.
- Verified on Linux only (owner decision): a fresh `git clone` in `mcr.microsoft.com/dotnet/sdk:11.0` on Docker Engine in WSL2 ran tool restore, build and test of `server.slnf` and `linux.slnf` (integration tests against PostgreSQL included), the architecture tests, and `csharpier check` and `format` (no changes). The dev database started with the documented command and the API, run with the documented bash lines in a container sharing the database's network, answered 200 on `/health/live` and `/health/ready`.
- Not verified on a clean clone (owner decision): the Windows-only commands (`Brushka.slnx` build, `windows.slnf` tests, the Windows service), the PowerShell variant of the API lines, and the inspection gate (unchanged since E01-F01-S04). The Windows service runs as a console process through `dotnet run` today; E01-F03-S04 adds `--console` and updates the command (`--console` was delivered by E06-F01-S01 instead).
- Testcontainers needs a Linux Docker engine. Running integration tests from Windows against Docker Engine in WSL2 (without Docker Desktop) needs `DOCKER_HOST` set up; E01-F03-S01 documents it.
- After review (owner decision): only the commands needed in almost every coding task stay in `AGENTS.md`, which is loaded into every agent session. Dev environment and run commands moved to `docs/operations/local-development.md`, which agents read on demand. The commands themselves did not change.

### E01-F01-S06 Global exception handler
Milestone: M1 | Status: Done | Depends on: E01-F01-S02

The host turns every unhandled exception into one log record and a generic `500` response, as [csharp-style.md](../../../.agents/rules/csharp-style.md) assumes ("the global exception handler logs and returns 500").

Acceptance criteria:
- The host registers one exception handler (`AddExceptionHandler` and `UseExceptionHandler`, [handle errors](https://learn.microsoft.com/en-us/aspnet/core/fundamentals/error-handling-api)); an unhandled exception in an endpoint returns `500` with `application/problem+json` and no exception type, message, or stack trace in the body, in every environment (test).
- The exception is logged once, at error level, with a structured template and the request's trace ID; no request body or personal data (test with a captured logger).
- A client that disconnected (`OperationCanceledException` with the request aborted) is not logged as an error (test).

Notes:
- Found in E02-F01-S01, where two concurrent registrations of the same new email produce a `500` with ASP.NET Core's default logging. `RegistrationLoggingTests` now runs in the Testing and Production environments, and the test workaround for `TestServer` rethrowing the exception is gone.
- `UnhandledExceptionHandler` (`IExceptionHandler`) lives in the host (`Brushka.Host/ErrorHandling/`), not in `BuildingBlocks.Api`, because only the host needs it. It logs `Unhandled exception in {Method} {Route}, trace {TraceId}` with the exception attached. `Route` is the endpoint's route pattern, never the raw path or query string, which could carry personal data.
- The `500` body has status, the framework's default title and type, and `traceId` (owner decision), the same value as `{TraceId}` in the log. A client whose `Accept` header excludes JSON gets an empty `500` (the problem details writer declines). In Development the handler runs before the developer exception page, so the page never shows (tested).
- "Logged once" means one record from the handler; EF Core's own error records for a failed command are out of scope (owner decision). `ExceptionHandlerMiddleware` skips its own error record when an `IExceptionHandler` returns `true`, the default of [`ExceptionHandlerOptions.SuppressDiagnosticsCallback`](https://learn.microsoft.com/en-us/dotnet/api/microsoft.aspnetcore.builder.exceptionhandleroptions.suppressdiagnosticscallback); a test asserts exactly one error record.
- Client disconnect needed no code: the framework handles an `OperationCanceledException` of an aborted request before it calls the handler. The test was checked by a temporary mutation (an `InvalidOperationException` after the abort made it fail).
- Tests replace the Identity port `IParentAccounts` with a substitute that throws, so the request runs through the real endpoint and Mediator pipeline. Substituting `IMediator.Send` was dropped: NSubstitute setup on a `ValueTask` return fails the build with CA2012.

### E01-F01-S07 Package rules for Windows client layers
Milestone: M2 | Status: Todo | Depends on: E06-F05-S01

The architecture tests restrict packages only for server layers. Add the same kind of rules for the Windows client layers, so a package cannot land in the wrong layer.

Acceptance criteria:
- Architecture tests fail when `Brushka.Windows.Domain` references Mediator, EF Core, or any other framework package; when `Brushka.Windows.Application` references EF Core, SQLite, or `Mediator.SourceGenerator`; when any project other than `Brushka.Windows.Service` references `Mediator.SourceGenerator`.
- Each rule has fixtures that break it on purpose; the ADR-0014 Enforcement section lists the new rules.

Notes: written after E06-F05-S01 so the rules reflect the packages the client really uses (EF Core, SQLite, Serilog, Mediator).

### E01-F01-S08 Polly license and usage check
Milestone: M1 | Status: Done | Depends on: none

The story started from a report that Polly was moving toward commercial licensing. The check did not confirm it: the license stays BSD-3-Clause, and a new maintenance fee does not cover transitive use. Record the facts, keep the package, and limit where Polly may appear ([ADR-0025](../../architecture/decisions/0025-outbound-http-api-client.md), Package and licenses).

Acceptance criteria:
- The license and fee terms of the Polly versions that `Microsoft.Extensions.Http.Resilience` can pull in are checked against primary sources and recorded with links in ADR-0025.
- `Microsoft.Extensions.Http.Resilience` and the server resilience code stay. Polly types are named only in the HTTP client folders listed in ADR-0025. The resilience tests of ADR-0025 stay green without edits.
- Architecture tests fail when a project under `src/` references a Polly package directly or adds a global `Using` for it, or when code outside those folders names `Polly`; planted violations prove it.
- The ban on `Microsoft.Extensions.Http.Resilience` in the Windows client is lifted in [ADR-0029](../../architecture/decisions/0029-windows-client-server-connection.md).

Notes:
- Owner decisions of 2026-12-23: keep the package and the types inside the HTTP layer, over removing every Polly type or replacing the package (reasons in ADR-0025, Alternatives); lift the Windows ban now, but add the handler with the first real calls (E04-F01-S03, E06-F06-S02), because the startup check has no retries.
- Both rules were also checked by a temporary change of real files: a `PackageReference` to `Polly.Core` in a unit test project and `using Polly;` in `BuildingBlocksInfrastructureBootstrap.cs` each failed its test, then were reverted.
- Found while designing E01-F03-S04.

### E01-F01-S09 Transactional outbox for integration events
Milestone: M1 | Status: Done | Depends on: E04-F02-S01

Before this story, integration events were delivered in-process after commit, so a failure lost them ([ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md#events)).

Acceptance criteria:
- An event is stored in the transaction of the change that caused it.
- It is delivered right after commit and, after a failure, again by a scheduled job ([ADR-0022](../../architecture/decisions/0022-scheduled-jobs-as-container-jobs.md)) until it is handled (test with a failing handler and a simulated crash).
- Handlers are idempotent and get the family scope without a request caller.
- Delivered events are deleted.
- `ChildProfileRemoved` uses it first.
- A new ADR records the design, and ADR-0014 (Events) links to it.

Notes:
- Design: [ADR-0031](../../architecture/decisions/0031-transactional-outbox.md). Owner decisions of 2026-12-23: own code with one outbox table per publishing module; failed events are retried by the hourly `cleanup` without a limit and never dropped; one row per event, so a retry repeats every handler.
- `IIntegrationEventPublisher` is gone: a module declares its event with `AddIntegrationEvent` and `AddOutbox()`.
- `cleanup` now runs every job even when one fails, and exits non-zero afterwards.
- `Brushka.Host` gives its integration tests access to internal types, so the exit code and log records of `cleanup` are tested without a child process.
- Events lost before this story are not repaired. An event published by the previous release during a deployment can still be lost.

### E01-F01-S10 Time limit for the outbox retry job
Milestone: M3 | Status: Todo | Depends on: E01-F01-S09, E04-F01-S04

The `<schema>-outbox` job tries every stored event in one run without a time limit, although [ADR-0022](../../architecture/decisions/0022-scheduled-jobs-as-container-jobs.md) requires one for a job that works through a queue. With a large backlog or slow handlers it can use up the 30-minute replica timeout of `cleanup`, and the jobs after it do not run.

Acceptance criteria:
- The job stops at its time limit, checked between events. The remaining events stay stored, and a later run delivers them (test).
- The jobs after it still run when the limit is reached (test).
- Reaching the limit is not a failure. A run with failed deliveries still ends as failed, also when it reached the limit (test).
- Events left when the limit is reached are logged as a Warning with their count and oldest age, without personal data (test).
- Old events that keep failing slowly do not keep newer events from being tried in every run (test).
- [ADR-0031](../../architecture/decisions/0031-transactional-outbox.md) and [deployment](../../architecture/deployment.md) describe the limit.

Notes:
- Proposed limit: 10 minutes, to confirm in design. Every module has its own outbox job, so decide whether the limit is per job or shared by all of them: with several publishing modules, limits per job can add up to more than the replica timeout.
- The job reads the oldest events first, so a limit alone would let slow failing events use up every run. Decide the order in design, for example by `failed_attempts` first. Delivery order is not guaranteed today (ADR-0031).
- The limit does not interrupt a single handler that hangs. Only the replica timeout covers that; decide whether this is enough.
- Keep the replica timeout at 30 minutes: a longer one only delays the detection of a hung run.
- Do this before the `cleanup` job runs in production (E01-F05).

### E01-F01-S11 Architecture test for the member order
Milestone: M1 | Status: Done | Depends on: E09-F11-S01

The member order in [csharp-style.md](../../../.agents/rules/csharp-style.md) (Types and members) is clear, but nothing checks it, so reviews keep finding the same violations.

Acceptance criteria:
- An architecture test fails when a type under `src/`, test projects included, breaks the member order of the rule, and names the file, line, and member. Generated code is exempt.
- Fixtures that break the order on purpose prove each part of the rule: fields, constants, constructors, public members, private members, nested types, and P/Invoke declarations.
- Existing violations are fixed by moving members only, without a change in behavior.
- `csharp-style.md` says that the order is checked by this test, and the ADR-0014 Enforcement section lists it.

Notes:
- Proposed in the review of pull request #67 and approved by the owner on 2026-12-25.
- Moving members touches many files, so do it when few other branches are open.
- Owner decisions of 2026-12-25: all members that are not `private` form one group without an order inside it; the groups are never marked with comments or `#region`; Roslyn is added to the architecture test project.
- Owner decision of 2026-12-26: constants stand before fields, as is usual in C#. The rule had it the other way round until this story.
- `Locale` needed more than a move: its lookup table read the property `Default`, which would still be `null` with the fields first. The default locale now has its own field, as the other locales do.

### E01-F01-S12 Remove duplicated server code
Milestone: M1 | Status: Done | Depends on: E05-F02-S01

The same mapping, registration, and endpoint code is repeated in several server modules. One shared helper for each makes a new aggregate or endpoint shorter to write and keeps the modules alike. The behavior does not change.

Acceptance criteria:
- The table name, key, and ignored domain events of an aggregate are mapped by one helper, and both repositories of an aggregate are registered by one call. `EfRepository` and `EfReadRepository` share their query methods.
- The limit columns of `ChildPolicy` and `ChildPolicyVersion` are mapped by one helper.
- Validation problems and the `401` and `403` response metadata of endpoints come from `Brushka.BuildingBlocks.Api`.
- The check that a child belongs to the family of the request has one implementation (tests with another family).
- The EF Core models have no pending changes, no migration is added, and `brushka-api-v1.json` does not change.

Notes:
- Owner decision of 2026-12-25: one pull request, and nothing doubtful. Left as they are: the advisory lock ports of the modules, the synchronous `SaveChanges` path of `ModuleDbContext`, and the bearer setup of parents and devices.
- The seven-day limit mappings of the API and of the stored JSON stay separate on purpose: the API contract and the stored format change independently.
- `Devices/Diagnostics/Ping` stays, although E01-F01-S02 planned to remove it by now: architecture tests name its handler, so removing it needs an ADR update.

### E01-F01-S13 Rename the product to Brushka
Milestone: M1 | Status: Done | Depends on: E01-F01-S11, E01-F01-S12

The product is called Brushka, with the domain `brushka.com`. The old name Game Over disappears from the repository, the code, and everything a user, developer, or operator sees. The behavior does not change.

| Old | New | Used for |
|---|---|---|
| `Game Over` | `Brushka` | Product name in texts, emails, page titles, the Windows service display name |
| `GameOver` | `Brushka` | Namespaces, projects, solution, folders, MSBuild names, Windows service name, Zitadel project and organization |
| `gameover` | `brushka` | Databases, images, compose project, claims, cookie, User Secrets IDs, files, Azure resource groups in the docs |
| `GAMEOVER` | `BRUSHKA` | Upper-case variants in tests |
| `game-over` | `brushka` | GitHub repository and its links |

Acceptance criteria:
- A case-insensitive search for `game[-_ .]?over` in tracked file contents and paths finds nothing except the places listed in the new ADR: the ADR itself and this story.
- A new ADR records the product name, the code name `Brushka`, and the table above. ADR-0014, the overview, and `AGENTS.md` use the new name.
- Projects and folders are moved with `git mv`, so file history stays traceable. The architecture tests change only in names: no rule, exemption, or fixture is added, removed, or weakened.
- Existing EF Core migrations keep their IDs and their `Up` and `Down` code. Only namespaces and entity type names in the migrations, designer files, and snapshots change. No model has pending changes, and no migration is added.
- The API contract is `brushka-api-v1.json`. A comparison with the last `gameover-api-v1.json` shows only the new title.
- Parent, device, and claim forgery tests pass with the claims `brushka_*` and the identity types `Brushka.Parent` and `Brushka.Device`.
- Emails in all seven languages and the panel show Brushka (tests of the subjects and the sender name).
- The Windows service installs, starts, and uninstalls under the name `Brushka`, with the folder `%ProgramFiles%\Brushka`, the database `brushka.db`, and the Event Log source `Brushka.Windows.Service` (checked on the test VM).
- On a machine without earlier state, the documented setup of the dev stack works, and a parent can sign in to the panel. The server e2e tests pass.
- Build, tests, formatting, the inspection gate, and all CI workflows pass. The image is published as `brushka-api`.
- The GitHub repository is `brushka`, and links in the docs point to it.

Notes:
- Owner decision of 2026-12-26: rename everything, the code included. No trademark is registered. A search in TMview, USPTO, and the WIPO Global Brand Database on that day found no mark with this name in classes 9 and 42; repeat it before the public launch.
- No compatibility code: there is no production, no Azure environment, and no installed client outside development. Do this before E01-F05 creates resources and before the first MSI (E12), because afterwards the names of databases, resource groups, and the Windows service need a migration.
- Development state is created again, not migrated. Before switching to the new code, uninstall the Windows service with the old `dev-install.cs`, because the new one does not know the old name. The new compose project does not see the old volumes, so the development database and the Zitadel users start empty. The owner confirms before old volumes are deleted. User Secrets need a new run of the Zitadel bootstrap.
- The new session cookie name signs everyone out once.
- `build/check-openapi-breaking.sh` finds no document under the new name on `main` and passes with "nothing to compare" in this pull request. Compare the two files by hand; the check works again after the merge.
- `Brushka` sorts before `Microsoft` and `System` and is one letter shorter than `GameOver`, so CSharpier and the `using` order change many lines. Keep hand edits apart from the mechanical rename to make the review possible.
- The integration event names (`families.child-profile-removed`, `devices.child-account-unmapped`) do not contain the product name and stay ([ADR-0031](../../architecture/decisions/0031-transactional-outbox.md)).
- About 1,400 tracked paths change, so do this while no other story branch is open, and start no other story until it is merged.
- Owner steps, right after the merge: rename the repository on GitHub, run `git remote set-url origin https://github.com/CoffeeNova/brushka.git`, and delete the old image package `gameover-api`. GitHub redirects the old address as long as no new repository takes the name `game-over` ([renaming a repository](https://docs.github.com/en/repositories/creating-and-managing-repositories/renaming-a-repository)). Renaming the local folder is optional; run `git worktree repair` in it afterwards. Rename the test VM to match the docs: `Rename-VM gameover-win11 brushka-win11`.
- Out of scope: DNS records, custom domains, a logo, and a visual identity.
- Files were moved by a one-off script instead of `git mv` (owner decision). Git stores no renames, so the history is the same: every moved path is recorded as an exact rename.
- CSharpier changed only a few files. The search of the first criterion does not match abbreviations and patterns of the old name. Three were fixed by hand: the regular expression `Game ?Over` in the service host checklist, the Windows short file name in a test of the leftover agents, and a temporary folder prefix in an architecture test.
- Checked by hand: a parent registered and signed in to the panel on a dev stack without earlier state, the sender and the page title and heading show Brushka, the `manual-test` tooling, and the full server e2e suite locally. The session cookie name was not read in the browser; the panel host integration tests assert it.
- Checked on the test VM: install, names, `brushka.db`, the Event Log source, one agent for a signed-in child, start and stop (service host case 1), uninstall and purge. The other cases of the Windows checklists were not repeated.
- Not checked in this branch: the pull request checks, the manual `Server e2e` workflow, and the published image name `brushka-api`.

### E01-F01-S14 One code style across the server, the Windows client, the panel host, and the panel
Milestone: M1 | Status: Done | Depends on: E09-F01-S03

The four parts of the product name the same things in slightly different ways, because the rules leave some choices open. The rules get these choices, and the existing code follows them once. The code stays separate in each part ([ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md), [ADR-0016](../../architecture/decisions/0016-web-panel-bff.md), [ADR-0029](../../architecture/decisions/0029-windows-client-server-connection.md)). The behavior does not change, except for the final period of some log messages.

Acceptance criteria:
- `csharp-style.md` has these conventions: a `TimeProvider` field is `_time`, a `DbContext` field `_context`, an `IServiceScopeFactory` field `_scopes`; a constructor that assigns a field has a block body; a log message ends with a period, except when a stack trace is its last value; `static readonly` fields stand before instance fields. It also says that error records of the Windows client do not implement `IError`.
- Existing violations are fixed, in test projects too.
- `UnknownTimeZoneOfFamilyError` is renamed to `UnknownFamilyTimeZoneError`, like the error of Policies.
- The result of `Send` is `ApiResponse` in the Windows client and `ApiResponse<T>` in the panel, and its success case is `ApiReplied` and `ApiReplied<T>`. `ApiContent` means the body of a request only, as on the server.
- Failures in unions of the Windows client end with `Error` ([ADR-0013](../../architecture/decisions/0013-expected-errors-as-unions.md)): `ApiUnavailableError`, `ServerUnreachableError`, `RedirectionGuardUnavailableError`, and `ServiceUnavailableError` of the agent.
- `ApiReplied` of the Windows client carries an `HttpStatusCode`. The logged status stays a number (test).
- Existing tests change only in names, never in what they expect. The one exception is the type of the status in `ApiReplied`, with the same value.
- Not changed: configuration keys and defaults, log levels and placeholder names, operation names, the order of service registrations and middleware, `brushka-api-v1.json`, the agent channel messages, and the database models (no pending changes, no new migration).

Notes:
- Owner decision of 2026-12-29: the story was cut down from four parts. No architecture tests for these conventions: the violations were few and harmless, so the tests would cost more than they save. Review checks the conventions.
- Dropped in the same decision: splitting the startup code of the API host and other long bootstrap methods, one helper for options validation, and moving EF configurations. This changes working code whose registration order has few tests, for little gain.
- Moved: source-generated JSON of the panel to E09-F07-S01, the checks of the panel host to E09-F11-S03.
- Where a union is declared stays open: both places (own file, next to its command or interface) are fine.
- `ServiceUnavailableError` of the panel keeps its name: it also stands for a `503` answer with details, so it is not the same as `ApiUnavailableError`.
- Do it before E04-F01-S03 and E09-F07-S01: they add callers of the API clients, which makes the renames larger.

### E01-F02-S01 Load test of the server
Milestone: M3 | Status: Todo | Depends on: E01-F05-S10, E01-F06-S01, E01-F08-S03, E11-F01, E06-F06-S01, E09-F11-S02

Show that a server with 2 vCPU and 4 GB carries 10 families before prod is created ([ADR-0035](../../architecture/decisions/0035-docker-compose-servers.md)).

Acceptance criteria:
- A load script runs outside the server for at least 3 days and simulates 70 SignalR connections, a sync every 5 minutes per device, token requests of the PCs, and panel requests of parents.
- Recorded in `docs/architecture/cost-model.md` section 3: CPU and memory per container at the peak, CPU time taken by other customers (steal), disk growth per day, and p95 latency of the API.
- One run of `backup` and one deployment happen under load without failed requests beyond the restart.
- Limits: no container is killed for memory, p95 of the API stays below 500 ms, at least 500 MB of memory stay free. If one is missed, the owner decides about a larger server type.
- The result for the double load is recorded too, so that the next limit is known.

Notes: the script lives in the git-ignored `.scratch/`; only the findings are committed ([ADR-0021](../../architecture/decisions/0021-repository-layout.md)). The limits are proposals and can be changed by the owner. The test uses its own families and removes them, and it does not run while the owner's family depends on `preprod`; if the host bills by the month, run it on `preprod` before the family beta starts.

### E01-F03-S01 Development compose stack
Milestone: M0 | Status: Done | Depends on: E01-F01-S02

Acceptance criteria:
- `deploy/compose/docker-compose.dev.yml` starts PostgreSQL, a local mail catcher (OSI-licensed, for example Mailpit), and optionally the API and Caddy.
- One documented command starts the stack; the API connects to the database; emails sent in dev appear in the mail catcher UI.
- The compose command replaces the interim dev database `docker run` command in [Local development](../../operations/server-development.md) (E01-F01-S05).
- Windows machine setup is documented for both Linux engine options: Docker Desktop, and Docker Engine in WSL2 with `DOCKER_HOST` set so that Testcontainers and the `docker` CLI on Windows reach the engine in WSL2. Integration tests run from Windows (`dotnet test` in PowerShell) pass with each option.

Notes:
- The stack is PostgreSQL 18 (`postgres:18-alpine`, the integration test image) and Mailpit v1.34.1 (MIT), both pinned by multi-arch index digest, published on `127.0.0.1` only, with memory limits. PostgreSQL keeps trust authentication, so no secret is in the repository.
- API and Caddy are not in the compose file (owner decision, temporary): the API runs with `dotnet run` for debugging and hot reload. The API image comes with E01-F04-S05, Caddy with the deploy stories. E01-F04-S05 added `migrate` and an `api` service (profile `api`) built from the image; all services are meant to run in containers eventually (owner).
- The API has no email sending yet (E02-F01-S02), so email was verified with a `curl` SMTP message to `localhost:1025` that the Mailpit API then listed.
- Verified on Windows with Docker Engine in WSL2 only: stack start, API `/health/ready` 200 against it, Mailpit message, data kept by `down` and deleted by `down -v`, integration tests from PowerShell. Docker Desktop is documented but not verified (owner decision, to be checked on another machine).
- Testcontainers ignores the docker context and uses `npipe://./pipe/docker_engine` unless `DOCKER_HOST` is set (all host integration tests failed without it and passed with it), so the docs require `DOCKER_HOST` for the WSL2 option.

### E01-F03-S02 Migration runner
Milestone: M0 | Status: Done | Depends on: E01-F03-S01

Acceptance criteria:
- The API binary supports a `migrate` command that applies migrations of all modules and exits; running it twice is a no-op.
- The API never applies migrations at startup (test).
- Developers apply migrations with the documented `migrate` command ([Local development](../../operations/server-development.md)). The compose one-shot service moved to E01-F04-S05 (owner decision), because the API is not in dev compose and has no image yet.

Notes:
- `AddModuleDbContext` registers an `IModuleMigrator` per module; `migrate` validates options (`IAsyncStartupValidator`, since the web host is not started), runs the migrators in registration order, and exits without starting the web server. Exit codes: 0 success, non-zero on any failure, 2 for an unknown first argument (arguments starting with `-` pass through for `WebApplicationFactory` and `dotnet ef`).
- Each module with a database has an empty `Initial` migration (owner decision); `dotnet-ef` 11.0.0 is a local tool and `Microsoft.EntityFrameworkCore.Design` a private host reference (both MIT, transitive packages MIT). The Release publish output contains no design-time assemblies.
- EF Core 11 names migration classes `_<timestamp>_<Name>`, which CA1707 rejects; `.editorconfig` marks `src/server/modules/**/Data/Migrations/*.cs` as `generated_code` (owner decision).
- Migrations are backward compatible with the previous release (expand/contract), recorded in ADR-0002, `backend.md`, and `deployment.md` (owner decision).
- Two `migrate` runs started at the same time against one fresh database both exited 0: EF Core 11 locks each history table (`LOCK TABLE ... IN ACCESS EXCLUSIVE MODE`), so one applied all seven migrations and the other found nothing pending. No pending-model-changes warning was logged.
- Tests run the built host as a process (`dotnet exec Brushka.Host.dll migrate`), each against its own database in the shared Testcontainers PostgreSQL.
- Logging convention (owner decision, recorded in `csharp-style.md`): plain `ILogger` extension calls instead of hand-written `[LoggerMessage]` partial methods; `stbychkov.AutoLoggerMessage` 1.0.17 (MIT) generates the `LoggerMessage` code through interceptors and keeps CA1848 and CA1873 satisfied. `MigrateCommand`, `LoggingBehavior`, and `DomainEventInvoker` were converted and are no longer `partial`. The generator emits types into foreign namespaces, so the assembly namespace architecture rule got a narrow exemption for them (owner decision, ADR-0014 Enforcement).

### E01-F03-S04 Windows client against local API
Milestone: M1 | Status: Done | Depends on: E06-F01-S01

Acceptance criteria:
- The service runs in console mode (`--console`, delivered by E06-F01-S01) with a dev config pointing to the local API and logs whether the API is reachable; documented in [local development](../../operations/windows-service.md).

Notes: the dev config comes through `--environment Development` and `appsettings.Development.json`, or through the machine file, because environment variables are not read. Owner decisions: a reachability check on `/health/live` instead of a setting only, 30-second timeout, no value in the production `appsettings.json`, [ADR-0029](../../architecture/decisions/0029-windows-client-server-connection.md), documentation in `local-development.md` instead of `AGENTS.md`, Polly rule moved to E01-F01-S08. Manual results: `appsettings.Development.json` is in the build output and not in the publish output; the launch profile logged "reachable" against a local stub answering 200 on `/health/live` and "unreachable" with nothing listening on port 5080, and the service kept running; arguments after `--` replace the profile's `commandLineArgs` (documented). The run against the real API with the dev compose stack was not done. Owner decision in review: the story is the skeleton for client HTTP calls, so adapters go through one generic `IApiClient` per host (the server now, the identity provider later) that returns transport failures as a union instead of each adapter handling `HttpClient` itself (ADR-0029, decision 1).

### E01-F03-S05 M1 end-to-end scenario
Milestone: M1 | Status: Todo | Depends on: all other M1 stories

Acceptance criteria:
- The M1 acceptance scenario in [backlog README](../README.md) is written as a step-by-step manual test in `docs/operations/test-scenarios/m1-walking-skeleton.md` and passes on the Windows 11 test VM against the local dev stack (owner decision of 2027-01-01).

Notes: the server and panel parts of the path are written as e2e scenarios story by story ([catalog](../../operations/test-scenarios/e2e/README.md), E15) and automated there; Windows steps are covered only by this manual test. The same scenario runs against `dev` in E01-F06-S03.

### E01-F03-S06 API run profiles and local secrets
Milestone: M0 | Status: Done | Depends on: E01-F03-S02

Acceptance criteria:
- Committed launch profiles `Brushka.Host` and `migrate` start the API and the migration from Rider, Visual Studio, and `dotnet run` with no environment setup.
- The host reads .NET User Secrets only in `Development`, and environment variables override them (tests).
- Integration tests do not run the host in `Development` (test).
- [Local development](../../operations/server-development.md) documents the profiles and local secrets.

Notes:
- Design: [ADR-0019](../../architecture/decisions/0019-local-development-configuration.md).
- `WebApplicationFactory` sets the `Development` environment by default ([source](https://github.com/dotnet/aspnetcore/blob/main/src/Mvc/Mvc.Testing/src/webApplicationFactory.cs)), so `BrushkaFactory` uses `Testing` and turns on DI scope and build validation, which ASP.NET Core enables by default only in `Development`. `HostProcess` (tests that run the built host as a process) sets `ASPNETCORE_ENVIRONMENT=Testing` too, so a runner with `Development` in its environment does not pass the developer's secrets to the child (reproduced: with a user secret connection string and `Development`, `migrate` no longer reported the missing variable).
- Verified manually without a database: the default profile serves `/health/live` 200 on port 5080 and tries `localhost:5432`; the `migrate` profile runs `migrate`; a user secret connection string is used in `Development` and ignored in `Production` (startup fails with the missing-variable error); an environment variable overrides an invalid user secret.

### E01-F03-S07 Bruno API collection
Milestone: M0 | Status: Done | Depends on: E01-F03-S06

Acceptance criteria:
- A Bruno collection in OpenCollection YAML in `bruno/` with environments `local`, `dev`, and `prod`.
- Every `/api/v1` endpoint and both health endpoints have a request with a working example.
- `bru run` prints the status line and body of every response.
- Secrets only in the gitignored `bruno/.env`; `bruno/.env.example` is committed.
- [API requests](../../operations/api-requests.md) documents the app, the CLI, environments, secrets, and how to add a request; `backend.md` requires updating the request with every endpoint change.

Notes:
- The environment `preprod` was added later (owner decision of 2027-01-02).
- Only `local` can be verified; `dev` and `prod` hold `.invalid` placeholder URLs until E01-F05.
- Verified without a database with `@usebruno/cli@4.4.0`: `/health/live` 200, `/health/ready` 503, registration 500 (no database), each printed with status and body; `{{$timestamp}}` makes the registration email unique; `dev` fails with a DNS error and exit code 1; a `bruno/.env` stays untracked. Against a local stub server: a folder run, `--env-var baseUrl=...`, and an empty 202 body print correctly; a refused connection exits with 1; a run outside `bruno/` exits with 4. Verified by the owner with the dev stack running: registration 202 and `/health/ready` 200 on `local`.

### E01-F03-S08 Manual test tooling for agents
Milestone: M1 | Status: Done | Depends on: E01-F03-S07, E04-F02-S01, E01-F01-S09

An AI agent or the owner tests a server feature by hand through one entry point: the skill `manual-test` and the script `deploy/compose/scripts/dev-test.cs`.

Acceptance criteria:
- `dev-test.cs up` starts the needed part of the dev stack, a separate empty database, and the API of the current checkout, also from a worktree. The database `brushka` is not changed.
- The script creates verified parents with a family and simulated PCs without a browser, email, or a VM, and supports several of each for cross-family checks.
- The script runs requests of the Bruno collection with valid tokens and renews them itself. No token, key, or secret is printed.
- `dev-test.cs down` removes the API process, the database, and the Zitadel users it created, and stops only the services it started.
- The skill `manual-test` can be loaded by the model itself, links to the documents instead of repeating them, and describes how to provoke failures.
- An agent without earlier context runs a scenario with the skill alone.

Notes:
- Server only: Windows client checks stay on the test VM (E01-F03-S05 for the whole path).
- Replaces the need behind the dropped E01-F03-S03.
- The script has no automated tests (owner decision), like the other development scripts; it was checked by hand against the real stack on Windows. `Command`, `Report`, and `UserSecrets` moved from `zitadel-bootstrap.cs` to `deploy/compose/scripts/shared/`; the output of `apply` is the same as before.
- `up` and `down` hold the state lock until they finish, so that no other command creates a Zitadel user that `down` misses. `down` also takes the device IDs from `devices.pairings`, because the API creates the user of a PC before it stores the identity. It keeps the users of the PCs that `brushka` knows too, because after a copy of `brushka` into `brushka_test` they are the developer's own.
- `parent`, `fake-device`, and `bru` refuse to run when the recorded API is not running: another API on port 5080 could use the database `brushka`. `bru` refuses other values for `baseUrl` and `identityProviderUrl`.
- The detached API inherits no handles (`ProcessStartInfo.InheritedHandles`). Without that it kept the output pipe of the caller open, and `up` did not return in a tool that captures output.
- Checked: every command and option, wrong usage, cross-family access, parallel token renewal, a refused refresh token, Ctrl+C in `up`, `parent`, and `bru`, a reused process ID, a lost state, a lost database, a locked file, a foreign process on port 5080, every failure recipe, and no secret in the console output. `brushka` had the same migrations and row counts after the runs of `up`, `parent`, `fake-device`, `bru`, and `down`; it could not be compared again after the failure recipes, because another session wrote to it by then, but none of the IDs created there were in it. An agent without earlier context ran the pairing scenarios with the skill alone.
- Not checked: Linux; stopping real containers in `down`, because the shared stack was in use (which services it stops was checked with a stand-in for `docker`); `up` from a real second checkout (checked by changing the path in the state). On Linux a step of the system clock could make a running API look stopped, because the start time of a process is derived from the clock there.

### E01-F03-S09 Split the local development guide
Milestone: M1 | Status: Done | Depends on: E01-F03-S08

Acceptance criteria:
- The server, the Windows service, and the Windows test VM have a guide each, so that a reader opens only the one they need.
- Every link to the old sections works, checked by searching the repository for them.
- The skill `manual-test` points to the new guides.

Notes:
- Owner decisions: `local-development.md` became the overview of the guides, and the server guide stays one file. The alternative, keeping `local-development.md` as the server guide, was rejected.
- The license check and the Docker setup on Windows stay in `local-development.md`, because several guides need them. The web panel host is in the server guide: it needs the same stack and bootstrap.
- Removed: the steps for outdated local databases and User Secrets (interim database container, PascalCase tables, the old Identity schema, missing `Oidc:AudienceScope`), the second copy of the environment variables for `migrate`, and the reason why `mailpit` waits for `migrate`, which is a comment in the compose file.

### E01-F03-S10 Android emulator for panel checks
Milestone: M1 | Status: Done | Depends on: E09-F01-S01

An AI agent checks the web panel in Chrome on an emulated Android phone, without a real phone. Needed before the first screens with forms, where the on-screen keyboard can cover a field or a button (owner decision of 2026-12-28).

Acceptance criteria:
- A guide in `docs/operations/` installs the command line tools, the emulator, and one system image with Chrome on Windows 11, and removes them again.
- An agent starts the emulator, opens the panel of the dev stack at `http://localhost:5090`, signs in with a test account, types into a field with the on-screen keyboard open, takes a screenshot, and stops the emulator, all without the owner.
- The emulator and the dev stack run at the same time on the development PC; the memory and disk space they need are recorded.
- With the commands of a committed script, the same for the emulator and a real phone, an agent opens a tab of its own, signs in with a test account, visits the sections, turns the screen, takes screenshots, and cleans up, also after a failure.
- A skill in `.agents/skills/` tells an agent when and how to run the script. A real phone is connected over Wi-Fi ("Wireless debugging"), not by cable (owner decision of 2026-12-28).
- The script never reads, shows, or closes a tab that it did not open. For development it may connect to Chrome's debugging port, which covers the whole browser.

Notes:
- Owner decisions of 2026-12-28: the npm package `chrome-devtools-mcp` works inside the page and a C# script does the Android part (rejected: an own client for the page, the Android CLI alone, Playwright); connecting to the whole browser of the owner's phone is allowed for development; the Android SDK is accepted as a tool for checks only ([ADR-0011](../../architecture/decisions/0011-license-agpl.md#build-only-tools)); test data goes into `brushka_test` through `dev-test.cs`; the agent signs in on the screen itself.
- The two criteria about the script and about other tabs were reworded with the owner: the script gives commands, not a fixed scenario.
- Not automated: the scripts in `deploy/` have no test project, and the emulator does not run in CI. The commands were checked by hand on the emulator, with killed Chrome, emulator, and script, and on the owner's phone over Wi-Fi: sign-in, the three sections, both orientations, a lost connection, and the cleanup.
- Limit of the criterion about other tabs: to find its own tab, the script gets the titles and addresses of open tabs of the panel and Zitadel from the page tool. It does not print them. It never gets the content of these tabs, and a touch needs a proof from Android that the tab of the check is on the screen.
- Guide with the measured sizes and times: [check the panel on Android](../../operations/android-check.md). Skill: `android-check`.
- An iPhone simulator is not possible on Windows: it is part of Xcode. WebKit in Playwright covers the engine of Safari, real Safari is checked after the deployment to `dev`.

### E01-F03-S11 The test VM reaches the local dev stack
Milestone: M1 | Status: Todo | Depends on: E01-F03-S04, E04-F01-S03

The M1 scenario needs the installed Windows service on the [test VM](../../operations/windows-test-vm.md) to work with the API and the identity provider on the development PC.

Acceptance criteria:
- The installed service on the VM pairs, gets a token from Zitadel, and syncs with the API of the local dev stack.
- The API, the panel, and the PC see the same issuer address of Zitadel, and signing in to the panel on the development PC still works.
- The ports are open only to the virtual network of the VM, not to the local network, and a documented step closes them again.
- The rule that `Server:BaseUrl` is `https` outside `Development` is not weakened.
- The [test VM guide](../../operations/windows-test-vm.md) describes the setup and the way back.

Notes: today every port of the dev compose listens on `127.0.0.1` only, the local addresses are `http://localhost`, and the VM runs without a network adapter. Choose in design between the `Development` environment for the installed service and local `https`.

### E01-F04-S01 Pull request build
Milestone: M0 | Status: Done | Depends on: E01-F01-S03

Acceptance criteria:
- GitHub Actions workflow on pull requests: `linux.slnf` builds and runs tests on Ubuntu; `windows.slnf` builds on a Windows runner, which runs the test projects that cannot run on Linux ([ADR-0014](../../architecture/decisions/0014-clean-architecture-modules.md) solution filters).
- The workflow fails on any compiler warning or failing test.

Notes:
- Workflow `.github/workflows/ci.yml` (`name: CI`, owner decision: later pull request checks of E01-F04-S03, S04, and S06 become jobs of it; images and deployment get their own workflows). Triggers: pull requests to `main`, pushes to `main` (so pull requests can read the NuGet cache, which GitHub scopes to the branch that saved it; owner decision), and manual runs. A new push to a pull request cancels its older run; runs on `main` are never cancelled. Each job has `timeout-minutes: 15` (a normal run takes about 1.5 minutes).
- Four parallel jobs, unit and integration tests separated (owner decision): `Linux unit` and `Linux integration` each build `linux.slnf`, then run the test assemblies matching `Brushka.*.UnitTests.dll` (plus `Brushka.ArchitectureTests`) or `Brushka.*.IntegrationTests.dll` through `dotnet test --test-modules`. A test project named otherwise would run in neither job. `--test-modules` does not read `tests/Directory.Build.props`, so the commands pass `--ignore-exit-code 8` themselves (without it, a set of only empty test projects fails). `Windows unit` and `Windows integration` each build `windows.slnf` (the service host is referenced by no test project, so the build is what checks it) and run only `Brushka.Windows.Agent.UnitTests` or `Brushka.Windows.IntegrationTests`; the other test projects of `windows.slnf` target `net11.0` and run in the Linux jobs (lean Windows jobs, owner decision). Standard GitHub-hosted runners are free for public repositories ([GitHub Actions billing](https://docs.github.com/en/billing/concepts/product-billing/github-actions)), so the cost model is unchanged.
- Actions are pinned by commit SHA with a version comment (owner decision, recorded in [deploy.md](../../../.agents/rules/deploy.md), whose scope now includes `.github/**`). Warnings fail the build through `TreatWarningsAsErrors` in `Directory.Build.props`, with no extra flags.
- Verified on pull request #5: a planted failing test failed the Linux job at the test step ([run](https://github.com/CoffeeNova/brushka/actions/runs/47116540008)), a planted CS0219 warning failed the Windows job at the build step ([run](https://github.com/CoffeeNova/brushka/actions/runs/47116967091)); both were reverted and the final run was green ([run](https://github.com/CoffeeNova/brushka/actions/runs/47117809881)).
- Found while planting: the first `.cs` file in `Brushka.Shared.Policy.UnitTests` fails the build with CA1716 (`Shared` is a Visual Basic keyword in the namespace). The rule checks namespaces of externally visible types, so the `src/shared` projects (no code yet either) very likely fail the same way; `tests/Brushka.ArchitectureTests/Code/Fixtures/SharedContracts.cs` already suppresses it for a fixture. The story that adds the first type to any `Brushka.Shared.*` project has to deal with it.

### E01-F04-S02 Integration tests in CI
Milestone: M0 | Status: Done | Depends on: E01-F04-S01, E01-F01-S02

Acceptance criteria:
- Integration tests run with PostgreSQL via Testcontainers on the Ubuntu runner; health endpoint tests run in CI.

Notes: done together with E01-F04-S01 (owner decision). The `Linux integration` job runs every `Brushka.*.IntegrationTests` assembly of `linux.slnf`; Testcontainers uses the Docker engine preinstalled on `ubuntu-latest` without setup. The [run](https://github.com/CoffeeNova/brushka/actions/runs/47116023428) on pull request #5 executed the same 218 tests as locally, including the `BuildingBlocks` integration tests and the `Host` integration tests with `/health/live` and `/health/ready`.

### E01-F04-S03 Formatting and analyzers
Milestone: M0 | Status: Done | Depends on: E01-F04-S01

Acceptance criteria:
- CI runs `dotnet csharpier check .` (whitespace and wrapping, [csharp-style.md](../../../.agents/rules/csharp-style.md)) in a `Formatting` job; a misformatted file fails the pull request. Code style and analyzer rules fail the build itself (`EnforceCodeStyleInBuild` and `TreatWarningsAsErrors` in `Directory.Build.props`).

Notes:
- The `Formatting` job in `.github/workflows/ci.yml` runs on Ubuntu in parallel with the test jobs, without a build: checkout, .NET SDK from `global.json`, `dotnet tool restore`, `dotnet csharpier check .`. CI only checks; authors fix formatting locally with `dotnet csharpier format .`.
- `dotnet format style` and `dotnet format analyzers` were dropped from the acceptance criteria (owner decision). A probe on a throwaway worktree planted IDE0161 (block-scoped namespace), IDE0005 (unused using), and IDE1006 (field naming): each failed `dotnet build`, and `dotnet format` reported nothing the build had not. Only a whitespace plant passed the build, and only CSharpier caught it. Each `dotnet format` command took 80 to 90 seconds on `linux.slnf`.
- `dotnet tool restore` also restores `JetBrains.ReSharper.GlobalTools` but took 12 seconds on the runner, so the job has no cache; the whole job takes about 20 seconds.
- Verified on pull request #7: first run green ([run](https://github.com/CoffeeNova/brushka/actions/runs/47147043903)); a planted extra indentation in `Entity.cs` failed `Formatting` at `Check formatting` naming the file, while the build jobs passed ([run](https://github.com/CoffeeNova/brushka/actions/runs/47147461294)); after the revert the run was green ([run](https://github.com/CoffeeNova/brushka/actions/runs/47147906605)).

### E01-F04-S04 Dependency license check
Milestone: M0 | Status: Done | Depends on: E01-F04-S01

Acceptance criteria:
- CI lists licenses of all NuGet (and later npm) dependencies, including transitive ones, and fails when a license is not on the allowlist in `build/license-allowlist.json`, which mirrors ADR-0011.
- Build-only tools that are never shipped (for example WiX, `JetBrains.ReSharper.GlobalTools` under its proprietary command line tools license, see [ADR-0015](../../architecture/decisions/0015-code-inspection.md)) are listed separately with a reason in [ADR-0011](../../architecture/decisions/0011-license-agpl.md#build-only-tools).
- Exceptions require an entry with a reason in `build/license-overrides.json`.

Notes:
- The `Licenses` job in `.github/workflows/ci.yml` runs on Ubuntu in parallel with the other jobs: `dotnet tool restore`, `dotnet restore Brushka.slnx`, then `Check licenses` with the .NET local tool `nuget-license` 4.0.19 (Apache-2.0) and `List licenses`, which writes the full table to the job summary also after a failed check. Local command in [local development](../../operations/local-development.md#check-dependency-licenses).
- Every package is checked, including test-only packages, analyzers, and source generators (owner decision), so nobody has to judge what ships.
- The third-party tool was chosen over an own C# gate test project (owner decision: no own code for what a maintained tool already does). The allowlist and overrides use the tool's formats; overrides carry an extra `Reason` field, which the tool accepts.
- The DCO check was dropped from this story (owner decision): only the owner commits, so it adds nothing today. `CONTRIBUTING.md` keeps the sign-off rule for external contributors, checked in review; ADR-0011 revisits DCO versus CLA at the first external contribution.
- Spike (2026-12-03): the tool reads `Brushka.slnx` with transitive packages (137 packages). `dotnet restore Brushka.slnx` works on Linux without `EnableWindowsTargeting`, and the package set equals the one on Windows. Packages with a license file are classified from the file text (Mediator as MIT, `Avalonia.Angle.Windows.Natives` as BSD-3-Clause); only `Fare` 2.1.1 (transitive through AutoFixture, dead license URL) needs an override. An override applies only to its exact version. `-o Table` prints no error text, so the check uses `-o Markdown -err`. One run takes about 17 s.
- Known gaps (ADR-0011): the tool does not read `.config/dotnet-tools.json`, and it does not see runtime packs fetched as `PackageDownload` (today the web panel's `Microsoft.NETCore.App.Runtime.Mono.browser-wasm`, .NET runtime, MIT; found in the branch review). Both are checked by hand when added. npm is added with the first `package.json`.
- Verified on pull request #8: first run green ([run](https://github.com/CoffeeNova/brushka/actions/runs/47185231516)); a planted `GPL-2.0-only` override for `Fare` failed `Licenses` at `Check licenses` naming `Fare`, `List licenses` still ran, and the other jobs passed ([run](https://github.com/CoffeeNova/brushka/actions/runs/47186286281)); after the revert the run was green ([run](https://github.com/CoffeeNova/brushka/actions/runs/47186683133)). That Windows-only packages (`Avalonia.Win32`, `Avalonia.Angle.Windows.Natives`) are checked on Ubuntu rests on the spike (same package set on Linux) and the local listing; the job summary content was not inspected.
- `Licenses` is the slowest job (about 2 minutes: tool restore 22 s, because it also fetches `JetBrains.ReSharper.GlobalTools`; package restore 19 s; check and list 11 s each). Speeding it up is left for a separate change.

### E01-F04-S05 Container images
Milestone: M0 | Status: Done | Depends on: E01-F04-S01

Acceptance criteria:
- On pull requests and on main: the API image is built for `linux/amd64` and `linux/arm64`, runs as non-root, and uses a pinned base image digest. On main only, after a passing scan, it is pushed to GitHub Container Registry with commit SHA and `main` tags.
- An image vulnerability scan (OSI-licensed scanner) runs on both platforms; critical findings fail the workflow. Exceptions need an owner-approved entry with a reason in `build/vulnerability-ignores.yaml`.
- Dev compose runs the API image with `migrate` as a one-shot service before the API service starts (moved from E01-F03-S02); the `api` service runs the image under the `api` profile.

Notes:
- Multi-stage [`deploy/docker/api.Dockerfile`](../../../deploy/docker/api.Dockerfile) (owner decisions: a Dockerfile over SDK container publishing, so compose builds the current branch; all Dockerfiles in `deploy/docker/`). The SDK stage runs on the build platform and publishes with `-a $TARGETARCH`, so arm64 needs no emulation. Runtime `aspnet:11.0-resolute-chiseled-extra` (no shell; `-extra` adds ICU and tzdata, which the host needs without invariant globalization and for family time zones), user `app` (UID 1654). Both base images pinned by multi-arch index digest.
- The build stage copies `.editorconfig`: without it the build fails with CA1707 on migrations, because `generated_code` for them lives there. The per-Dockerfile ignore file `api.Dockerfile.dockerignore` is used by BuildKit (no host `bin/Debug` in the build stage).
- Workflow `.github/workflows/images.yml` (`name: Images`): job `Build and scan API image` on pull requests and `main` (owner decision: scan before merge); job `Push API image` only on `main`, after the scan job, the only one with `packages: write`, built from the scan job's per-platform GitHub Actions cache (after a cache miss it rebuilds from the same pinned inputs, so the pushed image is equivalent, not byte-identical; pushing the scanned images by digest is a possible later change). The report steps use `continue-on-error`, so they never decide the outcome. Scanner Grype v0.122.1 through `anchore/scan-action` (owner decision over Trivy, whose action tags and binary were compromised in March 2026, [GHSA-69fq-xp46-6x23](https://github.com/aquasecurity/trivy/security/advisories/GHSA-69fq-xp46-6x23)). Fails on critical also without a fix; the job summary lists all findings.
- Ignore entries only with owner approval (owner decision, recorded in [deploy.md](../../../.agents/rules/deploy.md)). Grype's database updates on its own, so `main` can turn red without a code change (accepted by the owner).
- GHCR over Azure Container Registry: GHCR is free for public packages, ACR Basic costs about $5/month ([cost model](../../architecture/cost-model.md)).
- Local scan on 2026-12-03: both platforms 82 Medium findings (Ubuntu `openssl`, `libc6`, `icu`), no High or Critical.
- Dev compose: `migrate` runs on every `up`; `api` under the `api` profile on `127.0.0.1:5081` (no clash with `dotnet run` on 5080). Compose v2.24.7 `up --wait` returns while `migrate` still runs (a running container without a health check counts as ready), so the docs add `docker compose wait migrate`, which returns the exit code of `migrate`. Verified on a separate compose project: fresh database (all seven migrations), second run (nothing pending), `/health/ready` and `/health/live` 200 from the `api` container, memory about 32 MiB for `api`. A `migrate` run against an unreachable host ends with exit code 139 (unhandled exception in the host, existing behavior; non-zero as required by E01-F03-S02).
- A `healthcheck` command in the host (chiseled has no `curl`) and the weekly base image refresh are left to later stories.
- Verified on pull request #9: first run green, both scans passed, push skipped ([run](https://github.com/CoffeeNova/brushka/actions/runs/47207906123)); a planted `log4net` 2.0.8 (GHSA-2cwj-8chv-9pp9, Critical) failed both scan steps naming it, the report still ran, and `Push API image` was skipped ([run](https://github.com/CoffeeNova/brushka/actions/runs/47209662193)); after the revert the run was green ([run](https://github.com/CoffeeNova/brushka/actions/runs/47210355337)). The spec's planned plant `System.Text.Encodings.Web` 4.7.1 does not work: .NET 11 prunes framework-provided packages (NU1510), so it never reaches `deps.json`. The `log4net` plant also failed `Licenses` (license URL only), as expected for a throwaway commit. The build and scan job takes about 3 minutes.
- Open after merge: the first push on `main` (SHA and `main` tags, both platforms) and the GHCR package visibility (it may be created private; then the owner switches it to public once).

### E01-F04-S06 Code inspection in CI
Milestone: M0 | Status: Done | Depends on: E01-F04-S01, E01-F01-S04

Acceptance criteria:
- A GitHub Actions job runs `dotnet tool restore` and `dotnet test --project tests/Brushka.QualityTests/Brushka.QualityTests.csproj` ([ADR-0015](../../architecture/decisions/0015-code-inspection.md)); any warning or error fails the pull request and the report names rule, file, and line.
- The job runs on a clean Ubuntu runner without Rider or any IDE. If `inspectcode` does not work on Linux with the full solution, the job inspects `linux.slnf` and the Windows-only projects are inspected on a Windows runner; the outcome is recorded in ADR-0015.
- The `JetBrains.ReSharper.GlobalTools` NuGet cache is cached between runs; the job stays under 10 minutes.
- A planted violation on a throwaway branch proves the job fails (not merged).

Notes:
- The gate also works locally, so agents run it before finishing a story. This story only adds the CI wiring.
- The `Code inspection` job in `.github/workflows/ci.yml` runs on Ubuntu in parallel with the other jobs: checkout, .NET SDK from `global.json`, NuGet cache, `dotnet tool restore`, then the gate test. The test itself builds and inspects the solution and lists rule, file, and line in its failure message; no test code changed.
- Spike (2026-12-04, `mcr.microsoft.com/dotnet/sdk:11.0` container, SDK 11.0.100): the full `Brushka.slnx`, including the five `net11.0-windows` projects, builds and is inspected on Linux without `EnableWindowsTargeting` or a solution filter, so the `linux.slnf` plus Windows runner fallback is not needed. Planted namespace mismatches in `Brushka.Windows.Agent` and `Brushka.Host` were both reported as `CheckNamespace` with file and line. Local durations: 6 min 38 s with a cold NuGet cache, 2 min 37 s with a warm one. The NuGet cache was 2.7 GB, of which `jetbrains.resharper.globaltools` is 1.1 GB.
- The job has its own cache key (`nuget-inspection-<os>-<hash>`): the hash adds `.config/dotnet-tools.json` to the files of the other jobs' key, so a tool version bump writes a new cache entry (seeded through `restore-keys` from the previous one, so old packages stay in it), and the 1.1 GB tool stays out of the other jobs' caches.
- The `.razor` coverage check from ADR-0015 moved to E09-F01-S01, the first story with components (owner decision).
- Verified on pull request #10: first run green with a cold cache ([run](https://github.com/CoffeeNova/brushka/actions/runs/47319634672)); a planted namespace mismatch in `Brushka.Host` failed `Code inspection` with exactly one finding, `warning CheckNamespace src/server/host/Brushka.Host/PlantedInspection.cs:1`, while the other jobs passed ([run](https://github.com/CoffeeNova/brushka/actions/runs/47321535585)); after the revert the run was green ([run](https://github.com/CoffeeNova/brushka/actions/runs/47322284068)).
- Runner durations: cold cache 1 min 58 s (tool restore 15 s, gate 89 s, cache save 8 s); warm cache 2 min 23 s and 2 min 27 s (cache restore 21 s, tool restore 5 s, gate 111 s). The saved cache is 1,363 MiB compressed. On the runner, restoring the cache is about as fast as downloading the packages from nuget.org, so the cache does not shorten the job today; it is kept because the acceptance criteria require it.

### E01-F04-S07 OpenAPI contract check
Milestone: M1 | Status: Done | Depends on: E01-F04-S01, E01-F01-S02

The API is the contract between backend and frontend ([ADR-0017](../../architecture/decisions/0017-independent-web-panel.md)).

Acceptance criteria:
- The API generates its OpenAPI document at build time with `Microsoft.AspNetCore.OpenApi`; the document is committed (for example `src/server/host/openapi/v1.json`).
- A CI job fails when the committed document differs from the generated one, naming the difference.
- The same job fails on a breaking change against the document on `main` (removed endpoint, removed or renamed field, new required request field, changed type) and passes additive changes; a planted breaking change on a throwaway branch proves it.
- The breaking-change tool is OSI-licensed and on the allowlist ([ADR-0011](../../architecture/decisions/0011-license-agpl.md)); an intended breaking change needs `/api/v2` or an owner-approved exception recorded in the pull request.

Notes:
- Tool choice (for example oasdiff, license to be checked) is part of the story.
- Every build of `Brushka.Host` writes `src/server/host/openapi/brushka-api-v1.json` (`Microsoft.AspNetCore.OpenApi` and `Microsoft.Extensions.ApiDescription.Server` 11.0.0, MIT). The workflow `.github/workflows/api-contract.yml` (job `API contract`) builds the host, fails when `src/server/host/openapi/` differs from the build output (diff in the log), and on pull requests runs `build/check-openapi-breaking.sh` with oasdiff v1.41.0 (Apache-2.0, pinned binary checked by SHA-256, recorded in ADR-0011) against the document on the PR's base branch, with the oasdiff changelog in the job summary.
- Owner decisions: the document covers only `/api/v1` (OpenIddict, health checks, and SignalR hubs stay out); file name `brushka-api-v1.json`; the document is never served at runtime (no `MapOpenApi`); an approved breaking change is marked with the label `api-breaking-approved`, which only users with triage or write access can set.
- SignalR hubs are not covered: OpenAPI cannot describe hub methods. A hub contract check needs another tool and has no backlog item yet.
- Spike (2026-12-04, SDK 11.0.100): .NET 11 emits OpenAPI 3.2, which oasdiff reads. The generator starts the host without environment variables, so the host adds a placeholder connection string only when the entry assembly is `GetDocument.Insider`; the production `DatabaseOptions` check is unchanged. The cross-architecture image publish cannot run the generator, so `api.Dockerfile` passes `-p:OpenApiGenerateDocuments=false`. oasdiff rates the removal of an optional response field as `info`; `build/openapi-severity-levels.txt` raises it to `error`, so every removed field fails. The generator target is incremental on the host assembly only, so the host deletes its cache before each generation; generation adds about 1 to 2 s to an incremental `server.slnf` build.
- Verified on pull request #11 and throwaway pull requests #12 and #13 into a throwaway branch with a probe endpoint `GET /api/v1/contract-probe` (closed, branches deleted):
  - #11: `API contract` green, summary "No OpenAPI document on origin/main; nothing to compare." ([run](https://github.com/CoffeeNova/brushka/actions/runs/47512956526)); `CI` and `Images` green.
  - #12 removed the response field `count`: failed with `response-required-property-removed` naming `count` ([run](https://github.com/CoffeeNova/brushka/actions/runs/47513314225)); adding the label started a new run that passed with "Breaking changes approved with the label api-breaking-approved." ([run](https://github.com/CoffeeNova/brushka/actions/runs/47513422556)); removing it failed again ([run](https://github.com/CoffeeNova/brushka/actions/runs/47513514867)).
  - #13 added an optional response field `note`: green, "No breaking changes." ([run](https://github.com/CoffeeNova/brushka/actions/runs/47513379384)); a hand edit of the document then failed the freshness step with the diff in the log ([run](https://github.com/CoffeeNova/brushka/actions/runs/47513479476)).
  - Job duration 29 to 48 s.
- Adding or removing the label starts a new run by itself; no manual rerun is needed.
- Owner action after merge: add `API contract` to the required status checks of the `Protect main` ruleset.

### E01-F04-S08 Automatic updates of dependencies and base images
Milestone: M2 | Status: Todo | Depends on: E01-F04-S04, E01-F04-S05

Packages, GitHub Actions, and base images are pinned, and nothing tells us about new versions. [Deployment](../../architecture/deployment.md) promises a weekly refresh of the base images that does not exist yet.

Acceptance criteria:
- A scheduled tool opens pull requests for NuGet packages, GitHub Actions (commit SHA with its version comment), and the digests of base images and compose images.
- Security updates come without waiting for the schedule. Other updates are grouped, so that they do not flood the owner.
- Every update passes the same checks as other pull requests, the license check included. Nothing is merged without the owner.
- Packages pinned on purpose stay pinned, with the reason next to the rule (for example NSubstitute, [ADR-0011](../../architecture/decisions/0011-license-agpl.md)).
- Deployment describes what is updated and how often.

Notes: compare Dependabot and Renovate in design. Zitadel updates stay manual: the adapter and its fixtures depend on the version ([ADR-0024](../../architecture/decisions/0024-external-identity-provider.md)).

### E01-F05-S01 Spike: where prod and preprod run
Milestone: M1.5 | Status: Done | Depends on: none

[ADR-0018](../../architecture/decisions/0018-azure-container-apps-shared-vm-postgresql.md) put prod into a Visual Studio Professional subscription, whose credit is [for development and testing only](https://azure.microsoft.com/en-us/pricing/offers/ms-azr-0059p/). Find a place that is allowed and affordable.

Result (owner decisions of 2027-01-02): one Linux server with Docker Compose per environment. `dev` in Azure on demand, `preprod` and `prod` at a host in the EU for at most 15 euros per month together. Comparison and reasons: [ADR-0035](../../architecture/decisions/0035-docker-compose-servers.md). Prices and sizing: [cost model](../../architecture/cost-model.md).

Notes:
- Compared: Azure Container Apps, Oracle Cloud Always Free, Hetzner, OVHcloud, netcup, Contabo, and Kubernetes on one server.
- The host itself stays open until E01-F05-S09: on 2027-01-02 no suitable type was available at Hetzner.
- Not verified: the server under load (E01-F02-S01).

### E01-F05-S02 Server of dev
Milestone: M1.5 | Status: Todo | Depends on: E01-F04-S05, E01-F05-S01

Acceptance criteria:
- A VM with 4 GB memory in the resource group `brushka-dev` is created from a cloud-init file in `deploy/server/`, which has no part that works only in Azure.
- The VM switches off every night in a way that Azure stops billing it (checked on the bill), and the owner starts it with one documented command. After a start every container runs without help.
- A budget alert warns the owner before the credit is used up, because that also stops the owner's own VM.
- SSH accepts keys only, and root cannot sign in. The firewall outside the server opens 22, 80, and 443 and nothing else, checked from outside.
- Security updates install themselves, and a needed reboot does not wait for the owner.
- Container logs have a size limit, so that they cannot fill the disk.
- DNS names for panel, API, and identity provider of `dev` point to the server.
- A runbook in `docs/operations/` lists every step that is done by hand, with the Azure part in a section of its own.

Notes: the owner has a domain; agree on the names first. Docker [publishes ports past `ufw`](https://docs.docker.com/engine/network/packet-filtering-firewalls/), so the firewall outside the server is the one that counts. Never change the owner's own VM or its resource group. `dev` holds test data only.

### E01-F05-S03 PostgreSQL and reverse proxy of dev
Milestone: M1.5 | Status: Todo | Depends on: E01-F05-S02

Acceptance criteria:
- The compose file in `deploy/server/` runs PostgreSQL and Traefik with pinned digests, memory limits, and no Docker socket. The same file serves every environment; only settings and secrets differ.
- PostgreSQL publishes no port. Every role has its own password (`scram-sha-256`), and no application uses the superuser.
- The database `brushka` has an owner role for `migrate`, an application role, a role for `cleanup`, and a read-only role for `backup`. The role of `cleanup` has the data rights of the application role in every publishing and subscribing schema, because the job delivers integration events ([ADR-0031](../../architecture/decisions/0031-transactional-outbox.md)).
- Traefik gets and renews certificates from Let's Encrypt, sends HTTP to HTTPS, and keeps the certificates over a restart.
- Secrets are in files that only root can read. A missing secret stops the start with a clear message, and no script prints one.

Notes: the routes and limits of the identity provider come from `docker-compose.dev.yml`. Use the test environment of Let's Encrypt first, because the real one limits repeated requests.

### E01-F05-S04 Apps of dev
Milestone: M1.5 | Status: Todo | Depends on: E01-F05-S03, E01-F05-S08, E02-F05-S08

Acceptance criteria:
- `api` and `web` run from the images of `Images` with health checks, memory limits, a read-only file system where possible, and restart after a failure and after a reboot.
- A container that runs but does not answer `/health/live` for 2 minutes is restarted (checked with a paused container). An outage of the database or the identity provider does not cause restarts.
- Each container gets only its own secrets: `api` has no session keys, and `web` has no secret of the API (checked).
- The panel opens under its domain, a parent signs in, and a restart of `web` keeps the session.
- `Devices__Pairing__MaxPending` and the SMTP settings are set explicitly. `Notifications__Smtp__Port` and `Notifications__Smtp__Security` must not keep their defaults, which are those of Mailpit.
- Memory of every container after one day is recorded in the [cost model](../../architecture/cost-model.md).

Notes: the images have no shell or `curl`, so a health check needs a command in the host or a check from outside the container. Docker [restarts only containers that exit](https://docs.docker.com/engine/containers/start-containers-automatically/). The check must not need the Docker socket inside a container.

### E01-F05-S05 Migrate and cleanup jobs of dev
Milestone: M1.5 | Status: Todo | Depends on: E01-F05-S04

Acceptance criteria:
- `migrate` (on demand) and `cleanup` (hourly, systemd timer) run from the API image ([ADR-0022](../../architecture/decisions/0022-scheduled-jobs-as-container-jobs.md)).
- Both have the API settings without defaults, because they validate them: `IdentityProvider__Authority`, `IdentityProvider__Audience`, `IdentityProvider__ParentClientId`, `Notifications__Smtp__Host`, `Notifications__Smtp__SenderAddress`, and the SMTP password. They also have `Devices__Pairing__MaxPending`.
- A run of `cleanup` is stopped after 30 minutes, is not repeated, and two runs never overlap. It can delete rows and reaches the identity provider, because it releases identities of abandoned pairings.
- A failed run is visible in the state of the systemd unit (checked with a stopped database).

Notes: a run fails when any job or any pairing release failed, so during an outage of the identity provider every hourly run with pairings to release fails. The image of `cleanup` must never be older than that of `api`; E01-F06-S01 keeps the order. The alert comes with E01-F08-S03. E01-F01-S10 comes before this job runs in production.

### E01-F05-S06 Client addresses and request logs behind the proxy
Milestone: M1.5 | Status: Todo | Depends on: E01-F06-S01

Acceptance criteria:
- The internal network of the compose project has a fixed range, and `Proxy__TrustedNetworks__0` on `api` and `web` names it.
- Measured on `dev`: the rate limiter of the API sees the address of the client for a direct call and for a call through `web`, over IPv4 and IPv6, and ignores an `X-Forwarded-For` that the client sent.
- The failed-attempt limit per network for pairing preview and confirmation is back (test), because the API now sees the address of the parent.
- The reverse proxy logs no query of a request: the link that a PC shows holds a pairing code (`/devices/add?code=...`).
- [Security and privacy](../../architecture/security-and-privacy.md) sections 4 and 5 describe the measured result instead of the hypotheses.

Notes: Docker can replace the address of an IPv6 client with its own (hypothesis, check it first).

### E01-F05-S07 Prod server
Milestone: M3 | Status: Todo | Depends on: E01-F05-S10, E01-F02-S01, E01-F01-S10, E01-F07-S03, E01-F08-S03, E01-F09-S01, E01-F09-S02

Acceptance criteria:
- Prod is a new server of the type of `preprod`, from the same files and runbook. Every step that the runbook missed is added to it.
- It shares no secret, key, role, or data with another environment, and no data of the family beta is copied.
- The checks of E01-F05-S02 to E01-F05-S06 that do not belong to Azure are repeated on prod.
- Backups and alerts work before the first family joins: a restore from a prod backup and a test alert.
- The downtime of `preprod` during the family beta is compared with the goal of 99.5 % ([ADR-0035](../../architecture/decisions/0035-docker-compose-servers.md)), and the owner decides whether prod can start.
- The cost of both servers is checked against the [cost model](../../architecture/cost-model.md).

Notes: before the first external family joins, never earlier. If the owner's family moves from `preprod` to prod, it pairs its PCs again.

### E01-F05-S08 Session keys without Key Vault
Milestone: M1.5 | Status: Todo | Depends on: E09-F11-S02

The panel host does not start outside `Development` without Azure Key Vault, which the servers do not have ([ADR-0016](../../architecture/decisions/0016-web-panel-bff.md#update-2027-01-02-session-keys-without-key-vault)).

Acceptance criteria:
- The keys are files in the folder `SessionKeys:Directory`. The setting is required outside `Development`, and the host does not start without it or when the folder cannot be read or written (tests).
- A restart keeps a session. A failed read is an error and never creates a new key silently (tests, as today for Key Vault).
- The Azure packages, `SessionKeys:VaultUri`, `SessionKeys:ManagedIdentityClientId`, and the emulator in the tests are removed.
- The [emergency step](../../operations/server-development.md#end-all-panel-sessions) ends all sessions with the new storage and is described for a server.
- ADR-0016, [server development](../../operations/server-development.md), and the rule files describe the new state only.

Notes: security-sensitive code, so negative tests are required. No key may appear in a log. Decide in design whether the files are encrypted with a certificate: whoever reads the volume as root can also read the certificate, so it may protect nothing.

### E01-F05-S09 Choose the host of preprod and prod
Milestone: M3 | Status: Todo | Depends on: E01-F05-S01

Prices and availability change, so the host is chosen right before `preprod` is created.

Acceptance criteria:
- OVHcloud, Hetzner, and at least one more host in the EU are compared on the day: price of two servers with 2 vCPU and 4 GB with VAT, contract length, availability, larger types for later, firewall outside the server, IPv4 and IPv6, and what the host promises about its own availability.
- A processor agreement exists, and the data stays in the EU.
- The owner decides. [ADR-0035](../../architecture/decisions/0035-docker-compose-servers.md), [cost model](../../architecture/cost-model.md), and the list of sub-processors (E13-F01) record it.

Notes: prices of 2027-01-02 are in the cost model. Two servers with VAT and the other paid items stay within 15 euros per month.

### E01-F05-S10 Preprod server
Milestone: M3 | Status: Todo | Depends on: E01-F05-S09, E01-F05-S06, E01-F06-S03

The family beta needs a server that always runs, and every release needs a rehearsal on a copy of prod.

Acceptance criteria:
- The server is created from the files and the runbook of `dev`. The runbook gets a section for the new host, and every missing step is added.
- It shares no secret, key, role, or data with `dev`.
- The checks of E01-F05-S02 to E01-F05-S06 that do not belong to Azure are repeated.
- CD deploys to it with the GitHub environment `preprod`, and a second release keeps the data of the first.
- The processor agreement with the host is concluded.
- Decided and recorded in [security and privacy](../../architecture/security-and-privacy.md): whether the data volume is encrypted.
- The owner decides whether `dev` is deleted. If it stays, the reason is recorded.

Notes: the family beta starts after backups, alerts, and the runbook for operation (E01-F07, E01-F08, E01-F09-S01), because it holds real data of the owner's family.

### E01-F06-S01 Deploy to dev
Milestone: M1.5 | Status: Todo | Depends on: E01-F05-S05

Acceptance criteria:
- A CD workflow, started by hand, deploys a tag that `Images` pushed to `dev`. When the VM is off, it fails with a message that says so. Its SSH key is a secret of the GitHub environment `dev`, and the workflow checks the host key of the server.
- The key can only start the deployment script, and the script accepts only the full SHA of a commit on `main`. Checked: a shell, another command, and another argument are refused.
- Order: `migrate` runs and succeeds, then `cleanup`, then `api` and `web`, then a smoke test of `/health/ready`. A failed migration stops the deployment, and the old version keeps running (checked with a planted failure).
- The compose file and the other server files come from the same commit as the images.
- A deployment keeps the data of `dev`, so `migrate` runs against the database of the previous release (checked with existing data).
- Rollback to an earlier tag works without down migrations, with `cleanup` last ([ADR-0031](../../architecture/decisions/0031-transactional-outbox.md)).
- `web` and `api` can be deployed and rolled back alone ([ADR-0017](../../architecture/decisions/0017-independent-web-panel.md)).
- The new container of `api` or `web` starts next to the old one and gets requests only when it is healthy. During a deployment a request every 200 ms to the API and the panel never fails (measured).
- When the new container does not become healthy, or the smoke test fails, the previous version serves again without help (checked with a planted failure).
- Old images are removed, except the ones needed for a rollback.
- Deploying and rolling back are described in a runbook.

Notes: the server has no .NET SDK, so the script is short Bash. Two `api` containers at the same time are acceptable for seconds: rate limits count per container, and SignalR clients reconnect. Use a maintained tool for the switch only if its license is on the allowlist and it needs no Docker socket inside a container.

### E01-F06-S02 Promote a tag to prod
Milestone: M3 | Status: Todo | Depends on: E01-F06-S01, E01-F05-S07

Acceptance criteria:
- The tag that runs on `preprod` is deployed to prod with the same steps, only from `main` and only after the owner's approval.
- A job outside the GitHub environment `prod` cannot read the key of prod (checked), and the keys of the other environments do not open prod.
- Before the migration a backup is made, and the deployment stops when it fails.

### E01-F06-S03 Check the product on dev
Milestone: M1.5 | Status: Todo | Depends on: E01-F03-S05, E01-F05-S06, E02-F05-S08

Acceptance criteria:
- The [M1 acceptance scenario](../README.md) passes against `dev`, with the installed service in its production configuration over `https`.
- Signing in, using, and signing out of the panel work in real Safari on an iPhone.
- The load time of the panel on a phone is measured, with a cold and a warm start, and recorded in this story.
- Every defect found becomes an issue or a story.

Notes: collects the open checks of E09-F01-S01 and E09-F11-S02.

### E01-F07-S01 Choose the backup storage
Milestone: M3 | Status: Todo | Depends on: E01-F05-S09

Acceptance criteria:
- At least three providers other than the host of the servers are compared: price for under 5 GB, EU location, processor agreement, a key that can add but not change or delete, automatic deletion after a set time, and what happens when a free plan ends.
- The owner decides. [Cost model](../../architecture/cost-model.md), [security and privacy](../../architecture/security-and-privacy.md), and the list of sub-processors (E13-F01) record it.

Notes: the owner's Visual Studio subscription is not an option for prod ([ADR-0035](../../architecture/decisions/0035-docker-compose-servers.md)).

### E01-F07-S02 Nightly encrypted backup
Milestone: M3 | Status: Todo | Depends on: E01-F07-S01, E01-F05-S10

Acceptance criteria:
- A systemd timer starts the container `backup` every night. It dumps the databases `brushka` and `zitadel` with a role that can only read, encrypts the dumps with a public key, and uploads them.
- No unencrypted dump is written to disk, and no data of the dump is in a log.
- The private key is only offline with the owner, in two places. Zitadel's masterkey and the other secrets are in the password manager.
- The access key on the server can add backups, but not change or delete them (checked).
- Backups are fully gone within 21 days (checked with the rules of the storage).
- A run that fails, or uploads an empty or unusually small file, ends with an error.
- It can be started by hand, for example before a risky change.

Notes: check the licenses of the tools in the image ([ADR-0011](../../architecture/decisions/0011-license-agpl.md)). Up to 24 hours of server data can be lost; PCs upload only usage that they have not sent yet. Session keys are not backed up.

### E01-F07-S03 Restore and monthly restore test
Milestone: M3 | Status: Todo | Depends on: E01-F07-S02

Acceptance criteria:
- A runbook restores an environment on an empty server from `deploy/server/`, the secrets, and the newest backup. Done once for `preprod`: a parent signs in, and a paired PC syncs without pairing again. The time it took is recorded.
- A command checks a backup on a separate PostgreSQL: it decrypts, restores both databases, compares the applied migrations and the number of rows with expected ranges, and deletes everything afterwards.
- The test is never run against a database of a running environment (the command refuses it).
- The monthly test is a reminder for the owner, because the private key is offline, and its result is noted in `docs/operations/`.

Notes: families deleted after the backup come back with a restore. The runbook says how they are deleted again.

### E01-F08-S01 Choose the monitoring
Milestone: M3 | Status: Todo | Depends on: E01-F05-S01

Acceptance criteria:
- Compared for uptime checks, alerts for missing job runs, metrics, and logs: hosted free plans and self-hosted tools. Criteria: price, memory on the server, EU location and processor agreement, how long data is kept, how an alert reaches the owner, standard protocols (OTLP).
- At least the alerts come from outside the server, because a server that is down cannot report it.
- The owner decides. [Cost model](../../architecture/cost-model.md), [deployment](../../architecture/deployment.md), and the list of sub-processors (E13-F01) record it.

Notes: the server has about 1.6 GB of free memory by estimate, which a full self-hosted stack would use up.

### E01-F08-S02 Telemetry of API and panel host
Milestone: M3 | Status: Todo | Depends on: E01-F08-S01, E01-F06-S01

Acceptance criteria:
- `api`, `web`, and the jobs send traces, metrics, and logs with the OpenTelemetry SDK over OTLP. The exporter is registered in one place per host and is off without configuration.
- The commit SHA and the environment are on every record, so an error can be matched to a release.
- No personal data, token, pairing code, query, or SQL parameter leaves the server (tests for the known risks in [security and privacy](../../architecture/security-and-privacy.md)).
- An outage of the monitoring does not slow down or stop a request (checked).
- One view shows requests, errors, p95 latency, connected PCs, and failed syncs. The amount of data stays inside the free plan.

### E01-F08-S03 Alerts for server and jobs
Milestone: M3 | Status: Todo | Depends on: E01-F08-S01, E01-F05-S10, E01-F07-S02

Acceptance criteria:
- The owner gets a message when the panel, the API, or the identity provider is not reachable for 5 minutes, and another one when it is back.
- The owner gets a message when `cleanup` or `backup` failed or did not run in time.
- The owner gets a message for little disk space (20 % free), little memory, a container that restarts again and again, and a certificate with less than 14 days left.
- Every alert was triggered once on `preprod`, and the message names the environment and what to do, or links to the runbook.
- The time without service is recorded per month and compared with the goal of 99.5 %, also during the family beta.
- No alert and no check contains personal data.

### E01-F08-S04 Error reports of the Windows client
Milestone: M3 | Status: Todo | Depends on: E01-F08-S02, E04-F01-S03

Acceptance criteria:
- A paired PC sends errors of the service and the agent to an endpoint of the API with its device token: type, stack trace, client version, and time. Nothing else is sent, in particular no account name, SID, file path of a user, or message text that can hold them (tests).
- The endpoint has a rate limit per device and a size limit, and repeated errors are counted instead of sent again.
- While the PC is offline, a limited number of reports is kept.
- [Security and privacy](../../architecture/security-and-privacy.md) describes the data and how long it is kept, approved by the owner before the work starts.

Notes: new data from a child's PC, so the owner's approval is a condition and not a formality.

### E01-F09-S01 Operate a server
Milestone: M3 | Status: Todo | Depends on: E01-F06-S01, E01-F07-S03, E01-F08-S03

Acceptance criteria:
- Runbooks in `docs/operations/` for: first look after an alert, full disk, a container that does not start, a failed automatic update, updating PostgreSQL and Zitadel, a larger server type, and moving to another host.
- Each one was followed once on `preprod` by an agent or the owner using only its text, except the move to another host, which is the restore of E01-F07-S03 with another provider.
- It is written down who can reach the servers and how the owner gets in when the SSH key is lost.

### E01-F09-S02 Rotate secrets
Milestone: M3 | Status: Todo | Depends on: E01-F05-S04, E01-F07-S02

Acceptance criteria:
- A list names every secret, where it is, and what breaks when it changes.
- The passwords of the database roles, the client secret of `web-panel`, the service account key, the SMTP password, the access key of the backup storage, and the SSH key of CD were each rotated once on `preprod` by runbook.
- A runbook for a suspected break-in says what is rotated, in which order, and how sessions and devices are cut off.

Notes: whether Zitadel's masterkey can be changed is open. If not, the runbook says so and describes the way out. The procedure for a data breach toward families and authorities is E13-F07.
