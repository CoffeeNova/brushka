# ADR-0035: Docker Compose on Linux servers

Status: Accepted

Supersedes [ADR-0018](0018-azure-container-apps-shared-vm-postgresql.md).

## Context

- The Azure credit behind ADR-0018 is [for development and testing only](https://azure.microsoft.com/en-us/pricing/offers/ms-azr-0059p/), so prod has to be paid with real money.
- The owner pays at most 15 euros per month for preprod and prod together until the product earns money (owner decision of 2027-01-02).
- The credit of $50 per month may be used for development. The owner's own VM takes about $26.5 of it.
- The first user is the owner's own family for a short time (family beta). Other families come later.
- In Container Apps one `api` that always runs costs about $14 per month by our estimate, without a database and an identity provider ([cost model](../cost-model.md)).

## Decision

Each deployed environment is one Linux server with Docker Compose. Everything of the environment runs on it: reverse proxy, `web`, `api`, jobs, PostgreSQL, and Zitadel with Login V2. All servers use the same files in `deploy/server/`. Only the settings file and the secrets differ.

| Environment | Server | Purpose |
|---|---|---|
| `local` | Development PC | Development and tests |
| `dev` | Azure VM with 4 GB memory, paid by the credit. Runs on demand and switches off at night | Build and try out the installation and the deployment. Test data only. May be deleted once `preprod` runs |
| `preprod` | Server with 2 vCPU and 4 GB at a host in the EU | Copy of prod, rehearsal of every release, family beta |
| `prod` | The same type at the same host | External families. Created before the first one joins |

- The environments share no secret, key, or data.
- The host of `preprod` and `prod` is chosen in E01-F05-S09, right before `preprod` is created, because prices and availability change. First candidate is OVHcloud, second Hetzner.
- Traefik is the only public entry: ports 80 and 443, certificates from Let's Encrypt. PostgreSQL has no public port. SSH accepts keys only.
- Zitadel runs on the server of its environment ([ADR-0024](0024-external-identity-provider.md)). This answers E02-F05-S07.
- Secrets are in files on the server that only root can read, with a copy in the owner's password manager. The applications still read only environment variables.
- The session keys of the panel move from Key Vault to a volume of `web` (E01-F05-S08, [ADR-0016](0016-web-panel-bff.md#update-2027-01-02-session-keys-without-key-vault)).
- systemd timers start the jobs `cleanup` (hourly) and `backup` (nightly) as containers ([ADR-0022](0022-scheduled-jobs-as-container-jobs.md)).
- CD connects over SSH with one key per environment. The server lets this key run only the deployment script with a commit SHA.
- A deployment starts the new container next to the old one, waits until it is healthy, lets Traefik switch, and stops the old one. When the new one does not become healthy, the old one stays.
- Docker [restarts a container that exits](https://docs.docker.com/engine/containers/start-containers-automatically/), but not one that hangs. A check of our own restarts those.
- Backups are encrypted on the server and stored at another provider than the server. The place is chosen in E01-F07-S01.
- Monitoring must report a server that is down, so at least the alerts run outside the server. The service is chosen in E01-F08-S01.

## Availability

The goal for `prod` is 99.5 % per month, about 3.6 hours without service. It is a goal and not yet a measured value.

- One server cannot promise more. When it is lost, a new server and a restore take hours, and that month misses the goal.
- PCs keep enforcing offline ([ADR-0010](0010-offline-first-sync.md)). During an outage parents cannot open the panel, change rules, or add time, and a new PC cannot be paired.
- Proof before the first external family: load test (E01-F02-S01), restore on an empty server (E01-F07-S03), alerts (E01-F08-S03), and the downtime measured during the family beta.

This decision is reviewed when one of these happens: customers pay, a second `api` instance is needed, or the downtime misses the goal two months in a row without a lost server as the reason.

## Alternatives

| Option | Why not |
|---|---|
| Kubernetes on one server | It moves containers between servers, and there is only one, so a lost server is the same outage. k3s, the smallest variant, needs [about 1.5 GB of memory](https://docs.k3s.io/reference/resource-profiling), which is all that is free on a 4 GB server. It adds upgrades and manifests to operate. The images and settings would work there without changes |
| Several servers with a replicated database | Needed for 99.9 % and more, far above the budget |
| Container Apps with managed PostgreSQL | About twice the budget |
| `dev` in Container Apps | Bicep, Key Vault, and the deployment would be thrown away, and it would not test what runs in prod |
| `preprod` in Azure too | It has to run all the time for the family beta. A VM with 4 GB then costs about $38 and does not fit the credit, and Microsoft may suspend an instance that runs for more than 120 hours without a break |
| [Oracle Cloud Always Free](https://docs.oracle.com/en-us/iaas/Content/FreeTier/freetier_topic-Always_Free_Resources.htm) | Free, but idle servers may be taken back, creating one can fail for lack of capacity, and the free size was [cut in 2026](https://www.infoq.com/news/2026/07/oracle-cloud-free-tier-limits/) |
| One server for preprod and prod | Cheaper, but a test on preprod can take prod down |

## Consequences

- Nothing is paid for servers until `preprod` exists.
- We do what the platform did in ADR-0018: updates of the OS, secrets, certificates, monitoring, and recovery of a lost server. E01-F07 to E01-F09 cover it.
- During a deployment two `api` containers run for a short time. Rate limits are counted per container, and SignalR clients reconnect, which is acceptable for seconds.
- The vCPUs are shared with other customers. E01-F02-S01 measures the server under the load of 10 families before prod is created.
- Nothing depends on a service that only one host has: another Linux server with Docker, the files, and a backup are enough to move.
- The host is a processor of personal data, so a processor agreement is needed for `preprod` and `prod`.
