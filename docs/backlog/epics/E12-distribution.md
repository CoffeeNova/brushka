# E12 Client distribution and updates

Goal: parents install the client easily, and it updates itself safely from the first release.

Architecture: [overview](../../architecture/overview.md) section 8.6, [cost model](../../architecture/cost-model.md) section 5.

| ID | Feature | Description | Release | Priority | Depends on |
|---|---|---|---|---|---|
| E12-F01 | MSI installer | WiX installer for service and agent, admin-only install, uninstall reporting, upgrade support, license text included. Only standard MSI tables; no WiX custom action DLLs or runtime binaries in the MSI (ADR-0011) | MVP | Must | E06-F01, E07-F01, E12-F07 |
| E12-F02 | Code signing | Self-signed publisher certificate, signing in CI, list of trusted signer identities in the service and updater (not a single pinned thumbprint), key handling procedure | MVP | Must | E12-F01, E01-F04 |
| E12-F03 | Signed update manifest | Ed25519 release key, manifest generation and signing in CI, publish on our own domain (host decided in this feature, ADR-0018) | MVP | Must | E12-F02 |
| E12-F04 | Updater | Poll and nudge, verify manifest, hash and signer, silent MSI install as SYSTEM, no downgrade by manifest, keep the previous MSI and a database copy, health check after install, automatic local rollback and no retry of the failed version, `ClientUpdateRolledBack` event ([ADR-0026](../../architecture/decisions/0026-client-update-rollback.md)) | MVP | Must | E12-F03, E06-F06 |
| E12-F05 | Download page and onboarding guide | Download page, install guide including the SmartScreen warning, setting children up as standard Windows users, firmware password and BitLocker advice | MVP | Must | E12-F01 |
| E12-F06 | Public code signing | Trusted certificate before public launch. Candidate: SignPath Foundation, requires an open-source decision by the owner (see cost model section 5) | Public | Must | E12-F02 |
| E12-F07 | Release versioning | A release is a git tag `v<version>`; the build of the client takes the version from it ([ADR-0034](../../architecture/decisions/0034-windows-client-versioning.md)) | MVP | Must | E01-F04 |

Notes: the MSI (E12-F01) creates or checks the data root `%ProgramFiles%\Brushka\data\` with the same code the service uses (`Brushka.Windows.Infrastructure`, [ADR-0030](../../architecture/decisions/0030-windows-client-local-storage.md)), keeps it on upgrade and uninstall, and checks on a test PC that a Windows feature update keeps it.

The download page (E12-F05) needs a short address that is easy to type: the parent reads it in the panel on a phone and types it on the child's device (E09-F06-S01). E12-F05 replaces the placeholder "The download link will appear here soon." in the install instructions of the panel (`Features/Devices`).

Notes from E07-F07-S01: recommend a standard Windows account for the child before the installation (E12-F05), because on an administrator account UAC asks for no password and the child could reset the pairing. The installer (E12-F01) writes `Pairing:ConfirmationPage` next to `Server:BaseUrl`, and contains a Release build; E12-F01 checks that it has no `DevelopmentPairing`.

## Stories

### E12-F07-S01 Release versions from git tags
Milestone: M3 | Status: Todo | Depends on: E01-F04-S01

Acceptance criteria:
- A git tag `v<major.minor.patch>` gives the service, the agent, and the installer that version.
- A tag that is not three numbers, or that is not higher than the last release, fails the release build.
- A build without a tag keeps the version of `src/windows/Directory.Build.props` and its commit.
- The release steps, including who raises `minor` and `patch`, are documented under `docs/operations/`.

Notes: scheme in [ADR-0034](../../architecture/decisions/0034-windows-client-versioning.md). Windows Installer limits the three fields to 255, 255, and 65535. Needed before E12-F01.
