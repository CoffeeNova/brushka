# Deployment and Scaling

Decision: [ADR-0018](decisions/0018-azure-container-apps-shared-vm-postgresql.md). Costs: [cost-model.md](cost-model.md).

Open: the current subscription does not allow production, so everything about prod in this document is a plan until E01-F05-S01 decides where prod runs. `dev` is not affected.

## 1. Topology

Two Azure Container Apps environments, `dev` and `prod`, in North Europe, without own VNet. PostgreSQL runs as a container on the owner's VM `Vpn` and serves both environments.

```mermaid
flowchart LR
    Parent[Parent browser] -->|HTTPS| WebP
    PC[Windows service] -->|HTTPS REST + WebSocket| ApiP
    subgraph EnvP[Container Apps environment prod]
        WebP[web, min 0, max 1]
        ApiP[api, min 1, max 1]
        MigP[migrate job]
        ClnP[cleanup job, hourly]
        BakP[backup job, nightly]
    end
    subgraph EnvD[Container Apps environment dev]
        WebD[web, min 0]
        ApiD[api, min 0]
        MigD[migrate job]
        ClnD[cleanup job, hourly]
    end
    subgraph VM[VM Vpn, public IP]
        Pg[(PostgreSQL container<br/>brushka_prod, brushka_dev)]
        Outline[Outline VPN and owner workloads]
    end
    WebP --> ApiP
    WebD --> ApiD
    ApiP -->|TLS + client cert| Pg
    ApiD -->|TLS + client cert| Pg
    MigP --> Pg
    MigD --> Pg
    ClnP --> Pg
    ClnD --> Pg
    BakP --> Pg
    BakP -->|encrypted dump| Blob[(Blob Storage, prod backups)]
    ApiP -.->|OpenTelemetry| AI[Application Insights + Log Analytics]
    ApiD -.-> AI
    KV[Key Vault per environment] -.->|secret references| EnvP
    KV -.-> EnvD
```

Resource groups (dev and prod share nothing; the VM stays in its own group and serves both):

| Resource group | Resources |
|---|---|
| `brushka-prod` | Container Apps environment (workload profiles type, Consumption profile only, no own VNet), apps `api` and `web`, jobs `migrate`, `cleanup`, and `backup`, Key Vault, two user-assigned managed identities (one only for `web`), Log Analytics workspace, Application Insights (workspace-based), storage account for backups |
| `brushka-dev` | Container Apps environment, apps `api` and `web`, jobs `migrate` and `cleanup`, Key Vault, two user-assigned managed identities (one only for `web`), Log Analytics workspace, Application Insights (workspace-based) |
| `proxy_group` (owner's) | VM `Vpn` with the PostgreSQL container. Brushka adds two NSG inbound rules and a DNS name label on the public IP |

Container Apps:

| App or job | prod | dev |
|---|---|---|
| `api` | 0.25 vCPU / 0.5 GiB, min 1, max 1 replica, single revision mode, external ingress with WebSocket, health probes on `/health/live` and `/health/ready` | same size, min 0, max 1 |
| `web` (panel host, BFF) | 0.25 vCPU / 0.5 GiB, min 0, max 1, external ingress, health probes on `/health/live` and `/health/ready`; calls `api` over the environment's internal address | same |
| `migrate` (job, manual trigger) | API image with `migrate`, owner role | same |
| `cleanup` (job, cron hourly) | API image with `cleanup`, never an older image than `api` | same |
| `backup` (job, cron nightly) | see section 4 | none |

- Scheduled work runs as container jobs, not inside `api` ([ADR-0022](decisions/0022-scheduled-jobs-as-container-jobs.md)). `cleanup` runs every registered job: `devices-pairings` and `devices-accounts` delete expired pairings and removed device accounts, and `<schema>-outbox` delivers integration events that were not delivered after their commit ([ADR-0031](decisions/0031-transactional-outbox.md)). A failed job does not stop the others, and the run exits with 1 when at least one failed. Its replica timeout is 30 minutes: the pairing compensation limits itself to 10 minutes, the rest is for the other work. Its retry limit is 0, because the next hourly run is the retry. Jobs must be idempotent, so a repeated or overlapping run is harmless. Event handlers run inside the job, so its database role needs the data rights of the application role in every publishing and subscribing schema, not only the right to delete.
- `web` needs `SessionKeys__VaultUri` and `SessionKeys__ManagedIdentityClientId` (its own managed identity) and does not start without readable session keys ([ADR-0016](decisions/0016-web-panel-bff.md#session-keys)). `Proxy__TrustedNetworks__0` names the ingress, so that the API gets the parent's address. All settings: [server development](../operations/server-development.md#run-the-panel-host). E01-F05 sets them.
- `migrate` and `cleanup` build the same host as `api` and validate all start-validated options, including ones they do not use. Both jobs therefore need the `api` settings that have no default: `IdentityProvider__Authority`, `IdentityProvider__Audience`, `IdentityProvider__ParentClientId`, `Notifications__Smtp__Host`, and `Notifications__Smtp__SenderAddress`. The SMTP password comes from Key Vault like the other secrets. E01-F05 sets them on the jobs.
- Max 1 API replica keeps SignalR on one instance, so no backplane is needed ([ADR-0004](decisions/0004-self-hosted-signalr.md)). During a revision switch WebSocket clients reconnect; nudges are not the source of truth.
- The panel and dev scale to zero; the first request after idle waits for a cold start (measured by E01-F02-S01).
- Domains: dev runs on the default `*.azurecontainerapps.io` names. Prod gets custom domains with free managed certificates (panel and an API host name for the client); the domain is bought before prod is created. No Windows client given to a family points at a default name.
- Rate limiting per client IP reads the client address that the ingress forwards (`X-Forwarded-For`, forwarded headers middleware with the ingress as trusted proxy).
- Images are multi-arch (`linux/amd64`, `linux/arm64`); Container Apps and the VM run `linux/amd64`.

PostgreSQL on the VM:

- Official `postgres` image (major 18), pinned by digest, run by a compose file in `deploy/vm/` with `restart: unless-stopped`, a memory limit, and the data directory on a named volume on the OS disk. Listens on a non-default port.
- Exposure: the public IP has a DNS name label used by connection strings and the server certificate. NSG `Vpnnsg835` allows the port only from the service tag `AzureCloud.NorthEurope` and denies it from any other source, with a priority below the existing rule 350. The NSG only filters scanners; authentication is the protection.
- Authentication: only `hostssl` lines, `scram-sha-256` plus `clientcert=verify-full`, TLS 1.3 minimum. A private CA (key kept offline by the owner) signs the server certificate and one client certificate per role; the certificate's common name must match the role name, and role names differ per environment, so a dev certificate cannot log in as a prod role. Clients connect with `SSL Mode=VerifyFull` and the CA certificate, so they verify the server's name and certificate; `Require` or weaker is not allowed. The `postgres` superuser only over the local socket.
- Databases `brushka_prod` and `brushka_dev`. Roles per environment: owner role (`migrate`), application role (`api`), and in prod a read-only backup role (`backup`). A role has `CONNECT` only on its own database.
- Tuned for a small shared VM; target under 250 MB RAM. Failed authentications are logged.
- To verify in E01-F05: the outbound IPs of a Container Apps environment without own VNet fall inside `AzureCloud.NorthEurope`; if not, the rule is widened to `AzureCloud`.

## 2. Provisioning

- Brushka resource groups: Bicep under `/deploy/azure`, applied by the CD workflow in the target GitHub environment (prod after the owner's approval).
- Everything outside the Brushka resource groups is done by a runbook in `/docs/operations/`, executed by the owner or by an agent session the owner runs: resource provider registration, NSG rules and DNS label in `proxy_group`, subscription budget, role assignments for the CD identities, and on the VM the PostgreSQL compose file from `/deploy/vm`, CA and certificates, databases and roles. No pipeline has rights in `proxy_group` or access to the VM.
- `dev` is created with the platform stories. `prod` is created before the first external family joins, after E01-F02-S01.

## 3. CI/CD (GitHub Actions)

- On pull request (and on push to `main`, which keeps the build cache warm): workflow `.github/workflows/ci.yml`. Today it runs seven parallel jobs: unit and integration tests of `linux.slnf` on Ubuntu (integration tests use PostgreSQL via Testcontainers), unit and integration tests of the Windows-only test projects on Windows after building `windows.slnf`, a CSharpier formatting check (E01-F04-S03; code style and analyzer rules fail the build itself), a dependency license check of every NuGet package (E01-F04-S04, [ADR-0011](decisions/0011-license-agpl.md#license-check)), and the code inspection gate on the full `Brushka.slnx` on Ubuntu (E01-F04-S06, [ADR-0015](decisions/0015-code-inspection.md)).
- API contract: workflow `.github/workflows/api-contract.yml` (E01-F04-S07, [ADR-0017](decisions/0017-independent-web-panel.md)) on pull requests, label changes, and `main`. It builds the host, fails when the committed OpenAPI document `src/server/host/openapi/brushka-api-v1.json` is stale, and on pull requests fails on breaking changes against the base branch (oasdiff) unless the label `api-breaking-approved` is set.
- Images: workflow `.github/workflows/images.yml` (E01-F04-S05). On pull requests and on `main` it builds the API image from [`deploy/docker/api.Dockerfile`](../../deploy/docker/api.Dockerfile) and the panel host image from [`deploy/docker/web.Dockerfile`](../../deploy/docker/web.Dockerfile), each in its own job, for `linux/amd64` and `linux/arm64` (built on the amd64 runner, no emulation), and scans them with Grype. The build argument `SOURCE_COMMIT` writes the commit into the assemblies: the panel links to its source code with it, and the API returns it at `/api/v1/version`. An image built without it links to the repository and returns `null`. Any critical finding fails the run, also when no fix exists; exceptions only with owner approval in `build/vulnerability-ignores.yaml`. The job summary lists all findings. On `main`, after the passing scan of an image, a separate job with `packages: write` pushes `ghcr.io/<owner>/brushka-api` or `ghcr.io/<owner>/brushka-web` tagged with the full commit SHA and `main`. Grype's database updates on its own, so `main` can turn red without a code change (accepted by the owner); the fix is a base image digest bump or an approved ignore entry.
- E2E: workflow `.github/workflows/e2e.yml` (E15-F02-S01, E15-F03-S01), every night and on manual dispatch, not on pull requests. Its jobs `Server e2e` and `Web e2e` run in parallel. Each builds the images from the commit under test, starts a dev compose stack of its own with the e2e overlay, and runs its scenarios. It is not a required check. A failed job keeps the service logs for 7 days, the web job also screenshots and traces of the failed tests.
- CI workflows (`CI`, `Images`, `API contract`, `E2E`) have no Azure access at all.
- CD (deploy) workflow: the only workflow that touches Azure. It authenticates with OpenID Connect federated credentials (no stored Azure secret): one Azure identity per environment, with rights only on that environment's resource group. Each federated credential trusts only jobs in the matching GitHub environment (subject `repo:<owner>/brushka:environment:dev` or `...:environment:prod`), so pull requests and CI jobs cannot obtain an Azure token. The GitHub environment `prod` requires the owner's approval and accepts deployments only from `main`.
- Release flow: after `Images` pushed a tag, CD deploys it to dev: run the `migrate` job, wait for success, update the `cleanup` job to the tag, then `api` and `web`, smoke test `/health/ready`. Prod: the same steps with the same tag after the owner's approval. The previous revision keeps serving while migrations apply; a failed migration stops the deploy. `cleanup` goes first because an image delivers an integration event only to the handlers it contains ([ADR-0031](decisions/0031-transactional-outbox.md)).
- Rollback: update the app to the previous image tag (or reactivate the previous revision) without down migrations, which is safe because migrations are backward compatible ([ADR-0002](decisions/0002-postgresql.md)). Roll `cleanup` back after `api`, so it never runs an older image. `web` and `api` deploy and roll back independently ([ADR-0017](decisions/0017-independent-web-panel.md)).
- Windows client: build, sign (see [cost-model.md](cost-model.md)), produce MSI, publish MSI and an update manifest on our own domain (host decided in E12-F03).

## 4. Operations

- Health: `/health/live` and `/health/ready` as Container Apps probes; external free uptime monitor (to be selected).
- Telemetry: applications use the OpenTelemetry SDK for traces, metrics, and logs; the exporter is chosen in one place in each host's composition (Azure Monitor exporter in Azure, OTLP elsewhere). One Log Analytics workspace and one workspace-based Application Insights per environment, retention 30 days, daily caps 0.1 GB (prod) and 0.05 GB (dev) to stay inside the free 5 GB/month. Container console logs go to the same workspace. No personal data in logs.
- Backups (prod): Container Apps job `backup`, cron nightly: `pg_dump` (custom format) of `brushka_prod` with the backup role, encrypted on the job with a public key (private key kept offline by the owner), uploaded with the job's managed identity to a private container in a Standard LRS storage account. Lifecycle rule deletes blobs after 14 days; blob soft delete keeps them 7 more days, so a backup is fully gone within 21 days ([security and privacy](security-and-privacy.md) section 6). Monthly restore test into a temporary database `brushka_restore_test` on the same server, checked, then dropped; never into `brushka_dev`. No dev backups.
- Updates: PostgreSQL image by digest bump and a documented restart; the VM's OS by the owner; container base images are updated by hand until E01-F04-S08 automates it.
- Runbooks in `/docs/operations/`: deploy, rollback, restore (to the VM and to a new PostgreSQL host), rotate secrets and certificates, VM-side and `proxy_group` setup, move to another cloud.

## 5. Moving to another cloud

Images and environment-variable configuration are portable. Azure-specific parts are the Bicep templates in `/deploy/azure`, the CD workflow, Key Vault secret references, the storage of the panel host's session keys in Key Vault (one class, [ADR-0016](decisions/0016-web-panel-bff.md#session-keys)), and the Azure Monitor exporter registration. A move needs:

1. New deployment files for the target platform (for example Compose on a VM or Kubernetes manifests) and its secret store.
2. PostgreSQL restored from the latest backup on the new host.
3. The telemetry exporter switched to OTLP, then DNS switched to the new endpoints.

## 6. Scaling stages

| Stage | Indicative trigger | Change | Code changes |
|---|---|---|---|
| 0 | MVP | Container Apps, one prod `api` replica, PostgreSQL on the owner's VM | None |
| 1 | CPU or memory pressure on `api` | Larger `api` size (owner approval for budget) | None |
| 2 | Need for more than one API instance or higher availability | Two or more `api` replicas with a Redis backplane or Azure SignalR; managed or dedicated PostgreSQL (owner approval) | Shared rate limit counters before the second replica: all limits are in memory per instance, so N replicas allow up to N times each limit, including the pairing code guessing bounds ([security and privacy](security-and-privacy.md#4-authentication-and-authorization)). Otherwise configuration only |
| 3 | Realtime traffic dominates | Realtime module as a separate container; message broker (for example RabbitMQ or Redis Streams) replaces the in-process delivery of integration events | New adapter for events; module code unchanged |

Invariants that keep these stages cheap: stateless API, environment-based configuration, idempotent background jobs with database-based locking, modules that never read each other's tables, migrations decoupled from API startup.
