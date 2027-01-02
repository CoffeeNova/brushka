# ADR-0018: Azure Container Apps with PostgreSQL on a shared VM

Status: Superseded by [ADR-0035](0035-hetzner-docker-compose.md). Nothing of it was built.

Supersedes [ADR-0003](0003-single-vm-docker-compose.md).

## Context

- The owner does not want Brushka on a self-managed VM with Docker Compose (ADR-0003): it cannot use Azure Key Vault and Application Insights natively, leaves container rollout and revision rotation to us, and is closer to on-premises than to a cloud product. The owner plans to stay on Azure for a long time and wants a managed container platform.
- The subscription is a Visual Studio Professional subscription with $50/month credit and a spending limit: when the credit is used up, all resources stop until the next billing month ([docs](https://learn.microsoft.com/en-us/azure/cost-management-billing/manage/spending-limit)). It already runs the owner's personal VM `Vpn` (Standard_B1ms, 2 GiB, North Europe, about $26.5/month), which cannot be removed.
- The owner wants separate `dev` and `prod` environments and nightly backups of the prod database.
- A Container Apps environment in our own VNet (needed for private access to the VM) is billed in addition for one Standard load balancer and two static Standard public IPs when external ([managed resources](https://learn.microsoft.com/en-us/azure/container-apps/custom-virtual-networks#managed-resources)): about $25 per environment. Without our own VNet, outbound IPs of an environment might change over time ([networking](https://learn.microsoft.com/en-us/azure/container-apps/networking)).

## Decision

- Two Azure Container Apps environments, `dev` and `prod`, in North Europe, without own VNet (workload profiles type, Consumption profile only), each in its own resource group (`brushka-dev`, `brushka-prod`) with nothing shared between them.
- Apps: `api` (0.25 vCPU / 0.5 GiB; prod min 1, max 1 replica, so SignalR needs no backplane; dev min 0) and `web`, the panel host (0.25 vCPU / 0.5 GiB, min 0). Jobs: `migrate` (manual trigger) in both, `cleanup` (hourly cron, [ADR-0022](0022-scheduled-jobs-as-container-jobs.md)) in both, `backup` (nightly) in prod.
- PostgreSQL runs as a container on the owner's VM `Vpn` (resource group `proxy_group`), one server with databases `brushka_dev` and `brushka_prod`. It is reachable over the internet: the NSG allows its port only from the service tag `AzureCloud.NorthEurope`, and the server accepts only TLS connections with a client certificate and a password per role (`hostssl`, `scram-sha-256`, `clientcert=verify-full`, certificate name equal to the role name), and clients verify the server with `SSL Mode=VerifyFull` against a private CA.
- Secrets in one Key Vault per environment, injected as environment variables through Container Apps secret references; the application code reads only environment variables. One exception: the panel host reads and writes its session keys in Key Vault itself ([ADR-0016](0016-web-panel-bff.md#session-keys)).
- Telemetry through the OpenTelemetry SDK; the exporter is chosen in one place in the host composition (Azure Monitor exporter in Azure). One Log Analytics workspace and one Application Insights resource per environment, with daily caps under the free allowance.
- CI workflows have no Azure access. Only the CD workflow deploys, through one federated credential per environment that trusts only jobs in the matching GitHub environment; `prod` needs the owner's approval. Changes in `proxy_group` and on the VM are done by runbook, never by a pipeline.
- Prod backups: nightly encrypted `pg_dump` to Blob Storage in `brushka-prod`, 14-day lifecycle plus 7-day soft delete (fully gone within 21 days), monthly restore test into a temporary database (never into dev).
- `prod` is created before the first external family joins; a cost and sizing spike (E01-F02-S01) must finish first.
- Budget: at most $20/month for all Brushka resources (dev and prod together).

## Alternatives

- Container Apps in our own VNet with private access to the VM: about $69/month for Brushka (load balancer and public IPs per environment); over budget even with one environment.
- App Service B1 Linux with all four apps in one plan and VNet integration (no extra charge): about $13.5/month, private database, but no revisions or slots and dev and prod share one core and subnet. Rejected by the owner; fallback if the spike shows Container Apps above budget.
- Container Apps with Azure Database for PostgreSQL Flexible B1ms: about $32-34/month; the database alone is about $17.2.
- Docker Compose on the personal VM (ADR-0003 on another VM): rejected for the reasons in Context.
- Private tunnel from Container Apps to the VM through a third-party mesh VPN: extra vendor and moving parts.
- Downsizing the personal VM to 1 GiB (Standard_B2ats_v2, $7.45/month) to free budget: the owner keeps the RDP desktop, which does not fit with PostgreSQL in 1 GiB.
- Azure SignalR: Free tier allows 20 connections; Standard costs $1.61 per unit per day.
- A separate small VM for PostgreSQL: the subscription total exceeds the credit.

## Consequences

- About $18/month for Brushka once prod exists, about $2/month before; subscription forecast about $44.5 of $50 ([cost model](../cost-model.md)).
- No high availability: one prod API replica, one PostgreSQL instance on the owner's VM. Clients enforce offline ([ADR-0010](0010-offline-first-sync.md)).
- The database port is reachable from Azure North Europe addresses; protection relies on TLS, client certificates, and passwords. The owner accepted this for the MVP.
- Prod `api` is assumed billed at the active rate all month because open WebSocket connections most likely count as requests in progress (hypothesis). The spike measures it; if projected cost exceeds $20/month, the owner decides between App Service B1 and a change to the client connection model.
- Images stay multi-arch and portable; the production Compose stack is no longer maintained. Moving to another platform needs new deployment files ([deployment](../deployment.md) section 5).
- A forgotten RDP desktop session on the VM uses the burstable CPU credits and slows PostgreSQL; the owner logs off RDP sessions instead of disconnecting.

## Update 2027-01-01: prod is open

The credit of a Visual Studio subscription is [for development and testing only](https://azure.microsoft.com/en-us/pricing/offers/ms-azr-0059p/). Production must run on a regular subscription, and Microsoft may suspend an instance that is used for production or runs for more than 120 hours without a break. This was not known when this decision was made.

- The decision stands for `dev`.
- Where prod runs, its database included, is open. The spike E01-F05-S01 compares the options, and the owner decides.
- Until then nothing is created for prod, and the prod parts of this ADR are only a plan.

## Update 2027-01-02: preprod instead of dev

The owner is the only developer and develops on the local stack, so a shared development environment has no user. A rehearsal of every release before prod is needed.

- The environments are `local`, `preprod`, and `prod`. `preprod` replaces `dev` everywhere in this ADR: resource group `brushka-preprod`, database `brushka_preprod`, GitHub environment `preprod`. `dev` was never created.
- `preprod` copies prod: same platform, topology, way of deployment, and image versions. Secrets, identities, and data are separate. Size and replica counts may be smaller to save cost.
- The database of `preprod` is kept between releases, so that migrations run against existing data. Data of external families never goes there.
- This replaces "The decision stands for `dev`" in the update above: E01-F05-S01 decides the platform of both environments, and nothing is created for `preprod` before that. If prod stays on Azure, `preprod` may stay in the current subscription, if the terms allow it.
- Rejected: keeping `dev` next to `preprod`, which costs more and has no user; `preprod` on another platform than prod, which would not test the deployment, network, and secrets of prod.
