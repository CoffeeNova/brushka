# Deployment and Scaling

Decision: [ADR-0035](decisions/0035-docker-compose-servers.md). Costs: [cost-model.md](cost-model.md).

Nothing is deployed yet. Sections 1, 2, 4, and the CD part of section 3 are the plan for E01-F05 to E01-F09.

## 1. Topology

| Environment | Purpose |
|---|---|
| `local` | Development and tests on the development PC ([server development](../operations/server-development.md)) |
| `dev` | Build and try out the installation and the deployment. Azure VM (B2als_v2, 2 vCPU, 4 GB, North Europe) in the owner's subscription, runs on demand and switches off at night. Test data only. May be deleted once `preprod` runs |
| `preprod` | Rehearsal of every release, and the family beta: the owner's family uses it. Copies `prod`. Never data of other families. The database is kept between releases, so that migrations run against existing data |
| `prod` | External families. Created before the first one joins |

Every deployed environment is one Linux server (`linux/amd64`), built from the same files in `deploy/server/`. `preprod` and `prod` have 2 vCPU and 4 GB at a host in the EU, chosen in E01-F05-S09:

```mermaid
flowchart LR
    Parent[Parent browser] -->|HTTPS| Proxy
    PC[Windows service] -->|HTTPS REST + WebSocket| Proxy
    subgraph Server[One server per environment]
        Proxy[Traefik, ports 80 and 443]
        Web[web]
        Api[api]
        Idp[Zitadel + Login V2]
        Pg[(PostgreSQL<br/>brushka, zitadel)]
        Jobs[Jobs: migrate, cleanup hourly, backup nightly]
        Proxy --> Web
        Proxy --> Api
        Proxy --> Idp
        Web --> Api
        Api --> Pg
        Idp --> Pg
        Jobs --> Pg
    end
    Jobs -->|encrypted dump| Store[(Backup storage at another provider)]
    Server -.->|alerts, telemetry| Mon[Monitoring outside the server]
```

Containers:

| Container | Memory limit | Notes |
|---|---|---|
| `proxy` (Traefik) | 256 MB | The only published ports. TLS certificates from Let's Encrypt. Routes from a file, no Docker socket, the rate limits and closed paths of the dev compose |
| `web` (panel host, BFF) | 256 MB | Calls `api` over the internal network |
| `api` | 256 MB | One replica, so SignalR needs no backplane ([ADR-0004](decisions/0004-self-hosted-signalr.md)) |
| `postgres` | 256 MB | Version 18, no published port, data on a named volume |
| `zitadel`, `zitadel-login` | 384 MB, 256 MB | Hardened as in the dev compose |
| `migrate`, `cleanup` | 256 MB | API image, run and exit |
| `backup` | set in E01-F07-S02 | Runs and exits |

The limits are those of the dev compose, about 1.9 GB together with one running job. E01-F02-S01 measures them under load.

- Domains per environment: panel, API, and identity provider. The owner has a domain. TLS, the issuer address of Zitadel, and the email sender need it.
- Scheduled work runs as containers that a systemd timer starts ([ADR-0022](decisions/0022-scheduled-jobs-as-container-jobs.md)). `cleanup` runs every registered job: `devices-pairings` and `devices-accounts` delete expired pairings and removed device accounts, and `<schema>-outbox` delivers integration events that were not delivered after their commit ([ADR-0031](decisions/0031-transactional-outbox.md)). A failed job does not stop the others, and the run exits with 1 when at least one failed. A run is stopped after 30 minutes and not repeated: the next hourly run is the retry. Jobs must be idempotent. Event handlers run inside the job, so its database role needs the data rights of the application role in every publishing and subscribing schema, not only the right to delete.
- `migrate` and `cleanup` build the same host as `api` and validate all start-validated options, including ones they do not use: `IdentityProvider__Authority`, `IdentityProvider__Audience`, `IdentityProvider__ParentClientId`, `Notifications__Smtp__Host`, and `Notifications__Smtp__SenderAddress`.
- `web` does not start without readable session keys. They are in a volume that only `web` mounts ([ADR-0016](decisions/0016-web-panel-bff.md#update-2027-01-02-session-keys-without-key-vault)).
- Rate limits per client address read `X-Forwarded-For` only from the networks in `Proxy__TrustedNetworks`, which is the internal network of the compose project.
- PostgreSQL holds the databases `brushka` and `zitadel`. Roles with a password each: owner role (`migrate`), application role (`api`), a role for `cleanup`, a read-only role for `backup`, and the roles of Zitadel. Nothing uses the superuser at run time.

## 2. Provisioning

- `deploy/server/` holds the cloud-init file, the compose file, the proxy routes, the systemd units, and the deployment script. Secrets are never in it.
- A runbook in `docs/operations/` covers what is done by hand: the server and its firewall, DNS, the secret files, and the first start of Zitadel. It has one section per host, the rest is the same.
- Public ports: 80, 443, and 22. A firewall of the host, outside the server, enforces this where the host has one, because Docker [publishes container ports past `ufw`](https://docs.docker.com/engine/network/packet-filtering-firewalls/).
- Secrets: files on the server, readable only by root, with a copy in the owner's password manager.

## 3. CI/CD (GitHub Actions)

- On pull request (and on push to `main`, which keeps the build cache warm): workflow `.github/workflows/ci.yml`. Today it runs seven parallel jobs: unit and integration tests of `linux.slnf` on Ubuntu (integration tests use PostgreSQL via Testcontainers), unit and integration tests of the Windows-only test projects on Windows after building `windows.slnf`, a CSharpier formatting check (E01-F04-S03; code style and analyzer rules fail the build itself), a dependency license check of every NuGet package (E01-F04-S04, [ADR-0011](decisions/0011-license-agpl.md#license-check)), and the code inspection gate on the full `Brushka.slnx` on Ubuntu (E01-F04-S06, [ADR-0015](decisions/0015-code-inspection.md)).
- API contract: workflow `.github/workflows/api-contract.yml` (E01-F04-S07, [ADR-0017](decisions/0017-independent-web-panel.md)) on pull requests, label changes, and `main`. It builds the host, fails when the committed OpenAPI document `src/server/host/openapi/brushka-api-v1.json` is stale, and on pull requests fails on breaking changes against the base branch (oasdiff) unless the label `api-breaking-approved` is set.
- Images: workflow `.github/workflows/images.yml` (E01-F04-S05). On pull requests and on `main` it builds the API image from [`deploy/docker/api.Dockerfile`](../../deploy/docker/api.Dockerfile) and the panel host image from [`deploy/docker/web.Dockerfile`](../../deploy/docker/web.Dockerfile), each in its own job, for `linux/amd64` and `linux/arm64` (built on the amd64 runner, no emulation), and scans them with Grype. The build argument `SOURCE_COMMIT` writes the commit into the assemblies: the panel links to its source code with it, and the API returns it at `/api/v1/version`. An image built without it links to the repository and returns `null`. Any critical finding fails the run, also when no fix exists; exceptions only with owner approval in `build/vulnerability-ignores.yaml`. The job summary lists all findings. On `main`, after the passing scan of an image, a separate job with `packages: write` pushes `ghcr.io/<owner>/brushka-api` or `ghcr.io/<owner>/brushka-web` tagged with the full commit SHA and `main`. Grype's database updates on its own, so `main` can turn red without a code change (accepted by the owner); the fix is a base image digest bump or an approved ignore entry.
- E2E: workflow `.github/workflows/e2e.yml` (E15-F02-S01, E15-F03-S01), every night and on manual dispatch, not on pull requests. Its jobs `Server e2e` and `Web e2e` run in parallel. Each builds the images from the commit under test, starts a dev compose stack of its own with the e2e overlay, and runs its scenarios. It is not a required check. A failed job keeps the service logs for 7 days, the web job also screenshots and traces of the failed tests.
- CI workflows (`CI`, `Images`, `API contract`, `E2E`) have no access to any server.
- CD (deploy) workflow: the only workflow that reaches a server. It uses an SSH key that is a secret of the GitHub environment `dev`, `preprod`, or `prod`, and it checks the host key. The server lets this key run only the deployment script, which accepts nothing but the full SHA of a commit on `main`. The GitHub environment `prod` requires the owner's approval and accepts deployments only from `main`. No workflow has access to Azure: the owner starts the VM of `dev`.
- Release flow: CD deploys a tag that `Images` pushed: run `migrate` and wait for success, switch `cleanup` to the tag, then `api` and `web`, then a smoke test of `/health/ready`. A release goes to preprod first, and the same tag goes to prod after the owner's approval. The old containers keep serving while migrations apply; a failed migration stops the deployment. `cleanup` goes first because an image delivers an integration event only to the handlers it contains ([ADR-0031](decisions/0031-transactional-outbox.md)).
- Switch without a visible pause: the new container of `api` or `web` starts next to the old one, Traefik sends requests to it once it is healthy, then the old one stops. When it does not become healthy, the old one stays and the deployment fails.
- Rollback: start the app with the previous image tag without down migrations, which is safe because migrations are backward compatible ([ADR-0002](decisions/0002-postgresql.md)). Roll `cleanup` back after `api`, so it never runs an older image. `web` and `api` deploy and roll back independently ([ADR-0017](decisions/0017-independent-web-panel.md)).
- Windows client: build, sign (see [cost-model.md](cost-model.md)), produce MSI, publish MSI and an update manifest on our own domain (host decided in E12-F03).

## 4. Operations

- Availability: the goal for prod is 99.5 % per month, and the downtime is measured ([ADR-0035](decisions/0035-docker-compose-servers.md#availability)).
- Health: Docker restarts a container that exits, and a check on the server restarts one that no longer answers `/health/live`. An uptime monitor outside the server calls `/health/ready` and the identity provider (E01-F08-S03).
- Telemetry: applications use the OpenTelemetry SDK with the OTLP exporter, chosen in one place in each host's composition. Where the data goes is decided in E01-F08-S01. No personal data in logs. Container logs on the server are limited in size.
- Alerts to the owner: environment not reachable, a job that failed or did not run, little disk space or memory, a certificate close to its end (E01-F08-S03).
- Backups: a nightly `pg_dump` of `brushka` and `zitadel`, encrypted on the server with a public key (the private key stays offline with the owner), uploaded to another provider in the EU than the host of the server. A backup is fully gone within 21 days ([security and privacy](security-and-privacy.md) section 6). `preprod` and `prod` run the job every night, `dev` only by hand, because it is off at night. A failure of the server loses up to 24 hours of server data.
- Restore: a monthly test restores the newest backup on a separate PostgreSQL, never into a running environment (E01-F07-S03).
- Updates: security updates of the OS install themselves, and a reboot has a fixed time at night. Images are updated by digest through pull requests (E01-F04-S08). Zitadel and PostgreSQL go to preprod first.
- Runbooks in `docs/operations/`: E01-F09.

## 5. Moving to another host

Images, compose files, and environment variables run on any Linux server with Docker. Specific to a host are its firewall and the creation of the server. A move needs a new server from `deploy/server/`, the secrets from the password manager, the latest backup, and a change of DNS.

## 6. Scaling stages

| Stage | Indicative trigger | Change | Code changes |
|---|---|---|---|
| 0 | MVP | One server per environment, one `api` container | None |
| 1 | CPU or memory pressure | Larger server type (owner approval for budget) | None |
| 2 | Need for more than one API instance or higher availability | Several servers with Kubernetes or a managed container platform, two or more `api` replicas with a Redis backplane, managed or dedicated PostgreSQL (owner approval) | Shared rate limit counters before the second replica: all limits are in memory per instance, so N replicas allow up to N times each limit, including the pairing code guessing bounds ([security and privacy](security-and-privacy.md#4-authentication-and-authorization)). Otherwise configuration only |
| 3 | Realtime traffic dominates | Realtime module as a separate container; message broker (for example RabbitMQ or Redis Streams) replaces the in-process delivery of integration events | New adapter for events; module code unchanged |

Invariants that keep these stages cheap: stateless API, environment-based configuration, idempotent background jobs with database-based locking, modules that never read each other's tables, migrations decoupled from API startup.
