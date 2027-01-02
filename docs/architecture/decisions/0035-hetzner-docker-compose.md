# ADR-0035: Docker Compose on Hetzner servers

Status: Accepted

Supersedes [ADR-0018](0018-azure-container-apps-shared-vm-postgresql.md).

## Context

- The credit behind ADR-0018 is [for development and testing only](https://azure.microsoft.com/en-us/pricing/offers/ms-azr-0059p/), so prod has to be paid with real money.
- The owner pays at most 15 euros per month for preprod and prod together until the product earns money (owner decision of 2027-01-02).
- `preprod` copies prod: same platform, topology, and way of deployment (owner decision of 2027-01-02).
- The first user is the owner's own family for a short time (family beta). Other families come later.
- In Container Apps one `api` that always runs costs about $14 per month by our estimate, without a database and an identity provider ([cost model](../cost-model.md)).

## Decision

- Each environment is one Linux server at Hetzner Cloud in Germany or Finland, type CX23 (2 shared vCPU, 4 GB memory, 40 GB disk), with Docker Compose. Everything of the environment runs on it: reverse proxy, `web`, `api`, jobs, PostgreSQL, and Zitadel with Login V2.
- `preprod` is created first and hosts the family beta. `prod` is a second, new server, created before the first external family joins. The servers share no secret, key, or data.
- Both use the same files in `deploy/server/`. Only the settings file and the secrets differ.
- Traefik is the only public entry: ports 80 and 443, certificates from Let's Encrypt. PostgreSQL has no public port. SSH accepts keys only.
- Zitadel runs on the server of its environment ([ADR-0024](0024-external-identity-provider.md)). This answers E02-F05-S07.
- Secrets are in files on the server that only root can read, with a copy in the owner's password manager. The applications still read only environment variables.
- The session keys of the panel move from Key Vault to a volume of `web` (E01-F05-S08, [ADR-0016](0016-web-panel-bff.md#update-2027-01-02-session-keys-without-key-vault)).
- systemd timers start the jobs `cleanup` (hourly) and `backup` (nightly) as containers ([ADR-0022](0022-scheduled-jobs-as-container-jobs.md)).
- CD connects over SSH with one key per environment. The server lets this key run only the deployment script with a commit SHA.
- Backups are encrypted on the server and stored at another provider than Hetzner. The place is chosen in E01-F07-S01.
- Monitoring must report a server that is down, so at least the alerts run outside the server. The service is chosen in E01-F08-S01.

## Alternatives

| Option | Why not |
|---|---|
| Container Apps with managed PostgreSQL | About twice the budget |
| Beta on Azure, prod elsewhere | Bicep, Key Vault, and the deployment would be thrown away after the beta. A separate VM like the owner's costs about $24 and does not fit the credit |
| [Oracle Cloud Always Free](https://docs.oracle.com/en-us/iaas/Content/FreeTier/freetier_topic-Always_Free_Resources.htm) | Free, but idle servers may be taken back, creating one can fail for lack of capacity, and the free size was [cut in 2026](https://www.infoq.com/news/2026/07/oracle-cloud-free-tier-limits/). Possible fallback, the images support arm64 |
| One server for both environments | Saves about 6 euros, but a test on preprod can take prod down |
| Kubernetes | More to operate than one developer needs for one server |

## Consequences

- About 12 euros per month without VAT for both servers, half of it until prod exists ([cost model](../cost-model.md)).
- We do what the platform did in ADR-0018: updates of the OS, secrets, certificates, monitoring, and recovery of a lost server. E01-F07 to E01-F09 cover it.
- One server per environment is a single point of failure. While it is down, the panel does not work and PCs keep enforcing offline ([ADR-0010](0010-offline-first-sync.md)).
- A deployment restarts `api` and `web`, so they are away for some seconds.
- The vCPUs are shared with other customers. E01-F02-S01 measures the server under the load of 10 families before prod is created. A larger type needs a short stop and the owner's approval of the cost.
- Nothing depends on a service that only Hetzner has: another Linux server with Docker, the files, and a backup are enough to move.
- Hetzner is a processor of personal data. The [data processing agreement](https://docs.hetzner.com/general/general-terms-and-conditions/data-privacy-faq/) is concluded in the customer account.
