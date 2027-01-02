# Cost Model

Budget: **at most 15 euros per month for all Brushka resources (preprod and prod together)** until the product earns money (owner decision of 2027-01-02). Any new paid resource requires owner approval and an update to this file.

Hosting design: [ADR-0035](decisions/0035-docker-compose-servers.md). `dev` is paid by the Azure credit of the owner's Visual Studio subscription, which is [for development and testing only](https://azure.microsoft.com/en-us/pricing/offers/ms-azr-0059p/).

## 1. Hosting

### dev: Azure credit

Prices for North Europe, retrieved 2027-01-02 from the [Azure Retail Prices API](https://prices.azure.com/api/retail/prices).

| Item | Calculation | $ per month |
|---|---|---|
| Disk (Standard SSD E6) and static IPv4 address | 4.80 + 730 h x 0.005, always billed | 8.45 |
| VM B2als_v2 (2 vCPU, 4 GB), 8 hours on every day | 240 h x 0.0408 | 9.79 |
| **`dev`** | | **~18** |
| The owner's own VM | [ADR-0018](decisions/0018-azure-container-apps-shared-vm-postgresql.md) | ~26.5 |
| **Used of the credit of $50** | | **~45** |

Running all the time, the VM alone costs $29.78 and the credit is not enough. When the credit is used up, everything in the subscription stops until the next month, the owner's own VM included. Therefore the VM switches off at night, and a budget alert warns the owner (E01-F05-S02).

### preprod and prod: real money

Candidates with 4 GB memory, prices from the sites of the hosts, retrieved 2027-01-02. E01-F05-S09 decides.

| Host | One server | Two servers with VAT (19 to 23 %) | State on 2027-01-02 |
|---|---|---|---|
| [OVHcloud VPS-1](https://www.ovhcloud.com/en-ie/vps/) | from 3.81 euros without VAT | ~9.1 to 9.4 euros | First candidate. Contract length behind "from", availability, and processor agreement not checked |
| [Hetzner CX23](https://www.hetzner.com/cloud/cost-optimized/) | 5.99 euros without VAT, with IPv4 | ~14.3 to 14.7 euros | Second candidate. Not available, like the other types of this line |
| [netcup VPS 500](https://www.netcup.com/en/server/vps) | 9.50 euros with 19 % VAT | ~19 euros | Over budget |

Until prod exists, only one server is paid.

| Other item | Source | Euros per month |
|---|---|---|
| Backup storage | free or nearly free, chosen in E01-F07-S01 | to be verified |
| Monitoring | free plan, chosen in E01-F08-S01 | to be verified |
| Email provider | free plan, chosen in E11-F02-S02 | to be verified |
| Images on GitHub Container Registry | [free for public packages](https://docs.github.com/en/billing/concepts/product-billing/github-packages) | 0 |
| Domain name | the owner has one | 0 |

## 2. Load assumptions

10 families x (2 parents x 2 devices + 2-3 child PCs) = about 60-70 concurrent WebSocket connections and a few requests per minute. SignalR keep-alive defaults to 15 seconds ([docs](https://learn.microsoft.com/en-us/aspnet/core/signalr/configuration)).

## 3. Sizing (estimate, not measured)

All candidates have 2 shared vCPU, 4 GB memory, and at least 40 GB disk.

| Use | Memory |
|---|---|
| Sum of the container limits, with one running job ([deployment](deployment.md#1-topology)) | ~1.9 GB |
| Operating system and Docker | ~0.5 GB (estimate) |
| Free | ~1.6 GB |

Measured so far: `api` used about 32 MB when idle (2026-12-03), Zitadel 250 to 350 MB and 3 to 4 % of a vCPU when idle (spike of 2026-12-09). E01-F02-S01 measures the whole server under load and records it here.

## 4. Rejected options and why (price driven)

Azure prices are list prices in US dollars, region North Europe, retrieved 2026-12-05 from the [Azure Retail Prices API](https://prices.azure.com/api/retail/prices).

| Option | Monthly | Reason |
|---|---|---|
| Azure Container Apps for prod, without a database | ~$16 | One `api` that always runs ($14.31) and `web` with scale to zero (~$1.4), after the free grant |
| Oracle Cloud Always Free | 0 | No guarantees ([ADR-0035](decisions/0035-docker-compose-servers.md)) |
| One server for preprod and prod | half the price | A test on preprod can take prod down |
| Kubernetes (k3s) on each server | a server with 8 GB instead of 4 GB | No gain with one server per environment ([ADR-0035](decisions/0035-docker-compose-servers.md#alternatives)) |
| Zitadel Cloud | $0 or from $100 | The free plan has 100 daily active users, and each PC probably counts as one ([pricing](https://zitadel.com/pricing)) |
| Container Apps environment in our own VNet (private access to the VM) | ~$25 per environment | One Standard load balancer and two static Standard public IPs ($3.65 each) per external environment ([managed resources](https://learn.microsoft.com/en-us/azure/container-apps/custom-virtual-networks#managed-resources)); load balancer price estimated, not verified through the price API |
| Azure Database for PostgreSQL Flexible B1ms + 32 GB | ~$17.2 | Over budget alone ($0.018/hour plus $0.1265/GB-month) |
| App Service B1 Linux, four apps in one plan, VNet integration | ~$13.5 | Without a database; rejected by the owner when Azure was planned, and the database does not fit the budget |
| Azure SignalR Standard | ~$49 (at $1.61/unit/day) | Over budget; Free tier allows only 20 connections ([pricing](https://azure.microsoft.com/en-us/pricing/details/signalr-service/)) |
| Azure App Configuration Standard | ~$36 ($1.2/day) | Not needed: environment variables cover configuration |
| Azure SQL free tier | $0 | Open connections prevent auto-pause; an always-on API exhausts 100,000 vCore-seconds in days ([docs](https://learn.microsoft.com/en-us/azure/azure-sql/database/free-tier)) |
| Cosmos DB free tier | $0 | Azure-only, cannot run in a container |

## 5. Code signing

**Decision (owner): free option only.** The client is signed with a self-signed certificate that the service and updater pin by thumbprint. SmartScreen warnings at install are accepted for the closed beta. Revisit before public launch, or earlier if Smart App Control blocks the self-signed client (E12-F02-S01).

Options considered:

**Code signing for the Windows client.** Without signing, Windows SmartScreen warns users at install, and the IPC signature check has to rely on a self-managed certificate instead of a trusted one.

| Option | Cost | Notes |
|---|---|---|
| Azure Trusted Signing, Basic | $9.99/month (Retail Prices API) | Over budget together with the servers. Eligibility rules for individuals not verified |
| Commercial OV code signing certificate | Yearly fee, price not verified | Hardware token or cloud HSM required by current CA rules (not verified) |
| No public signing in MVP (self-signed, pinned by the service) | $0 | SmartScreen warnings at install; acceptable for a closed beta of 10 families |
| [SignPath Foundation](https://signpath.org) | $0 for open source | Candidate for public launch. Conditions below |

SignPath Foundation conditions (from the [code of conduct](https://signpath.org/terms), marked "Draft" by the publisher, and [docs](https://docs.signpath.io/origin-verification), retrieved 2026-11-29):

- All components under an OSI-approved license, no proprietary parts, no commercial dual licensing. With one repository this means the whole repository is public.
- The project must already be released in the form to be signed before it is accepted, so the beta ships self-signed in any case.
- Builds on GitHub-hosted runners with origin verification (repository, branch, commit, build job, reproducible settings from source control). Manual approval of every release.
- Team roles (Authors, Reviewers, Approvers) and MFA for all members. Whether a single maintainer qualifies is not stated.
- The certificate is issued to "SignPath Foundation", not to the project.
- A "Code signing policy" section with fixed text, team members, and a privacy statement on the home and download pages.
- Software that sends user data to systems not chosen by the user must show a privacy policy during installation and offer options to disable this. The software must not change system configuration without warnings and must offer uninstallation. No malware or potentially unwanted programs (not defined). Parental-control software is not mentioned.
- Acceptance is not guaranteed; the certificate can be revoked without notice if the code of conduct is violated.

Client design consequence: the service and updater must not pin a single certificate thumbprint. They check against a configured list of trusted signer identities (shipped in the signed client and changed only through a signed update), so the client can move from the self-signed certificate to a SignPath certificate, and through certificate renewals, without breaking updates.
