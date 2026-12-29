# Brushka design system proposal

This document proposes the style of Brushka for stage 1 of the [UI design brief](ui-design-brief.md): colors, type, spacing, shapes, components, and the three trial screens. It also shows the same system in the dark and child-friendly themes, to check that the color roles hold before those themes are ordered.

The screens are mockups drawn in code and exported as images. They are not Figma frames yet.

## Status

| Stage 1 item (brief, section 3) | Status |
|---|---|
| Colors | Proposed, three themes |
| Type | Proposed: Segoe UI Variable, a system font |
| Spacing, sizes, corner radius | Proposed |
| Icon style | Proposed: line icons, 24 px grid, 1.8 px stroke, round ends |
| Logo | Placeholder: the letter "b" on a rounded square |
| Mascot | Placeholder: a circle with "M" marks every place for the mascot; the overlay shows a sleeping shape |
| Illustration style | Not started |
| Trial screens WP-10 (phone), AG-05, AG-08 | Proposed |
| Figma file | Not started |

## Principles

- **One main action per screen.** The primary button is the darkest element in the light and child-friendly themes and white in the dark theme. Everything else is quieter.
- **The accent marks only "chosen" and "progress":** the active tab, a selected day or option, the progress bar, counters.
- **Opaque layers only.** No shadows and no transparency. Color and spacing separate the layers. The soft gradient of the overlay background is the only exception.
- **Inner spacing is never larger than outer spacing.** Card padding 16, between cards 12 to 16, between sections 32. Inside a card 4, 8, and 12.
- **One shape per role.** Every status badge has the same height and shape, every card the same radius, every day of the week the same circle.
- **One dominant item per card or screen.** On the dashboard it is the time left. Names and badges come second, details third.
- **Different meanings are separated.** Two facts about different things in one block are separated by three dots. Facts of one meaning share a line with " · " between them.
- **Calm tone.** "Time is up" uses a calm color, never the danger red. Red is only for errors and actions that cannot be undone.

## Themes

| Theme | Character | Main action | Accent |
|---|---|---|---|
| Light | White base, dusty purple, lavender, cloudy sky blue, butter yellow | Dusty purple `#6B5B8E` | Lavender `#BCAEE5` |
| Dark | Near-black warm base, almost no color | White `#FFFFFF` | Lavender `#C6B8FF` |
| Child-friendly | Linden green base, cream cards, honey and persimmon | Deep olive `#3D4716` | Persimmon `#E88D5F` |

Only the light theme is ordered now (brief, section 2). The dark and child-friendly values are included to show that the roles work for them too.

## Color roles

Names follow the naming scheme of [theming.md](../architecture/theming.md). Roles marked "new" are not in the token catalog today; see [Changes to the token catalog](#changes-to-the-token-catalog).

### Base

| Role | Used for | Light | Dark | Child-friendly |
|---|---|---|---|---|
| `color.background` | Page background | `#FFFFFF` | `#190909` | `#CAD182` |
| `color.surface` | Cards, lists, status bar, tab bar | `#F5F4FA` | `#251515` | `#FFFBF2` |
| `color.surface-variant` | Soft buttons, icon buttons, progress track, code cells | `#EBE8F3` | `#311F1F` | `#F3ECD8` |
| `color.on-surface` | Text and icons | `#251E35` | `#FFFFFF` | `#262810` |
| `color.on-surface-variant` | Secondary text, captions | `#5B5470` | `#C9BDBD` | `#4C4F2C` |
| `color.outline` | Dividers between list rows | `#E2DFEA` | `#3B2929` | `#E6DFC8` |
| `color.outline-strong` (new) | Borders of fields, check boxes, secondary buttons | `#857E96` | `#8C7878` | `#5F5B37` |
| `color.focus` | Focus ring | `#6B5B8E` | `#C6B8FF` | `#3D4716` |
| `color.link` (new) | Links and quiet buttons | `#5D4E7E` | `#C6B8FF` | `#4A5519` |

### Actions and accent

| Role | Used for | Light | Dark | Child-friendly |
|---|---|---|---|---|
| `color.primary` (new) | Primary button, switch on, check box on | `#6B5B8E` | `#FFFFFF` | `#3D4716` |
| `color.primary-hover` (new) | Primary button, hover | `#5D4E7E` | `#EFE8E8` | `#333C12` |
| `color.primary-pressed` (new) | Primary button, pressed | `#4F426C` | `#DDD3D3` | `#29300E` |
| `color.on-primary` (new) | Text on the primary button | `#FFFFFF` | `#190909` | `#FFFBF2` |
| `color.accent` | Active tab, selected day, chip, and option, progress bar, counter, mascot circle | `#BCAEE5` | `#C6B8FF` | `#E88D5F` |
| `color.on-accent` | Text on the accent | `#2F2350` | `#190909` | `#2A1407` |
| `color.accent-container` (new) | Request card, "What's next" card, info message | `#EEE8F8` | `#362C56` | `#F9DFD0` |
| `color.on-accent-container` (new) | Text on the accent container | `#4A3A73` | `#E0D9FF` | `#7A3412` |
| `color.danger` | Danger button, error text and border | `#A3262A` | `#FF9C94` | `#A3352A` |
| `color.on-danger` | Text on the danger button | `#FFFFFF` | `#190909` | `#FFFFFF` |
| `color.danger-container` (new) | Error message | `#FBE0E0` | `#4A1E1B` | `#FBDCD5` |

### Time states

The brief asks for normal, zero, unlimited, and unknown values (section 4, "States"). "Plenty" and "low" split the normal value. Each state has a text color and a container color, and a badge always shows a dot and a word, so color is never the only sign.

| State | Role (text, container) | Light | Dark | Child-friendly |
|---|---|---|---|---|
| Plenty | `color.time.plenty`, `color.time.plenty-container` (new) | `#1D4A7D` on `#BAD6FD` | `#DAFD8C` on `#2B3216` | `#3B4810` on `#E4E9B9` |
| Low | `color.time.low`, `color.time.low-container` (new) | `#5C4805` on `#F7E594` | `#F7E594` on `#33311A` | `#5E4508` on `#FEE099` |
| Time is up | `color.time.over`, `color.time.over-container` (new) | `#1F5752` on `#CFE8E4` | `#EACAFF` on `#382641` | `#5A3A6C` on `#EBDFEF` |
| Unlimited | `color.time.unlimited`, `color.time.unlimited-container` (new) | `#3E5216` on `#DFE9C4` | `#C6F1FD` on `#1D3237` | `#285650` on `#D8E9E3` |
| Unknown | `color.time.unknown`, `color.time.unknown-container` (new) | `#55555C` on `#ECECEF` | `#DAE1F9` on `#2B2D37` | `#57534A` on `#EDE7D9` |

### Child card

In the dark theme the child card on the dashboard is dark violet (the request card color `#362C56` darkened by 20%), so that it stands out from the background. Its "Plenty" badge is yellow text on the surface color, and the avatar takes the color of the buttons inside the card, so that it does not blend into the card. In the other themes the card is the normal surface, the badge uses the normal "Plenty" colors, and the avatar keeps its decoration color.

| Role | Used for | Light | Dark | Child-friendly |
|---|---|---|---|---|
| `color.child-card` (new) | Child card | `#F5F4FA` | `#2B2345` | `#FFFBF2` |
| `color.child-card-variant` (new) | Buttons and progress track inside the child card | `#EBE8F3` | `#483B70` | `#F3ECD8` |
| `color.on-child-card-variant` (new) | Secondary text inside the child card | `#5B5470` | `#D5CDF0` | `#4C4F2C` |
| `color.child-card-plenty`, `color.child-card-plenty-container` (new) | "Plenty" badge inside the child card | `#1D4A7D` on `#BAD6FD` | `#F7E594` on `#251515` | `#3B4810` on `#E4E9B9` |
| `color.child-card-avatar` (new) | Avatar background inside the child card | Decoration colors | `#483B70` | Decoration colors |

### Overlay

| Role | Used for | Light | Dark | Child-friendly |
|---|---|---|---|---|
| `color.overlay.glow` (new) | Center of the background gradient | `#F7F4FD` | `#3A2030` | `#E8ECC0` |
| `color.overlay.background` (new) | Edge of the background gradient | `#D6CBEE` | `#0E0404` | `#B5BD68` |
| `color.overlay.text` (new) | Heading, countdown | `#251E35` | `#FFFFFF` | `#262810` |
| `color.overlay.text-secondary` (new) | Explanation, footer | `#4E4763` | `#D2C6CC` | `#3B3D1F` |
| `color.overlay.chip` (new) | Countdown chip | `#FFFFFF` | `#2E1C24` | `#FFFBF2` |
| `color.overlay.outline` (new) | Border of the second button | `#5B5470` | `#8C7878` | `#5F5B37` |
| `color.overlay.mascot` (new) | Placeholder mascot | `#C9BBEA` | `#4D3B5E` | `#FEE099` |

### Decoration

| Role | Used for | Light | Dark | Child-friendly |
|---|---|---|---|---|
| `color.decor.1` (new) | Avatar backgrounds, the fact block of an email | `#BAD6FD` | `#2B2D37` | `#FEE099` |
| `color.decor.2` (new) | Avatar backgrounds, the link block of an email | `#F7E594` | `#2B3216` | `#F9DFD0` |
| `color.decor.3` (new) | Avatar backgrounds | `#DCD2F2` | `#362C56` | `#E4E9B9` |

## Type

One family, Segoe UI Variable, in the weights 400, 500, 600, and 700. It ships with Windows 11 ([Windows 11 font list](https://learn.microsoft.com/en-us/typography/fonts/windows_11_font_list)), so it follows [theming.md](../architecture/theming.md) (system fonts only, nothing bundled) and needs no change to [ADR-0011](../architecture/decisions/0011-license-agpl.md). The Text optical size is used for running text and the Display optical size for the `display`, `numeric`, and `headline` roles. The font stack is `'Segoe UI Variable Text', 'Segoe UI Variable', 'Segoe UI', system-ui, -apple-system, Roboto, Arial, sans-serif` (Display in place of Text for the large roles). Devices without Windows 11 fonts, such as parents' phones, fall back to their system font: San Francisco on iPhone, Roboto on Android. The hierarchy comes from size and weight only. Secondary text is never bolder than the text above it. All line heights are multiples of 4.

| Role | Size / line height | Weight | Example |
|---|---|---|---|
| `display` | 48 / 56 | 700 | Overlay heading "Time is up for today" |
| `numeric` (new) | 32 / 40, units 16 / 24 at 400; large 48 / 56, units 20 / 28 | 700, tabular figures | "1 h 25 min" on a child card |
| `headline` (new) | 28 / 36, phone 24 / 32 | 700 | Page title "Today" |
| `title` | 18 / 24 | 600 | Section title "Children" |
| `subtitle` (new) | 16 / 24 | 700 | Child name, request title, PC name |
| `lead` (new) | 20 / 28, overlay 22 / 32 | 400 | Overlay explanation |
| `body` | 16 / 24 | 400 | Running text, fields |
| `body-small` (new) | 14 / 20 | 400 | Meta lines such as "Living room PC · 2:20 PM" |
| `label` | 14 / 20 | 500 | Buttons, links, small buttons |
| `caption` (new) | 12 / 16 | 400 | "left today", hints. Never smaller than 12 px |

The pairing code uses the same family in the `numeric` style, in equal cells, so that letters do not shift.

Emails use system fonts (brief, section 5): `'Segoe UI Variable Text', 'Segoe UI', system-ui, -apple-system, Roboto, Arial, sans-serif`. Segoe UI Variable does not cover Simplified Chinese, so the agent and emails need a system fallback for it, for example Microsoft YaHei on Windows.

## Space, sizes, and shapes

| Group | Values |
|---|---|
| Space scale (4 px grid) | 4, 8, 12, 16, 24, 32, 40, 48, 64 |
| Control heights | 24 counter, 32 status badge, 44 small button, chip, day circle, icon button, 52 button and field |
| Corner radius | 12 controls, 16 cards and the bottom tab bar, 28 panels and the overlay card, full for pills, circles, and the top status bar |
| Borders | 1 px fields and secondary buttons, 2 px fields in focus or with an error |
| Focus | 2 px ring, 3 px offset, `color.focus` |
| Grid | Phone 360: 4 columns, margins 16, gaps 16. Desktop 1440: navigation 248 px, then 12 columns with gaps 24 |
| Touch targets | At least 44 x 44 px |

Shadows are not used, so `elevation.1` and `elevation.2` have no use in this proposal.

## Components

![Components in the light theme](images/components-light.png)

- **Buttons:** primary, secondary (outline), soft, quiet (link color), danger, icon button. Every state is a solid color.
- **Text fields:** 52 px high. Focus and error use a 2 px border, the error adds an icon and text below.
- **Code field:** eight equal cells with a dash in the middle.
- **Status badges:** 32 px pills with a dot and a word.
- **Selection:** days are equal circles in a row of seven, words are 44 px chips, options are 52 px rows.
- **Switches, check boxes, segmented control.**
- **Messages:** info, success, warning, error, each with an icon in a circle, and a short notification bar.
- **Avatars:** placeholders, a simple face on a pastel circle, not split into "for boys" and "for girls" (brief, WP-22).

## Screens

### WP-10 Dashboard, phone, three themes

![WP-10 dashboard on a phone in the light, dark, and child-friendly themes](images/wp-10-dashboard-360-themes.png)

- A status bar at the top: logo, new requests, PCs online, notifications. It holds only icons and counters, so it is a full pill, which sets it apart from the cards. The tab bar at the bottom has the card radius of 16 px, so the outer items "Dashboard" and "More" keep the same side spacing as the items between them.
- The request is a tinted card with one primary action and one quiet action. The mascot circle sits at the top right.
- **Children are a horizontal carousel.** The card of the first child is fully visible and the next card shows about 44 px at the right edge, so the parent sees that the row can be swiped. A dot indicator sits below. With one child the card takes the full width and there are no dots.
- The child card: avatar, name, where the child is now, status badge (in the dark theme, yellow on a dark chip); then the time left as the dominant item, the progress bar, the time used, "Add time", and the lock button.
- PCs are one grouped list with a time badge per PC. A note explains that a child with two PCs shows the smaller value.

### WP-10 Dashboard, desktop

![WP-10 dashboard at 1440 px in the light theme](images/wp-10-dashboard-1440-light.png)

The same order as on the phone. Children sit in a grid of equal cards, PCs on the right. The navigation lists all sections of the brief, with a counter on "Requests".

### AG-05 Time-is-up overlay, three themes

![AG-05 overlay in the light, dark, and child-friendly themes](images/ag-05-overlay-1920-themes.png)

From top to bottom: a sleeping mascot, what happened, what to do now, the countdown to sign-out in a chip, when there is time again, "Request more time" and "Parent PIN", and the note "This PC is managed by Brushka". There is no close button. The background is a soft gradient in the colors of the theme.

### AG-08 Pairing window

![AG-08 pairing window in the light theme](images/ag-08-pairing-light.png)

The code in equal cells, the time until the next code as a progress bar and text, the address, the QR code, and a "What's next" card about linking the Windows accounts.

### AG-11 Tray popup and EM-01 email

![AG-11 tray popup and EM-01 email in the light theme](images/ag-11-em-01-light.png)

These screens are stage 3 in the brief. They are here to show the system in an agent window and in an email.

## Accessibility

Every pair below is checked against [WCAG 2.2](https://www.w3.org/TR/WCAG22/) level AA: 4.5:1 for text, 3:1 for borders and the focus ring. All pairs pass in all three themes.

| Pair | Needed | Light | Dark | Child-friendly |
|---|---|---|---|---|
| Text on background | 4.5:1 | 15.96 | 19.37 | 9.30 |
| Text on surface | 4.5:1 | 14.59 | 17.55 | 14.59 |
| Secondary text on background | 4.5:1 | 7.13 | 10.60 | 5.26 |
| Secondary text on surface | 4.5:1 | 6.52 | 9.61 | 8.26 |
| Secondary text on surface variant | 4.5:1 | 5.89 | 8.54 | 7.23 |
| Primary button text | 4.5:1 | 5.98 | 19.37 | 9.63 |
| Primary button text, pressed | 4.5:1 | 9.02 | 13.22 | 13.35 |
| Text on accent | 4.5:1 | 6.99 | 10.79 | 7.00 |
| Text on accent container | 4.5:1 | 8.18 | 9.41 | 7.09 |
| Link on surface | 4.5:1 | 6.72 | 9.78 | 7.81 |
| Field border on background | 3:1 | 3.87 | 4.68 | 4.26 |
| Focus ring on background | 3:1 | 5.98 | 10.79 | 6.14 |
| Plenty | 4.5:1 | 6.07 | 11.72 | 7.85 |
| Low | 4.5:1 | 6.96 | 10.40 | 7.01 |
| Time is up | 4.5:1 | 6.42 | 9.46 | 7.24 |
| Unlimited | 4.5:1 | 6.85 | 11.13 | 6.58 |
| Unknown | 4.5:1 | 6.27 | 10.51 | 6.21 |
| Danger on danger container | 4.5:1 | 5.87 | 6.99 | 5.26 |
| Danger button text | 4.5:1 | 7.32 | 9.62 | 6.77 |
| Text on child card | 4.5:1 | 14.59 | 14.69 | 14.59 |
| Secondary text on child card | 4.5:1 | 6.52 | 9.67 | 8.26 |
| Text on child card button | 4.5:1 | 13.20 | 9.84 | 12.77 |
| "Plenty" badge on child card | 4.5:1 | 6.07 | 13.86 | 7.85 |
| Overlay text on glow | 4.5:1 | 14.68 | 14.69 | 12.34 |
| Overlay text at the edge | 4.5:1 | 10.36 | 20.24 | 7.50 |
| Overlay secondary text at the edge | 4.5:1 | 5.67 | 12.23 | 5.58 |
| Overlay secondary text in the countdown chip | 4.5:1 | 8.73 | 9.70 | 10.85 |
| Overlay second button border at the edge | 3:1 | 4.63 | 4.89 | 3.44 |
| Email text on decor 1 | 4.5:1 | 10.73 | 13.70 | 11.72 |
| Email link on decor 2 | 4.5:1 | 5.81 | 7.45 | 6.33 |

Other rules: captions are at least 12 px, touch targets at least 44 px, and every status has a word and a dot, not only a color.

## Changes to the token catalog

If the owner approves the proposal, E07-F09-S03 changes the catalog of [theming.md](../architecture/theming.md). Proposed changes:

- Add `color.outline-strong`, `color.link`, `color.primary` with `-hover`, `-pressed`, and `on-primary`, `color.accent-container` with `on-accent-container`, `color.danger-container`.
- Add the time states `color.time.plenty`, `low`, `over`, `unlimited`, `unknown`, each with a `-container` role. They could replace `color.success` and `color.warning`.
- Add `color.child-card`, `color.child-card-variant`, `color.on-child-card-variant`, `color.child-card-plenty` with `-container`, `color.child-card-avatar`, the `color.overlay.*` roles, and `color.decor.1` to `color.decor.3`.
- Add the type roles `numeric`, `headline`, `subtitle`, `lead`, `body-small`, `caption`.
- Change the space scale to the nine steps above, and the radii to 12, 16, 28, and full.
- Keep or remove `elevation.1` and `elevation.2`, which this proposal does not use.

## Open questions

| Question | Why it matters |
|---|---|
| Is Segoe UI Variable with system fallbacks enough? It needs no document change, but the panel looks the same only on Windows 11: phones show San Francisco or Roboto. One font everywhere means bundling it, which [theming.md](../architecture/theming.md) forbids today. Roboto 2 is under Apache-2.0 ([LICENSE](https://github.com/googlefonts/roboto-2/blob/main/LICENSE)), which is on the [ADR-0011](../architecture/decisions/0011-license-agpl.md#artwork) allowlist, so it would need only a theming.md update | Decides whether the product looks the same on every device |
| Are the dark and child-friendly values welcome now, or only after they are ordered? | They are included here only to check the roles |
| Is a Figma file still needed for stage 1, or are these mockups enough to approve the style? | E07-F09-S02 asks for a link to a Figma file in the brief |
| Logo, mascot, and illustration style | Not part of this proposal. The placeholders show where they go |
