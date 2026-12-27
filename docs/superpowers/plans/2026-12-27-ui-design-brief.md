# UI design brief implementation plan

Story: E07-F09-S01
Communication: none

> **For agentic workers:** Use superpowers:executing-plans to implement this plan task-by-task. Steps use checkbox (`- [ ]`) syntax for tracking.

**Goal:** One English document from which a human designer can design the whole Brushka UI in Figma, and a backlog that uses it.

**Architecture:** Documents only. The brief is self-contained; the backlog and ADR-0011 carry the decisions that outlive the spec.

**Tech Stack:** Markdown.

**Spec:** `docs/superpowers/specs/2026-12-27-ui-design-brief-design.md`

## Global Constraints

- English, no em-dashes, no hard-wrapped paragraphs.
- Nothing outside `docs/superpowers/` links to or mentions the spec or this plan.
- The brief describes facts and situations, never the look.
- Undecided behavior is marked "Open", never presented as settled.
- The brief is understandable without the backlog, ADRs, or code.
- No personal data about the designer or the owner.

## Review Focus

- A designer meets a term that is not explained: the glossary or the entry explains it.
- A screen exists in the backlog under a non-UI epic (E11 to E14) and is missing from the catalog.
- A mockup would break a security rule (code shown to a child, overlay with a close button): the entry states the rule.
- A state is missing (offline, unknown time, unlimited time): the common states or the entry name it.
- Text is longer in another language: the language rule covers it.

### Task 1: Write the brief

**Files:** Create `docs/design/ui-design-brief.md`; modify `docs/README.md` (row "Design").

- [ ] Write sections 1 to 10 and the glossary in the order of the spec's "Structure of the brief".
- [ ] Give every catalog entry an ID (`AG-`, `WP-`, `ID-`, `EM-`, `IN-`), a stage, and a status (Exists, Planned, Open).
- [ ] Cover every cell of the spec's "Screen catalog scope" table.

### Task 2: Update the backlog and ADR-0011

**Files:** Modify `docs/backlog/epics/E07-windows-agent.md`, `docs/backlog/epics/E09-web-panel.md`, `docs/backlog/README.md`, `docs/architecture/decisions/0011-license-agpl.md`.

- [ ] Apply the spec's "Backlog changes" table. The element table of the old E07-F09-S01 moves into the brief and is removed from the story.
- [ ] M1 order, Windows track: E07-F09-S01, E07-F09-S02, E07-F09-S03, then E07-F07-S01. The M1 count rises by 2.
- [ ] ADR-0011: add a section "Artwork" with the approved terms.

### Task 3: Review and verify

- [ ] A reviewer that did not write the brief compares it with `docs/backlog/epics/`, the ADRs, `security-and-privacy.md`, and the UI in `src/`: missing UI and contradictions.
- [ ] A second reviewer with only the brief lists what a designer would have to ask. Answers that the project has go into the brief; the rest go into "Open questions" or to the owner.
- [ ] Check with a script: no em-dash in changed files, every relative link resolves, every story in `Depends on` exists, no mention of `docs/superpowers` outside that folder.
- [ ] Commit, push the story branch, open the pull request.
