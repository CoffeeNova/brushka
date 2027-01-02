# Backlog

Hierarchy: Epic (`E01`) > Feature (`E01-F01`) > Story (`E01-F01-S01`). One file per epic in [epics/](epics/). Stories are added to the epic files when a feature is planned in detail.

Release tags:

- `MVP`: closed beta for about 10 EU families.
- `Public`: needed before public launch, not for the beta.
- `Post-MVP`: later product releases.

Priority inside a release: `Must`, `Should`, `Could`. A beta ships with all `Must` items; `Should` items ship if they fit; `Could` items are cut first.

## MVP epics

| Epic | Title | Goal |
|---|---|---|
| [E01](epics/E01-platform.md) | Platform foundation | Repository, CI/CD, infrastructure, backups, observability |
| [E02](epics/E02-identity.md) | Identity and access | Parent accounts and device identities at the external provider, external login, recovery |
| [E03](epics/E03-family.md) | Family management | Families, children, co-parents, PINs |
| [E04](epics/E04-devices.md) | Device enrollment | Pairing PCs, mapping Windows accounts to children |
| [E05](epics/E05-policies.md) | Screen time policies | Rules, device and shared limits, grants, requests, shared policy engine |
| [E06](epics/E06-windows-service.md) | Windows service | Session tracking, accounting, enforcement, sync, offline |
| [E07](epics/E07-windows-agent.md) | Windows agent UI | Tray, warnings, overlay, PIN prompt, pairing UI |
| [E08](epics/E08-anti-tamper.md) | Anti-tamper | Bypass protection, tamper events, bypass test suite |
| [E09](epics/E09-web-panel.md) | Parent web panel | All parent screens, responsive, live updates |
| [E10](epics/E10-theming.md) | Theming | Design tokens, runtime switch in both clients, three themes |
| [E11](epics/E11-realtime-notifications.md) | Realtime and notifications | SignalR hub, email notifications |
| [E12](epics/E12-distribution.md) | Client distribution and updates | Installer, signing, auto-update, onboarding guide |
| [E13](epics/E13-privacy.md) | Privacy and compliance | GDPR basics: notice, export, deletion, retention |
| [E14](epics/E14-beta.md) | Closed beta program | Invite-only access, feedback, beta exit criteria |
| [E15](epics/E15-e2e-scenarios.md) | End-to-end scenarios | Scenario catalog and automated server and panel scenarios against built images |

Post-MVP epics: [post-mvp.md](epics/post-mvp.md).

## Milestones (MVP)

| Milestone | Content | Done when |
|---|---|---|
| M0 Foundation | E01-F01, E01-F03, E01-F04, E02-F05 spike on OpenIddict flows | Skeleton builds in CI |
| M1 Walking skeleton | Thin slice through E02, E03, E04, E05, E06, E07: register, create family, pair a PC, map an account, set a daily limit, PC enforces with a basic overlay. Runs on the local dev stack, with the temporary look | The Windows 11 test VM is controlled end to end from the web panel of the local dev stack |
| M1.5 Dev deployment | E01-F05 and E01-F06 for `dev` on an Azure VM, the identity provider (E02-F05-S08), the email provider (E11-F02-S02) | The M1 scenario passes against `dev` |
| M2 Feature complete | All remaining `Must` features | Every MVP `Must` feature accepted |
| M3 Beta hardening | `preprod` at a host in the EU (E01-F05-S09, S10), backups (E01-F07), monitoring (E01-F08), runbooks (E01-F09), then the family beta on `preprod` with the owner's family. E08 bypass test suite, E12 updates, E13 privacy, load test (E01-F02), then prod (E01-F05-S07, E01-F06-S02) | Bypass checklist passes, load test passes, restore test passes, an alert reached the owner, downtime of the family beta within 99.5 %, auto-update tested from N-1 to N, the family beta left no open blocker, prod runs |
| M4 Beta launch | E14 onboarding of families on `prod` | First external families onboarded |

## Stories

Stories are written per milestone, just before the milestone starts. Current coverage: **M0, M1, M1.5**, and the platform part of **M3** (E01). M2 and the rest of M3 have single stories only.

Story format (in the epic file, under `## Stories`):

```
### E01-F01-S01 Title
Milestone: M0 | Status: Todo | Depends on: E01-F01-S02

Short description of the outcome.

Acceptance criteria:
- Checkable statement, ideally an automated test.

Notes: constraints, hints, out of scope.
```

Statuses: `Todo`, `In progress`, `Blocked`, `Done`, `Superseded by <ID>` (closed without merging, the named story replaces it), `Dropped` (will not be built and nothing replaces it; the story says why). A story is sized to 1-3 days of work for one developer with AI agents; split it if larger.

### M0 story order (14 stories)

1. E01-F01-S01..S05 (skeleton).
2. In parallel: E01-F03-S01..S02 (dev environment), E01-F04-S01..S06 (CI, code inspection, and images).
3. E02-F05-S01 (OpenIddict spike).

E01-F02-S01 (load test of the server) moved to M3: it needs the SignalR hub and the sync endpoint and must finish before prod is created ([ADR-0035](../architecture/decisions/0035-docker-compose-servers.md)).

### M1 story order (70 stories, walking skeleton)

Three tracks; within a track follow the order, across tracks follow the `Depends on` fields.

1. Server: E01-F04-S07, E10-F01-S01, E03-F01-S02, E02-F01-S01, E15-F01-S01, E01-F01-S06, E02-F01-S02, E02-F05-S05, E02-F05-S02, E02-F05-S06, E02-F01-S06, E02-F05-S03, E02-F05-S04, E02-F01-S08, E03-F01-S01, E02-F02-S01, E02-F02-S03, E03-F02-S01, E05-F01-S01, E04-F01-S01, E04-F01-S02, E04-F02-S01, E01-F01-S09, E04-F01-S04, E05-F02-S01, E01-F01-S12, E01-F03-S08, E01-F03-S09, E06-F06-S01, E05-F02-S02, E04-F03-S01, E15-F02-S01, E01-F01-S08, E01-F01-S11, E01-F01-S13, E01-F01-S14.
2. Web panel: E09-F11-S01, E09-F11-S02, E09-F11-S03, E09-F01-S01, E01-F03-S10, E09-F01-S03, E09-F07-S01, E09-F06-S01, E09-F06-S02, E09-F03-S01, E15-F03-S01, E15-F03-S02.
3. Windows: E06-F01-S01, E06-F01-S02, E01-F03-S04, E06-F05-S01, E06-F01-S04, E06-F02-S01, E06-F08-S01, E07-F01-S01, E07-F09-S01, E07-F07-S01, E07-F01-S02, E04-F01-S03, E04-F02-S02, E06-F03-S01, E06-F01-S07, E06-F03-S02, E06-F06-S02, E07-F04-S01, E07-F01-S03, E06-F04-S01.
4. Finish: E01-F03-S11 (the test VM reaches the local dev stack), E01-F03-S05 (M1 end-to-end scenario).

Owner decision of 2027-01-01: M1 is accepted on the local dev stack. The deployment to `dev` is M1.5, and the design stories E07-F09-S02 and E07-F09-S03 moved to M2, because M1 screens do not wait for the design.

### M1 acceptance scenario

On the local dev stack: a parent registers, verifies email (dev mail catcher), creates a family and a child, pairs a Windows 11 test VM with a code, maps a standard Windows account to the child, sets today's limit to 2 minutes. The child signs in on the VM, after 2 minutes the overlay appears; killing the agent leads to logoff within the grace period; disconnecting the network does not stop enforcement; usage appears in the database after reconnect.

### M1.5 story order (12 stories, dev deployment)

1. Decisions: E01-F05-S01 and E02-F05-S07 (done: one Linux server per environment, Zitadel on it), E11-F02-S02 (email provider).
2. Code: E01-F05-S08 (session keys without Key Vault).
3. Environment: E01-F05-S02, E01-F05-S03, E02-F05-S08, E01-F05-S04, E01-F05-S05.
4. Deployment: E01-F06-S01, E01-F05-S06.
5. Finish: E01-F06-S03 (the M1 scenario against `dev`).

### M3 platform story order (14 stories)

1. Preprod: E01-F05-S09 (choose the host), E01-F05-S10 (server).
2. Before the family beta: E01-F07-S01, E01-F07-S02, E01-F07-S03 (backups), E01-F08-S01, E01-F08-S03, E01-F08-S02 (monitoring), E01-F09-S01 (operate a server).
3. Before the first external family: E01-F02-S01 (load test), E01-F09-S02 (rotate secrets), E01-F05-S07 (prod), E01-F06-S02 (promote a tag).

E01-F08-S04 (client error reports) does not block either.

## MVP scope summary

See [../product/mvp-scope.md](../product/mvp-scope.md).
