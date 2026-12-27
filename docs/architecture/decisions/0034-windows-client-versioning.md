# ADR-0034: Versioning of the Windows client

Status: Accepted

## Context

Nothing set a version, so every build carried the .NET SDK default `1.0.0`. The installer and the updater compare versions: the service refuses an update manifest with a version lower than the installed one ([ADR-0026](0026-client-update-rollback.md), overview section 8.6).

## Decision

Owner decisions of 2026-12-27.

- The version is `major.minor.patch`, numbers only. Windows Installer compares [three numeric fields](https://learn.microsoft.com/en-us/windows/win32/msi/productversion) and has no pre-release suffixes.
- It stays `0.x.y` until the public release, which is `1.0.0`.
- The service, the agent, and the installer share one version. It is set in `src/windows/Directory.Build.props`. The server and the web panel are deployed continuously and are identified by their commit.
- A release raises `minor` when it has new features and `patch` when it only has fixes. Builds between releases differ by the commit, which the .NET SDK already writes into the informational version. The "About" window shows its first 7 characters.
- Releases will be marked with git tags `v<version>`, and the release build takes the number from the tag (E12-F07).

## Consequences

- A build does not say by its number whether it was released. The commit does.
- Until release tags exist, the number in `src/windows/Directory.Build.props` is raised by hand.
