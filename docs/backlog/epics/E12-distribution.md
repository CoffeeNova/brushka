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
| E12-F08 | Antivirus false positive check | Scan the release files with VirusTotal before publishing, and report false positives to the antivirus vendors | MVP | Should | E12-F01, E12-F02 |

Notes: the MSI (E12-F01) creates or checks the data root `%ProgramFiles%\Brushka\data\` with the same code the service uses (`Brushka.Windows.Infrastructure`, [ADR-0030](../../architecture/decisions/0030-windows-client-local-storage.md)), keeps it on upgrade and uninstall, and checks on a test PC that a Windows feature update keeps it.

## Stories

### E12-F07-S01 Release versions from git tags
Milestone: M3 | Status: Todo | Depends on: E01-F04-S01

Acceptance criteria:
- A git tag `v<major.minor.patch>` gives the service, the agent, and the installer that version.
- A tag that is not three numbers, or that is not higher than the last release, fails the release build.
- A build without a tag keeps the version of `src/windows/Directory.Build.props` and its commit.
- The release steps, including who raises `minor` and `patch`, are documented under `docs/operations/`.

Notes: scheme in [ADR-0034](../../architecture/decisions/0034-windows-client-versioning.md). Windows Installer limits the three fields to 255, 255, and 65535. Needed before E12-F01.

### E12-F08-S01 Scan release files with VirusTotal
Milestone: M3 | Status: Todo | Depends on: E12-F01, E12-F02, E12-F07-S01

We learn that an antivirus flags the client before parents do, and have a procedure to get a false positive removed.

Acceptance criteria:
- The release build sends the signed service `.exe`, agent `.exe`, and MSI to VirusTotal after signing and before publishing. These are the same files that are published, compared by SHA-256.
- The build summary shows, for each file, its SHA-256, the report link, the number of detections, and the engines with their detection names.
- The scan never blocks publishing. A detection by any engine adds a yellow warning annotation to the GitHub Actions run (`::warning`) with the file, the engines, and the report link. A detection by Microsoft is named first, because Defender is built into Windows 11.
- A VirusTotal error, timeout, or exceeded quota gives the same kind of warning with the text "not scanned", never a clean result, and publishing continues. The wait for the analysis has a time limit.
- Automated tests cover the result logic: clean, Microsoft detection, other detection, incomplete analysis, and API error. None of them fails the build.
- The API key is a CI secret available only to the release build, not to pull requests, and never appears in logs.
- A runbook under `docs/operations/` describes how to check that a detection is false, how to report it to the vendor (for Microsoft: the [file submission page](https://www.microsoft.com/en-us/wdsi/filesubmission), as a software developer), and how to scan a published version again, since detections can appear after the release.

Notes:
- The scan only finds false positives. Reports to vendors remove them, and a trusted certificate (E12-F06) may make them rarer.
- The [public API](https://docs.virustotal.com/reference/public-vs-premium-api) is free, limited to 4 requests per minute and 500 per day, and must not be used in commercial products or business workflows. Check first that the terms allow our use and that the MSI fits the upload size limit. If they do not, ask the owner; a paid plan needs owner approval.
- Uploaded files are shared outside the project. Send only release files, which are public anyway and contain no secrets or personal data.
- Out of scope: scanning pull request builds, SmartScreen reputation (E12-F05, E12-F06).
