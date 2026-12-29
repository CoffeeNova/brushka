# Brushka design system proposal, variant 2

This document is the **second variant** of the style for stage 1 of the [UI design brief](ui-design-brief.md). It does not replace the first variant (`design-system.md`, proposed in [pull request #100](https://github.com/CoffeeNova/brushka/pull/100)). Both variants answer the same stage 1 items, so the owner can compare them and choose one.

The variant has three themes: light, child-friendly, and dark. It shows them on the trial screens and on more screens of the panel, the agent, and the emails, to check that the color roles hold everywhere.

The screens are mockups drawn in HTML, CSS, and SVG and exported as images. They are not Figma frames yet.

## Status

| Stage 1 item (brief, section 3) | Status |
|---|---|
| Colors | Proposed, three themes |
| Type | Proposed: Segoe UI Variable, a system font |
| Spacing, sizes, corner radius | Sizes taken from the mockups, not yet a scale |
| Icon style | Proposed: line icons, 24 px grid, 1.8 px stroke, round ends |
| Logo | Placeholder: a circle with the letter "B" |
| Mascot | Not started. The overlay uses a sleeping logo in its place |
| Illustration style | Not started |
| Trial screens WP-10 (phone), AG-05 | Proposed, three themes |
| Trial screen AG-08 | Not drawn in this variant |
| More screens: child today (WP-32, WP-33), WP-30, WP-03 "More", WP-10 desktop, EM-02 | Proposed, three themes |
| Figma file | Not started |

## Principles

- **Muted colors.** Every surface color is soft. Bright color is only for what is urgent: the notification dot, the "New" badge, and the counter of new requests.
- **One main action per screen.** It is the only colored strong button: Approve, Add extra time, Save limits, Request more time, Answer the request. The second action next to it is an outline button.
- **Children are told apart by color, not by content.** Every child card has the same content in the same order. Child 1 and child 2 have their own color pair: a soft color for the card and a strong color for the ring and marks on it.
- **A screen about one child takes the color of that child.** The header of "Mia today" is the color of Mia, the header of Leo's daily limits is the color of Leo, and the fact block of an email about Mia is the color of Mia.
- **Black is the brand.** The logo, the active tab, the active item of the navigation, and a switch that is on use the brand color. In the dark theme the brand color is light.
- **Opaque layers.** Color and spacing separate the layers. The soft gradient and the blurred shapes of the overlay background are the only exception.
- **Color is never the only sign.** Every status has a word and a dot. The rings show the time as text in the middle.

## Themes

![WP-10 dashboard on a phone in the light, child-friendly, and dark themes](images/variant-2/wp-10-dashboard-360-themes.png)

| Theme | Character | Header | Child 1 | Child 2 | Main action |
|---|---|---|---|---|---|
| Light | Mint, blue, and lime on a cool white page | Mint `#B5E3D8` | Blue `#A9CBEE` | Lime `#DCEA86` | Deep blue `#24528F`, white text |
| Child-friendly | Lilac, yellow, and mint on a lilac white page | Lilac `#D5C3EE` | Yellow `#FBDD84` | Mint `#B5E3D8` | Deep teal `#1F6B5C`, white text |
| Dark | A neutral system dark, children in deep tints | Deep green `#173430` | Deep blue `#1D3550` | Deep olive `#2E3514` | Mint `#7FD6C2`, dark text |

The main action of each theme comes from the color family of one of the child cards, so it belongs to the theme without adding a new hue. No theme uses pink.

## Color roles

Names follow the naming scheme of [theming.md](../architecture/theming.md). Roles marked "new" are not in the token catalog today; see [Changes to the token catalog](#changes-to-the-token-catalog).

### Base

| Role | Used for | Light | Child-friendly | Dark |
|---|---|---|---|---|
| `color.background` | Page background | `#F5F7F5` | `#F7F4FB` | `#121316` |
| `color.header` (new) | Header band of a screen, top of an email | `#B5E3D8` | `#D5C3EE` | `#173430` |
| `color.surface` | Cards, lists, tab bar, navigation | `#FFFFFF` | `#FFFFFF` | `#1E2025` |
| `color.surface-variant` | Badges, round icon buttons, chips, ring track | `#FFFFFF` | `#FFFFFF` | `#2A2D33` |
| `color.surface-soft` (new) | Time badges of PCs, info card, a day without a limit | `#EAF6F2` | `#F2ECFA` | `#262A30` |
| `color.on-surface` | Text and icons | `#1E1E1E` | `#1E1E1E` | `#F3F3F1` |
| `color.on-surface-variant` | Secondary text, captions | `#474C50` | `#474C50` | `#A9ADB5` |
| `color.outline` | Dividers between list rows | `#E6EBE8` | `#ECE6F3` | `#2E3137` |
| `color.outline-strong` (new) | Border of outline buttons and of a switch that is off | `#737D7A` | `#7A7187` | `#6E737C` |

### Actions, brand, and urgent

| Role | Used for | Light | Child-friendly | Dark |
|---|---|---|---|---|
| `color.primary` (new) | The one main action of a screen | `#24528F` | `#1F6B5C` | `#7FD6C2` |
| `color.on-primary` (new) | Text on the main action | `#FFFFFF` | `#FFFFFF` | `#0F2420` |
| `color.brand` (new) | Logo, active tab, active navigation item, switch on | `#1E1E1E` | `#1E1E1E` | `#F3F3F1` |
| `color.on-brand` (new) | Letter of the logo, icon of the active tab | `#FFFFFF` | `#FFFFFF` | `#121316` |
| `color.urgent` (new) | Notification dot, "New" badge, counter of new requests | `#F0553A` | `#F0553A` | `#FF6E52` |
| `color.on-urgent` (new) | Text on the urgent color | `#1E1E1E` | `#1E1E1E` | `#1E1E1E` |
| `color.ok` (new) | Dot of "Online" and "All PCs follow the rules" | `#2F7466` | `#2F7466` | `#7FD6C2` |

`color.accent` of the catalog has no use in this variant: the child colors and the brand color take its place.

### Children

| Role | Used for | Light | Child-friendly | Dark |
|---|---|---|---|---|
| `color.child.1` (new) | Card, header, avatar circle, and email facts of child 1 | `#A9CBEE` | `#FBDD84` | `#1D3550` |
| `color.child.1-strong` (new) | Ring, dot, bars, and selection mark of child 1 | `#2F5F95` | `#8A6410` | `#9CC4F2` |
| `color.child.2` (new) | The same for child 2 | `#DCEA86` | `#B5E3D8` | `#2E3514` |
| `color.child.2-strong` (new) | The same for child 2 | `#5D6B12` | `#2F7466` | `#D3E57E` |

### Overlay

| Role | Used for | Light | Child-friendly | Dark |
|---|---|---|---|---|
| `color.overlay.glow` (new) | Center of the background gradient | `#FFFFFF` | `#FFFFFF` | `#1A2B2A` |
| `color.overlay.edge` (new) | Edge of the background gradient | `#CDEDE5` | `#E2D6F3` | `#121316` |

The rest of the overlay uses the base roles: the page color between the center and the edge, the header color and the color of child 1 for the soft shapes, and the color of child 2 for the "Next time" chip.

## Type

One family, Segoe UI Variable, the same as in the first variant. It ships with Windows 11 ([Windows 11 font list](https://learn.microsoft.com/en-us/typography/fonts/windows_11_font_list)), so it follows [theming.md](../architecture/theming.md) (system fonts only, nothing bundled) and needs no change to [ADR-0011](../architecture/decisions/0011-license-agpl.md). The Text optical size is used for running text and the Display optical size for headings and numbers. Devices without Windows 11 fonts fall back to their system font. Emails use system fonts only (brief, section 5).

Sizes in the mockups:

| Use | Size | Weight |
|---|---|---|
| Overlay heading | 60 | 700 |
| Time left on a child screen | 48 | 700 |
| Page title | 27 phone, 32 desktop | 700 |
| Daily limit | 34 | 700 |
| Time left on a child card | 23 | 700 |
| Section title | 17, 19 desktop | 600 |
| Card title, child name | 15 | 600 |
| Body | 14 to 15 | 400 |
| Captions, meta lines, badges | 12 to 13 | 400 to 600. Never smaller than 12 px |

## Space, sizes, and shapes

| Group | Values in the mockups |
|---|---|
| Corner radius | 22 lists and the segmented control, 24 cards and the email, 28 desktop cards and the desktop header band, 30 top of the phone sheet, full for buttons, badges, and chips |
| Control heights | 26 badge, 44 icon button and small button, 48 request buttons, 52 main button on a phone, 60 overlay buttons |
| Borders | 1.5 px outline buttons and switches, 2 px outline button of the overlay |
| Touch targets | At least 44 x 44 px |
| Card spacing | 14 to 20 inside, 12 between cards on a phone, 20 on the desktop |

If the owner chooses this variant, these values become the nine-step space scale and the radius roles of the catalog in stage 2.

## Screens

### WP-10 Dashboard, phone, three themes

See the image under [Themes](#themes).

- The header band holds the logo, the notification button with an urgent dot, the greeting, and the PCs online.
- The request is a white card on the page: who asks, for how much, on which PC, the "New" badge, Decline as an outline button, Approve as the colored main action.
- Two child cards side by side with the same content: avatar and name, a ring with the time left, a "Plenty" badge, the time used and the PC, and two round buttons (extra time, lock now).
- The PCs follow as a list with a soft time badge.

### Child today (WP-32, WP-33), three themes

![Child today on a phone in three themes](images/variant-2/wp-32-child-today-360-themes.png)

- The header and the avatar circle take the color of the child.
- A 24-hour ring: allowed hours in the soft child color with two strong marks at their start and end, time used in the strong child color, and a "Now" dot. The time left is the dominant item in the middle. The allowed hours are also written as text in the card below, so the soft arc is not the only sign.
- "Add extra time" is the main action, "Lock until…" is the outline action.

### WP-30 Daily limits, three themes

![WP-30 daily limits on a phone in three themes](images/variant-2/wp-30-daily-limits-360-themes.png)

- The header takes the color of the child, Leo.
- The selected segment and the selected day use the soft child color. The selected day also has a ring in the strong child color, so the selection does not rely on the fill alone.
- A day without a limit uses the soft surface and the "∞" sign.
- "Save limits" is the only main action.

### WP-03 Navigation, "More", three themes

![WP-03 "More" on a phone in three themes](images/variant-2/wp-03-more-360-themes.png)

- The profile card sits on the header band.
- "Requests" shows the urgent "1 new" badge. Everything else is neutral.
- The active tab uses the brand color.

### WP-10 Dashboard, desktop

![WP-10 dashboard at 1440 px in the light theme](images/variant-2/wp-10-dashboard-1440-light.png)

![WP-10 dashboard at 1440 px in the child-friendly theme](images/variant-2/wp-10-dashboard-1440-child-friendly.png)

![WP-10 dashboard at 1440 px in the dark theme](images/variant-2/wp-10-dashboard-1440-dark.png)

The same order as on the phone. The greeting sits on a header band in the header color, like the phone header. Children sit in a grid of equal cards in their colors, requests and PCs on the right. The week chart uses the strong child colors for both days, and the day labels say which day is today. The navigation lists all sections of the brief; the active item uses the brand color and "Requests" has an urgent counter.

### AG-05 Time-is-up overlay, three themes

![AG-05 overlay in the light theme](images/variant-2/ag-05-overlay-1920-light.png)

![AG-05 overlay in the child-friendly theme](images/variant-2/ag-05-overlay-1920-child-friendly.png)

![AG-05 overlay in the dark theme](images/variant-2/ag-05-overlay-1920-dark.png)

From top to bottom: the sleeping logo in place of the mascot, what happened, what to do now, the countdown to sign-out in a chip, when there is time again, "Request more time" as the main action and "Parent PIN" as the outline action, and the note "This PC is managed by Brushka". There is no close button. The calm theme colors are used; nothing on the screen is urgent red.

### EM-02 Request for more time, three themes

![EM-02 email in three themes](images/variant-2/em-02-request-themes.png)

One column, 480 px, color blocks only, readable with images off. The top band uses the header color, the fact block uses the color of the child who asks, and "Answer the request" is the main action with the link written out below. Mail clients may change the colors of an email in their dark mode, so the dark email shows the intended colors only.

## Accessibility

Every pair below is checked against [WCAG 2.2](https://www.w3.org/TR/WCAG22/) level AA: 4.5:1 for text, 3:1 for graphics and borders. All pairs pass in all three themes.

| Pair | Needed | Light | Child-friendly | Dark |
|---|---|---|---|---|
| Text on page | 4.5:1 | 15.48 | 15.31 | 16.72 |
| Text on header | 4.5:1 | 11.86 | 10.22 | 12.04 |
| Text on card | 4.5:1 | 16.67 | 16.67 | 14.67 |
| Secondary text on page | 4.5:1 | 8.07 | 7.98 | 8.25 |
| Secondary text on header | 4.5:1 | 6.18 | 5.32 | 5.94 |
| Secondary text on card | 4.5:1 | 8.69 | 8.69 | 7.24 |
| Text on child card 1 | 4.5:1 | 9.89 | 12.53 | 11.27 |
| Secondary text on child card 1 | 4.5:1 | 5.16 | 6.53 | 5.56 |
| Text on child card 2 | 4.5:1 | 12.83 | 11.86 | 11.56 |
| Secondary text on child card 2 | 4.5:1 | 6.68 | 6.18 | 5.71 |
| Text on soft badge | 4.5:1 | 15.05 | 14.41 | 12.98 |
| Secondary text on soft card | 4.5:1 | 7.84 | 7.51 | 6.41 |
| Text on badge and chip | 4.5:1 | 16.67 | 16.67 | 12.42 |
| Main action text | 4.5:1 | 7.84 | 6.33 | 9.51 |
| Logo and active tab | 4.5:1 | 16.67 | 16.67 | 16.72 |
| "New" text | 4.5:1 | 4.82 | 4.82 | 6.04 |
| Overlay secondary text at the edge | 4.5:1 | 6.97 | 6.27 | 8.25 |
| Ring of child 1 on its card | 3:1 | 3.91 | 4.03 | 6.91 |
| Ring of child 1 on its track | 3:1 | 6.58 | 5.37 | 7.62 |
| Ring of child 2 on its card | 3:1 | 4.52 | 3.92 | 9.34 |
| Ring of child 2 on its track | 3:1 | 5.87 | 5.51 | 10.04 |
| Main action on card | 3:1 | 7.84 | 6.33 | 9.55 |
| Outline button border on card | 3:1 | 4.25 | 4.63 | 3.42 |
| Outline button border on page | 3:1 | 3.95 | 4.25 | 3.90 |
| Overlay outline button border at the edge | 3:1 | 3.41 | 3.34 | 3.90 |
| Notification dot on its button | 3:1 | 3.46 | 3.46 | 5.00 |
| "Online" dot on soft badge | 3:1 | 4.98 | 4.76 | 8.45 |
| Week bars of child 1 on card | 3:1 | 6.58 | 5.37 | 9.00 |
| Week bars of child 2 on card | 3:1 | 5.87 | 5.51 | 11.86 |

Other rules: text is at least 12 px, touch targets are at least 44 px, and every status has a word and a dot, not only a color. The soft child colors (allowed hours on the 24-hour ring, the Laptop part of the limit bar) are below 3:1 on white. They are decoration: the same facts are written as text next to them.

## Fonts, images, and licenses

- Font: Segoe UI Variable, a Windows system font, not bundled.
- Icons, avatars, and the logo placeholder are drawn for this proposal. No image made by others is used.

## Changes to the token catalog

If the owner chooses this variant, E07-F09-S03 changes the catalog of [theming.md](../architecture/theming.md). Proposed changes:

- Add `color.header`, `color.surface-soft`, `color.outline-strong`, `color.primary` with `color.on-primary`, `color.brand` with `color.on-brand`, `color.urgent` with `color.on-urgent`, and `color.ok`.
- Add `color.child.1`, `color.child.1-strong`, `color.child.2`, `color.child.2-strong`, and `color.overlay.glow` and `color.overlay.edge`.
- Remove or keep `color.accent`, which this variant does not use.
- Add hover, pressed, focus, and danger values when stage 2 draws those states.

## Open questions

| Question | Why it matters |
|---|---|
| Which variant does the owner choose, the first or this one? | Only one variant goes on to stage 2 |
| What colors do children 3 to 5 get? | The dashboard of the brief has a "five children" state (WP-10). This variant defines two child color pairs per theme. More pairs, or repeating the pairs in order, are needed before stage 2 |
| Time states "low", "time is up", "unlimited", and "unknown" | Only "Plenty" is drawn. The other states need their own word and dot color in every theme |
| Hover, pressed, focus, error, and danger colors | Not drawn in this variant. Stage 2 needs them for the component library |
| AG-08 pairing window, logo, mascot, and illustration style | Not part of this variant. The placeholders show where they go |
| Is a Figma file still needed for stage 1, or are these mockups enough to choose the style? | E07-F09-S02 asks for a link to a Figma file in the brief |
