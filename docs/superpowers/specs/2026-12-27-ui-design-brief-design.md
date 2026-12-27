# UI design brief: design

Story: E07-F09-S01
Communication: none

## Intent

A human designer will design the whole Brushka interface in Figma: brand, web panel, Windows agent, emails, installer, and download page. She needs one document that explains the product and lists every screen and state, existing and planned, so she can work without reading code or the backlog. This story writes that document. It replaces the old E07-F09-S01, which covered only the Windows agent and also included building the styles.

Goals:

- One English document, `docs/design/ui-design-brief.md`, that the designer translates herself.
- Every known MVP screen, window, menu, dialog, email, and message is listed with its purpose, content, actions, and states.
- The backlog shows what waits for the design.

Non-goals: mockups, code, token changes, texts in other languages, design of post-MVP features.

Anti-goals: a brief that prescribes the look; a brief that needs the backlog or ADRs to be understood; a screen presented as settled when its behavior is still open.

## Decided by the owner (2026-12-27)

| Decision | Reason |
|---|---|
| The story covers all UI of the project, not only the agent | One designer, one design |
| The designer creates the visual style, logo, and mascot. The brief describes users, situations, and product promises, not the look | She has the experience |
| One theme now. Dark and child-friendly themes come later | Smaller first scope |
| Existing tokens and their values do not limit the designer. Tokens are changed to fit the design | Design comes first |
| The document is in English | Repository rule; she translates it |
| One document, work in three stages, the owner accepts each stage | The style is approved before dozens of screens are drawn |
| The panel starts with temporary styles and is restyled later | Development does not wait for the designer |

## Approaches considered

- A (chosen): one document, work in stages. Needs an acceptance after each stage.
- B: one document, screens grouped by product only. Simplest, but a rejected style means redrawing everything, and the order of work is unclear.
- C: a general brief plus a file per product. Easier to update in parts, harder to translate, rules drift apart.

## Architect's calls (the owner may override)

- The single theme is light.
- Colors and text styles in Figma are named by role (for example "surface", "accent"), so that later themes need no redrawing. The designer chooses the set of roles.
- Panel frames: 360 px wide (phone, designed first) and 1440 px (desktop). Agent windows at 100% scaling; the overlay at 1920 x 1080 plus one check on a small screen.
- Accessibility target: WCAG 2.2 level AA for contrast, visible focus, and target size. Meaning is never shown by color alone.
- Mockup texts are in English. Layouts must hold longer texts: the panel in English and Russian; the agent and the emails in English, Russian, Spanish, French, Italian, Brazilian Portuguese, and Simplified Chinese.
- Fonts: system fonts are the default because nothing is bundled today. The designer may propose a font, but it must support Latin and Cyrillic and be approved first: the usual license of free fonts, SIL OFL, is not on the ADR-0011 allowlist, so bundling one needs an ADR update.
- Third-party icons, illustrations, and stock images need a license that allows redistribution in an open-source product, and are listed with source and license.

## Structure of the brief

1. What Brushka is: product, users (parent, second parent, child, grandparent with a PIN), promises (transparent to the child, no hidden monitoring, minimal data, free).
2. What we ask for: brand, component library, screens; what is out of scope.
3. Stages, deliverables, and acceptance of each stage.
4. Rules for all screens: platforms and sizes, languages, accessibility, theme naming, fonts, licenses, common states (loading, empty, error, no connection, no permission, success), tone of texts for a parent and for a child.
5. Technical limits per product, in plain words.
6. Screen catalog by product. Each entry: ID, stage, who sees it and when, content, actions, states, status (exists, planned, open).
7. Main user journeys that connect the screens.
8. Figma file structure, naming, and handover (component states, exports, icon sizes, prototype links).
9. Open questions: who decides and which screens they affect.
10. Later ideas, one paragraph, no mockups.

A glossary explains the product words (family, child profile, PC, Windows account, grant, limit, PIN).

## Screen catalog scope

Stage 1 is the style: logo, mascot, palette, type, and three trial screens (marked 1). Stage 2 is what M1 development waits for. Stage 3 is the rest of the MVP.

| Product | Stage 1 | Stage 2 | Stage 3 |
|---|---|---|---|
| Windows agent | Time-is-up overlay, pairing window | Application and tray icon, tray tooltip content, tray menu, "About", overlay states (time is up, warning before an unexpected end, countdown before sign-out, sign-in without time), pairing states (renewed code, success with the family, error, reset, stopped after 24 hours), "This PC is not set up yet" | Tray popup, warnings at 15, 5, and 1 minutes, outside allowed hours, parent PIN prompt, request more time, unpaired, report a problem, language |
| Web panel | Dashboard on a phone | Shell (navigation, account menu, footer with source link), signed-out page, failed sign-in, incomplete sign-out, not found, service unavailable, create family, children list and form, remove child, add PC (code, preview, name, attempts left, success), devices list, device page with account mapping, admin badge, daily limits (per weekday, shared and per PC, unlimited, conflict with another parent's change) | Dashboard on desktop with live states, allowed hours, extra time, lock now, presets, request inbox, usage reports, device rename, status and unpair, admin warning with guide, members, invitation, accept invitation, transfer and leave, PINs, audit log, delete family, alerts, profile and choice of login, language, external logins, sessions, notification preferences, export, account deletion, privacy notice and terms, guardian confirmation, invite code, feedback |
| Sign-in pages (Zitadel) | | Logo, colors, and font for the existing pages | |
| Emails | | | Shared layout; invitation, tamper alert, silent device, time request (verification and password reset emails are sent by Zitadel) |
| Installer and download page | | | Installer images and icon, download page, install guide |

Theme choice and the dark and child-friendly themes are named as later work, not as screens to draw. "Screen time control is off" (E06-F01-S06) and invite-only sign-up (E14-F01) are marked open, because their behavior is not decided.

Every entry is checked against its story, ADR, and `security-and-privacy.md`. Security rules that shape a screen are in the brief, for example: pairing codes appear only in administrator sessions, OS and client version are shown as unverified, and the overlay cannot be closed by the child.

## Backlog changes

| Item | Change |
|---|---|
| E07-F09 | Renamed to "Product design": the design of all UI, not only the agent |
| E07-F09-S01 | Rewritten to "UI design brief", M1, no dependencies, `Done` in this pull request |
| E07-F09-S02 (new) | "Style and M1 screens in Figma", M1, depends on S01. The designer delivers stages 1 and 2, the owner approves |
| E07-F09-S03 (new) | "Apply the design to the agent", M1, depends on S02. Token catalog and light theme follow the design, shared control styles, icon, tray menu, and "About" |
| E07-F09-S04 (new) | "Remaining MVP screens in Figma", M2, depends on S02. Stage 3 |
| E07-F07-S01, E07-F04-S01 | Depend on E07-F09-S03 instead of S01 |
| E09-F01-S02 (new) | "Apply the design to the panel", M2, depends on E09-F01-S01, E07-F09-S02, and E07-F09-S03 (tokens). The M1 panel screens get the approved design |
| `docs/backlog/README.md` | M1 order and story count |
| `docs/README.md` | Link to the brief |
| ADR-0011 | Terms for the logo, the mascot, and other artwork |

The panel does not wait for the designer (owner decision): its M1 screens are built with temporary styles on the current tokens and get the design later. The overlay and the pairing window of the agent wait for E07-F09-S03.

## Acceptance criteria and checks

This story changes only documents, so there are no automated tests.

| Criterion | Check |
|---|---|
| The brief is complete | A reviewer who did not write it compares the catalog with every MVP feature in `docs/backlog/epics/` and the existing UI in `src/`, and lists UI that is missing |
| The brief is self-contained | A reviewer with only the brief lists what a designer would have to ask |
| No wrong or invented behavior | The same comparison lists contradictions with stories, ADRs, and the security document; undecided behavior is marked open |
| The brief does not prescribe the look | The owner's review |
| Links and dependencies are valid | Every relative link resolves; every story named in `Depends on` exists; the M1 count matches the listed stories |

## Needs approval

- Approved by the owner (2026-12-27): ADR-0011 gets the terms for artwork. The rights to the logo and the mascot are transferred to the owner; they are not under the AGPL and may not be used in other products. Ordinary icons and illustrations are under the AGPL together with the code. The transfer is agreed with the designer in writing.
- New dependency, child data, or hosting cost: none.
