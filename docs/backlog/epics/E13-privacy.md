# E13 Privacy and compliance

Goal: the closed beta meets GDPR basics for EU families.

Architecture: [security](../../architecture/security-and-privacy.md) section 7.

| ID | Feature | Description | Release | Priority | Depends on |
|---|---|---|---|---|---|
| E13-F01 | Privacy notice and beta terms | Short notice listing data, purposes, sub-processors, retention; acceptance at sign-up; guardian confirmation when adding children | MVP | Must | E02-F05 |
| E13-F02 | Data export | Parent exports all family data as JSON | MVP | Must | E03-F01 |
| E13-F03 | Account and family deletion | Hard delete with backup expiry; covers external-login accounts | MVP | Must | E03-F07 |
| E13-F04 | Retention jobs | Usage intervals 90 days then aggregates, aggregates and audit 1 year, idempotent scheduled jobs | MVP | Must | E05-F02, E06-F06, E08-F04 |
| E13-F05 | Records of processing | Owner-maintained record in `docs/operations/` | MVP | Should | |
| E13-F06 | Legal review | Professional review of notice, terms, and processing before public launch | Public | Must | E13-F01 |
| E13-F07 | Impact assessment and breach procedure | Data protection impact assessment (DPIA) for the beta, or a written reason why none is needed, and a short procedure for a data breach | MVP | Must | |

Notes on E13-F01 and E13-F03 ([ADR-0024](../../architecture/decisions/0024-external-identity-provider.md)): sign-up happens at the identity provider; Zitadel can show links to the privacy notice and terms at registration and requires their acceptance ([external links](https://zitadel.com/docs/guides/manage/console/default-settings#external-links)). Deleting a parent account also deletes it at the provider. Zitadel deletes a user by changing its state and keeps the event history for audit ([user deletion](https://zitadel.com/docs/guides/manage/user/self-deletion)); whether personal data in old events can be erased must be settled before the first external family.

Notes on E13-F07: Brushka observes children systematically. The [guidelines on impact assessments](https://collab.dpa.gr/wp-content/uploads/2023/07/WP29-wp248-Guidelines-on-Data-Protection-Impact-Assessment-DPIA_en.pdf) (WP248) name systematic monitoring and vulnerable people, children included, as two of their criteria, and expect an assessment when two are met. The list of the responsible authority can differ, so check it. The breach procedure says who decides, whom to inform, and how fast ([GDPR Art. 33](https://gdpr-info.eu/art-33-gdpr/) and [Art. 34](https://gdpr-info.eu/art-34-gdpr/)). Finish both before the first external family. This is not legal advice.

Notes on E13-F04: it covers the audit log only when E03-F06 (`Should`) ships.

Notes on E13-F04 (from E05-F02-S01): delete rows of `policies.child_policy_versions` once the version that replaced them is older than 1 year. The current policy is another table and never expires.

Notes on E13-F04 (from E06-F06-S01): delete rows of `usage.usage_intervals` that started more than 90 days ago, and rows of `usage.daily_usage` older than 1 year.

Notes on E13-F04 (from E02-F01-S02): scheduled retention work uses the mechanism of [ADR-0022](../../architecture/decisions/0022-scheduled-jobs-as-container-jobs.md): `ICleanupJob` implementations run by the `cleanup` host command in a container job, never a hosted service in the API.
