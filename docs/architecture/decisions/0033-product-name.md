# ADR-0033: Product name Brushka

Status: Accepted

## Context

The product was developed under the name Game Over. Nothing is deployed or installed outside development: there is no production, no Azure environment, and no installed client.

## Decision

Owner decision of 2026-12-26: the product name and the code name are both `Brushka`, and the domain is `brushka.com`.

The old name was replaced everywhere, case-sensitive, in paths and contents:

| Old | New | Used for |
|---|---|---|
| `Game Over` | `Brushka` | Product name in texts, emails, page titles, the Windows service display name |
| `GameOver` | `Brushka` | Namespaces, projects, solution, folders, MSBuild names, Windows service name, Zitadel project and organization |
| `gameover` | `brushka` | Databases, images, compose project, claims, cookie, User Secrets IDs, files, Azure resource groups in the docs |
| `GAMEOVER` | `BRUSHKA` | Upper-case variants in tests |
| `game-over` | `brushka` | GitHub repository and its links |

The old name stays only in this ADR and in story E01-F01-S13. Notes of finished stories and older ADRs use the new name too.

## Alternatives

- Rename only what users see: rejected, because the project would keep two names forever.
- Rename later: rejected, because the names of databases, resource groups, and the Windows service would then need a migration.
- Compatibility code for the old name: rejected, because nothing exists that needs it.

## Consequences

- Development state is created again, not migrated.
- The session cookie name changes, so everyone signs in again.
- A trademark search on 2026-12-26 found no mark with this name in classes 9 and 42. Repeat it before the public launch.
