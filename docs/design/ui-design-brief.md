# Brushka UI design brief

This document is for the designer of Brushka. It explains the product and lists every screen that needs a design: what already exists, what is planned, and what is not decided yet. You do not need to read code or other project documents.

The visual style is your decision. This brief describes people, situations, content, and limits. Where a layout is mentioned, it is a fact about the content, not a request to draw it that way. If you see a better way to solve a screen, propose it.

## 1. The product

Brushka is a free parental-control product. Parents set how long and when a child may use a Windows 11 PC. The PC counts the time and stops the child when it is over. Parents manage everything in a web panel, on a phone or a computer.

The first release is a closed beta for about 10 families in the EU. Before it, there is an internal version with only a part of the functions. We call it the "internal version" in this document. Stage 2 covers what it needs.

### Parts you will design

| Part | Used by | Where |
|---|---|---|
| Web panel | Parents | Browser, mostly on a phone |
| Windows app (we call it the "agent") | Children, and parents at the PC | Child's Windows 11 PC |
| Sign-in pages | Parents | Browser, a ready-made product that we can only brand |
| Emails | Parents | Email apps |
| Installer, download page, install guide | Parents | Browser and Windows |

### People

- **Parent.** Not technical, often in a hurry, often on a phone. Usually two per family. One is the Owner, others are Admins. Both can manage children, PCs, and rules. Only the Owner can delete the family or remove an Admin.
- **Child.** From early school age to teenager. Has no Brushka account. Often shares one PC with brothers and sisters, each with their own Windows account. Sees Brushka mostly when time is running out, often in the middle of a game, often upset.
- **Another adult at the PC**, for example a grandparent. Has no account, only a PIN to give the child more time.

### What the product promises

- **Honest with the child.** The child always sees that the PC is managed and how much time is left. Nothing is hidden or secret.
- **Fair.** A block is never sudden. When time runs out, the child is warned and gets time to leave the game.
- **Not a spy.** Brushka knows only how long a Windows account was used. It does not see apps, websites, messages, or the screen. The design must not suggest that it does.
- **Works offline.** Without internet the PC keeps following the last known rules. A child who still has time is never blocked because of a connection problem.
- **Free**, with public source code.

### Words we use

| Word | Meaning |
|---|---|
| Family | The group of parents, children, and PCs |
| Child profile | A name and an avatar. No surname, birth date, or photo |
| PC (also "device") | A Windows 11 computer connected to the family. The texts of the web panel always say "device", because other platforms will follow |
| Pairing | Connecting a PC to the family with a code |
| Windows account | A user of the PC. A parent links it to a child, or leaves it "Not managed" |
| PC limit | How long a child may use one PC per day. Each PC of the child has its own value |
| Shared limit | How long a child may use all their PCs together per day |
| Allowed hours | Times of day when use is allowed, for example 15:00 to 20:00 |
| Extra time | Minutes that a parent adds for today |
| PIN | A short code that an adult enters on the PC to give extra time without internet |
| Overlay | The full-screen window that covers the PC when time is up |
| Tray | The icon area at the right end of the Windows taskbar |

When both limits are set, the child gets the smaller of the two remaining times. The family's day starts at midnight in the family's time zone.

## 2. What we need

1. **Brand:** logo, mascot, colors, type, illustration style, icon style. You decide the character and the mood. The name "Brushka" has no meaning. It was chosen because it sounds fun and is easy for English speakers. In Russian it is "Брушка".
2. **Component library:** the shared controls with all their states.
3. **Screens:** everything in section 6, in the states listed there.

Only one theme is needed now, a light one. A dark theme, a child-friendly theme, and the screens for choosing a theme are planned for the beta too, but we will order them separately after this work. To make them possible without redrawing, name colors and text styles by role, for example "surface", "text on surface", "accent", "danger", not "blue 500". You choose the roles. Our code has a temporary palette and size scale. Ignore them, we will change the code to match your design.

Not part of this work: mobile apps, family chat, blocking of apps or websites, marketing materials, final texts in other languages.

## 3. Stages

The owner accepts each stage before the next one starts.

| Stage | You deliver | Accepted when |
|---|---|---|
| 1. Style | Logo, mascot, colors, type, icon and illustration style, and three trial screens: the dashboard on a phone (WP-10), the overlay (AG-05), the pairing window (AG-08) | The owner approves the style on the three screens |
| 2. First screens | Component library and every entry marked "Stage 2" | Every listed state is drawn, and the rules of section 4 are met |
| 3. The rest | Every entry marked "Stage 3" | The same |

The three trial screens were chosen because they are the most different: a parent checking quickly on a phone, a child who has to stop, and a parent setting up a PC.

If development needs one screen earlier, we will ask you to change the order inside a stage.

## 4. Rules for every screen

### Sizes

| Part | Draw at | Notes |
|---|---|---|
| Web panel | 360 px wide first, then 1440 px | Everything must work on the phone. Show what happens between the two sizes where it is not obvious |
| Agent windows | 100% scaling | Must also work at Windows scaling up to 200%. Windows adds its own title bar unless you design one |
| Overlay | 1920 x 1080 | Also check a small laptop screen, 1366 x 768 |
| Emails | 480 px wide card | Shrinks to a 360 px phone |

### Languages

Draw the mockups in English. The texts in this brief are examples, better wording is welcome.

- The web panel will be in English and Russian.
- The agent and the emails will be in English, Russian, Spanish, French, Italian, Brazilian Portuguese, and Simplified Chinese.
- The languages of the installer, the download page, and the guide are not decided. Plan for English and Russian.
- Leave room: other languages are often much longer than English. Check buttons, menus, and table headings with a text about 40% longer. Texts wrap instead of being cut off.
- Names can be long: a family name up to 60 characters, a child's name up to 40.
- Do not put text into images.
- Time and dates follow the language: 8:00 PM or 20:00.

### Accessibility

- Follow [WCAG 2.2](https://www.w3.org/TR/WCAG22/) level AA: text contrast at least 4.5:1, large text at least 3:1, borders and icons that are needed to recognize a control and its focus mark at least 3:1, targets at least 24 x 24 px. For touch we recommend 44 x 44 px.
- Everything works with a keyboard, and the focused control is clearly visible.
- Color is never the only sign. Add text, an icon, or a shape.
- If you propose motion, keep it optional: some people turn it off in their system.

### Tone

- **To a child:** short, calm, and friendly. No blame, no punishment, no jokes about the child. Say what happens now and when there is time again. A young child should understand it, and a teenager should not find it babyish.
- **To a parent:** plain words, no technical terms. Say what happened and what to do next.

### States

Unless an entry says otherwise, every panel screen that shows data needs these states:

- **Loading**
- **Empty:** nothing here yet, and what to do first
- **Error:** the service does not answer, with a way to try again
- **Saving, saved, and not saved**, where something can be changed
- **Wrong input**, next to the field, where something can be typed

A time value can be a normal value, zero, **unlimited**, or **unknown** (the PC has not reported yet). An old value shows when it was last updated.

### Fonts, images, and licenses

- Today the product uses only the fonts of the system. You may propose another font. It must support Latin and Cyrillic, and we must check its license before you use it in any screen, also in stage 1. Tell us early.
- Icons, illustrations, and images from others need a license that fits a public open-source project. Many popular "free" licenses do not. Send us the source and the license of each before you use it, and we will check it.
- The rights to the logo and the mascot are transferred to the owner of Brushka. They are not open source, and nobody else may use them for another product. Other icons and illustrations become part of the open-source project under its license, [AGPL-3.0-or-later](https://www.gnu.org/licenses/agpl-3.0.html).

## 5. Technical limits

**Web panel**

- Runs in the browser and takes a moment to load on the first visit. That moment is a screen too (WP-01).
- New data can arrive while the page is open. Numbers and lists change without a reload.
- No video backgrounds, no third-party widgets, no trackers.

**Windows agent**

- Windows draws the tray tooltip and the area around the tray icon. We control only the icon and the text of the tooltip.
- The tray icon is shown at 16 x 16 to 32 x 32 px, on light and dark taskbars.
- The agent starts with Windows and has no main window. The tray is the way in.
- It runs in every Windows account of the PC, also in the accounts of parents.

**Overlay**

- Covers every monitor and stays on top. The child cannot close, move, or minimize it, so it has no close button.
- It is a normal window, not part of Windows. A child may get around it for a moment, and then the PC signs the child out.

**Sign-in pages**

- Made by another product, Zitadel. We can change only the logo, the colors, and the font. Layout, texts, and fields stay as they are.

**Emails**

- Simple layout only: one column, blocks of color, images, buttons. Many email apps ignore shadows, and some ignore rounded corners.
- Images are often blocked. The email must make sense without them.
- Use fonts that exist on every system.

## 6. Screens

How to read an entry:

- **ID:** use it as the name of the frame in Figma.
- **Stage:** see section 3.
- **Status:** "Exists" means it works today with a temporary look. "Planned" means we know what it does. "Not decided" means a decision is missing, see section 9. Ask before you draw it.
- **Ref:** our internal task number. You can ignore it.

### 6.1 Windows agent

#### AG-01 App icon and tray icon

Stage 2 | Exists (temporary letter "b" on a circle) | Ref E07-F01, E07-F02

- The app icon is used for windows, the installer, and the list of installed apps.
- The tray icon must stay readable at 16 px.
- States of the tray icon: please propose which ones are useful. Candidates: normal, little time left, time is up, not connected, not set up.

#### AG-02 Tray tooltip

Stage 2 | Exists | Ref E07-F01

- Text only, drawn by Windows. We need the texts, not a visual design.
- "Brushka" when the time is unknown or the account is not managed, "Brushka: 1 h 20 min left" otherwise.

#### AG-03 Tray menu

Stage 2, later items in stage 3 | Exists with one item | Ref E07-F01, E07-F05, E07-F06, E14-F02

- Opens with a right click on the tray icon.
- Now: "About".
- Stage 3: "Request more time", "Enter parent PIN", "Report a problem". When more themes exist, also the choice of a theme.
- One more item in every account, above "About": "Connect this PC" opens the pairing window (AG-08) while the PC is not connected, "Connect this PC again" starts the reset (AG-09) on a connected PC.
- States: child account, parent account, PC not set up.

#### AG-04 "About" window

Stage 2 | Exists | Ref E07-F01

- Content: product name, version (for example "0.1.0 (0725eac)"), license, link to the source code of this version.
- A small window with a fixed size.

#### AG-05 Time-is-up overlay

Stages 1, 2, and 3, see the states | Planned | Ref E07-F04, E06-F04

The most important screen for the child. It appears over a game or a video.

- Content: what happened, when there is time again, and that the PC will sign out by itself.
- Actions: "Switch user or shut down", which locks the session and so leads to the other accounts and the power button, "Request more time", and "Parent PIN". The internal version has only the first one.
- The child cannot close it. There is no "OK" and no "Close".
- States:
  - Time is up for today, with all buttons (stage 1, the trial screen)
  - Time is up for today, only with "Switch user or shut down" (stage 2)
  - Countdown before the PC signs the child out (stage 2)
  - The child signs in and has no time today (stage 2)
  - The next time is not known, for example because tomorrow has no time either (stage 2)
  - Outside allowed hours, with the next allowed time (stage 3)
  - Locked by a parent until a certain time (stage 3)
  - No internet: requesting time is not possible, the PIN still works (stage 3)
- Several monitors: propose what the other monitors show.
- Unsaved work: the child may have a game or homework open. Tell them honestly that the PC will sign out. The length of the countdown is not decided.

#### AG-06 Warning: time is running out

Stage 3 | Planned | Ref E07-F03

- Appears at 15, 5, and 1 minutes before the end, over what the child is doing.
- Must be noticed without stopping the game, and must not need a click.
- The last warning is more urgent than the first.
- Also used before the end of the allowed hours.

#### AG-07 Warning: time ends unexpectedly

Stage 2 | Planned | Ref E06-F04

- Sometimes the time ends without the usual warnings, for example because a parent changed the limit or the PC received new data.
- Content: time is ending now, how long the child has to finish, if possible why.
- It is the first of the warnings to be built. AG-06 follows in stage 3 and should look related.

#### AG-08 Pairing window

Stage 1 (state "code"), other states stage 2 | Planned | Ref E07-F07, E04-F01

A parent has installed Brushka and connects the PC to the family. Shown in every Windows account while the PC is not connected, because a parent often installs from the child's account. It opens by itself after the installation and at each sign-in, and can be closed.

- Content: a code of eight letters like `BCDF-GHJK`, a QR code, the button "Open in browser", short instructions. The address of the panel is not shown, because nobody should type it.
- The parent scans the QR code, or compares the code with the one on the phone. It must be readable from a distance, and letters must not be confused.
- The code is valid for 10 minutes and is then replaced by a new one automatically. Show the replacement so that nobody keeps typing the old code.
- States:
  - Preparing the code
  - Code
  - Code was just replaced
  - Connected: which family the PC joined, so that the parent notices if a stranger confirmed the code
  - No connection or service not available, trying again
  - Stopped: after 24 hours no new codes are shown until someone starts again, with a button in this window. This needs no administrator
- After pairing the PC does not control anyone yet. The parent must link the Windows accounts to children in the panel. Tell the parent about this next step.
- The reset (AG-09) is the only way back from a wrong family.

#### AG-09 Reset the pairing

Stage 2 | Planned | Ref E07-F07

- An administrator of the PC disconnects it and starts again. A normal user cannot do this: Windows asks for an administrator first (UAC).
- One window with a warning: the PC leaves the family, the old limits stop at once, screen time that was not sent yet is lost, and the PC stays in the list in the panel until a parent removes it there.
- Buttons: "Connect again" and "Cancel". "Cancel" has the focus.
- States: question, waiting, did not work with "Try again". After success the window closes and AG-08 opens.

#### AG-10 "This PC is not set up yet"

Stage 2 | Planned | Ref E07-F07

- For every Windows account before pairing, also when the pairing window (AG-08) is closed.
- Shown in the tray (icon, tooltip, menu).

#### AG-11 Tray popup

Stage 3 | Planned | Ref E07-F02, E07-F06

The child opens it to see how much time is left.

- Opens with a left click on the tray icon.
- Content: time left today, today's allowed hours, status of a request for more time.
- Actions: "Request more time".
- States: enough time, little time, no time, unlimited, unknown, no internet (shows the last known rules), outside allowed hours, account not managed (for example a parent).

#### AG-12 Parent PIN

Stage 3 | Planned | Ref E07-F05, E06-F09

An adult enters a PIN on the child's PC, on the overlay or from the tray. Works without internet.

- Steps: enter the PIN, choose how long, done.
- The child may be watching, so the PIN is hidden while typing.
- States: wrong PIN, wait before the next try (with the remaining time; the wait grows with each failure), locked after too many failures, success with the added time, no PIN set up in the family.
- The error does not say whose PIN was wrong or how many PINs exist.

#### AG-13 Request more time

Stage 3 | Planned | Ref E07-F06, E05-F06

- The child asks for a number of minutes. A parent answers in the panel.
- States: choose, sending, sent and waiting, approved with the added time, declined, no internet.
- "Declined" needs a kind text. The child will read it when upset.

#### AG-14 PC was disconnected

Stage 3 | Planned | Ref E04-F04

- A parent removed the PC from the family in the panel. The PC no longer controls time.
- Content: that the PC is no longer managed. For an administrator, also how to connect it again.

#### AG-15 Report a problem

Stage 3 | Planned, may be cut | Ref E14-F02

- Opened from the tray menu. What it sends and who may use it is not decided.

#### AG-16 Screen time control is off

Stage 3 | Not decided | Ref E06-F01

- The background part of Brushka refuses to start because something is wrong with the folder where it keeps its data, for example its permissions were changed. A parent must learn that the PC is not controlled, why, and what to do. It is not decided where this is shown.

### 6.2 Web panel: frame and entry

#### WP-01 Loading the panel

Stage 2 | Exists (the text "Loading...") | Ref E09-F01

- Shown for a few seconds on the first visit. Also a state for "could not load".

#### WP-02 Not signed in

Stage 2 | Planned | Ref E09-F01

- The first page of a visitor: what Brushka is in one or two sentences, "Sign in", "Create account". Both buttons lead to the sign-in pages (ID-01).
- Extra states: sign-in failed; sign-out not complete ("You may still be signed in on the sign-in page"); your session ended, sign in again.

#### WP-03 Navigation and frame

Stage 2 | Planned | Ref E09-F01

- Sections in the first version: Family, Devices, Rules.
- Later also: Dashboard, Requests, Reports, Alerts, Settings. Please plan the navigation for all of them on a phone.
- A sign that there are new requests or alerts (stage 3).
- Parent's name and "Sign out".
- A "Source code" link that can be reached from every page, for example in a footer. Our license requires it. Later also privacy notice and terms.

#### WP-04 Page not found

Stage 2 | Exists (plain text) | Ref E09-F01

#### WP-05 Service not available

Stage 2 | Planned | Ref E09-F01

- The whole service does not answer. The parent is not signed out and can try again.
- Calm the parent: the devices keep following the rules.

#### WP-06 Choose your user name

Stage 3 | Planned, may be cut | Ref E02-F01

- Once, after the first sign-in: one field for a user name. The family sees it, and the parent can also sign in with it.
- States: not allowed characters, already taken.

#### WP-07 Invite code

Stage 3 | Not decided | Ref E14-F01

- During the beta only invited people can join. Where they enter the code is not decided.

#### WP-08 Privacy notice and terms

Stage 3 | Planned | Ref E13-F01

- Two pages with long text that must be readable on a phone.
- Where a new parent accepts them is not decided, see section 9.

### 6.3 Web panel: dashboard

#### WP-10 Dashboard

Stage 1 (phone, two children), stage 3 (all states and desktop) | Planned | Ref E09-F02, E05-F05, E05-F07

The page a parent opens most often: "How is it going right now?"

- Content per child: avatar, name, time left today, time used today, which PC is in use now.
- Quick actions: give extra time (WP-32), lock now (WP-33).
- Also visible: new requests for more time, alerts, a PC that has been silent for long.
- States: no children yet, child without a PC, unlimited, no time left, outside allowed hours, locked by a parent, unknown time, PC offline with the time of the last contact, one child, five children.
- Time left and time used are known for each PC. With one PC the parent sees one value. With several PCs the values can differ, so show them per PC and propose how to keep the card simple.
- The trial screen of stage 1: two children, one with one PC and one with two, the navigation, both quick actions, and one new request. No alert.
- Values change while the page is open.

### 6.4 Web panel: family

#### WP-20 Create a family

Stage 2 | Planned | Ref E09-F07

- The first step for a new parent. Fields: family name, time zone (already chosen from the browser, can be changed).
- Explain why the time zone matters: it decides when a new day starts.
- State: email not confirmed yet, so a family cannot be created.
- After this the parent needs: add a child, connect a device, link the Windows accounts, set a limit. Propose how to lead a new parent through these steps.

#### WP-21 Children

Stage 2 | Planned | Ref E09-F07

- List of children with avatar and name. Actions: add, edit, remove.

#### WP-22 Add or edit a child

Stage 2 | Planned | Ref E09-F07, E13-F01

- Fields: name, avatar.
- Avatars come from a set that you draw. Parents cannot upload photos. Propose the set, about 12, for different ages and not split into "for boys" and "for girls". The first version of the screen has no choice and shows one placeholder picture; the set comes with story E09-F07-S02.
- A hint that a nickname is enough.
- Stage 3: the parent confirms being the legal guardian of the child.

#### WP-23 Remove a child

Stage 2 | Planned | Ref E09-F07

- Confirmation that names the child and says what is lost for good: profile, limits, and usage history. Brushka stops limiting the child's time on all their devices.

#### WP-24 Members

Stage 3 | Planned | Ref E09-F07, E03-F03, E03-F04

- List of parents: name, email, role (Owner or Admin), invitations that wait for an answer.
- Actions: invite, cancel an invitation or send it again, remove an Admin, leave the family, transfer ownership. Which actions are visible depends on the role.
- With one parent: suggest inviting a second one. If one parent can no longer sign in, the other one can remove and invite them again.
- Removing, leaving, and transferring need a confirmation.

#### WP-25 Invite a parent

Stage 3 | Planned | Ref E03-F03

- Field: email. Explain that an Admin can manage children, PCs, and rules.
- States: sent, already invited, already a member.

#### WP-26 Accept an invitation

Stage 3 | Planned | Ref E03-F03

- Opened from the email. Shows the family name and who invites. Actions: join, not now.
- States: invitation expired or already used, already in another family (a parent can be in only one family).

#### WP-27 PINs

Stage 3 | Planned | Ref E09-F07, E03-F05

- List of up to 10 PINs, each with a label such as "Grandma". Actions: add, rename, change, delete.
- The PIN itself is never shown again after saving.
- Explain what a PIN is for, and that a changed PIN reaches a PC only when the PC is online.
- States: no PINs yet, 10 of 10 used.

#### WP-28 History of changes

Stage 3 | Planned, may be cut | Ref E03-F06

- Who changed what and when: rules, members, PINs, PCs, extra time given with a PIN.
- A long list, newest first.

#### WP-29 Delete the family

Stage 3 | Planned | Ref E03-F07

- Only for the Owner. Deletes all data of the family for good and disconnects all PCs.
- Needs a confirmation that cannot happen by accident.

### 6.5 Web panel: rules

#### WP-30 Daily limits of a child

Stage 2 | Planned | Ref E09-F03

- Limits are per device, and devices can have different ones. With two or more devices, a switch at the top chooses the device. The shared limit for all devices together comes later (E09-F03-S02).
- For the chosen device: time left today, used today, and the last contact, because the numbers are from then. With two or more devices also the time used on all of them.
- The week is a list of seven days from Monday, each with its limit: a duration, "No limit", or "Not allowed" for 0 minutes. Today is marked.
- A press on a day opens a form on its own page: one or several days, "Select all days", hours and minutes up to 24 hours or "No limit", "Save", and "Cancel". A hint explains 0 minutes.
- A family with several children starts with a list of them. An only child opens at once.
- States: no family, no children, child without a device, one device, several devices, no limit on any day (the start value), no time left, today's numbers not available while the limits still work, limit saved, save running, wrong input, service not available, profile deleted, device no longer used by the child.
- Conflict: the limits changed in the meantime. The input stays, the parent is told and saves again.

#### WP-31 Allowed hours

Stage 3 | Planned | Ref E09-F03, E05-F03

- For each day of the week: one or more time ranges, for example 07:00 to 08:00 and 15:00 to 20:00. A whole day can be allowed or not allowed.
- Must be usable on a phone.
- States: overlapping ranges, end before start.

#### WP-32 Give extra time

Stage 3 | Planned | Ref E09-F03, E05-F05

- Minutes for today, for one PC or for all PCs of the child. Should take a few seconds on a phone.
- State: PC offline, the time arrives when it is online again.
- Shows extra time already given today.
- State: the child has no limit today, so extra time changes nothing.

#### WP-33 Lock now

Stage 3 | Planned, may be cut | Ref E05-F07

- Stops all PCs of a child at once until a chosen time.
- State: PC offline, the lock arrives when it is online again.

#### WP-34 Ready-made rules

Stage 3 | Planned, may be cut | Ref E05-F08

- Sets such as "School day", "Weekend", "Holidays" that fill in limits and hours.

#### WP-35 Requests for more time

Stage 3 | Planned, may be cut | Ref E09-F05, E05-F06

- List: child, PC, minutes, time of the request. Actions: approve, decline.
- States: no requests, new request arrives while the page is open, already answered by the other parent, older requests.

### 6.6 Web panel: devices

#### WP-40 Devices

Stage 2 | Planned | Ref E09-F06, E04-F03

- List of PCs: name, last contact. Action: add a PC.
- Stage 3 adds: online or offline, which child uses it now, version of the app, and warnings, for example "needs attention" when Brushka could not update itself on this PC.

#### WP-41 Add a PC

Stage 2 | Planned | Ref E09-F06

The other half of the pairing window AG-08. The parent usually stands at the PC with a phone.

1. **Install:** short instructions and a link to the download page (IN-02, drawn in stage 3). They are on the same page as step 2, above the code. When the parent came by the link from the PC, they are not shown.
2. **Enter the code:** eight letters. Small letters and spaces are accepted. When the parent scanned the QR code or opened the address from the PC, the code may already be filled in.
3. **Check:** shows when the pairing was started, and the Windows and app version that the PC reports. The versions are not verified, and the screen says so. The parent is asked: is the PC in front of you, and does it show the same code? A clear warning: never confirm a code that someone sent you. If the parent answers no, nothing is connected and the parent is back at step 2. This step is shown also when the code was filled in automatically.
4. **Name the PC**, for example "Potato PC". The example is a joke: each language gets its own, not a translation.
5. **Done:** the PC is connected. Next step: link the Windows accounts (WP-42).

States:

- The code does not work. The text is always the same, for a wrong, expired, or used code. We do not say which, for security.
- Too many attempts, wait some minutes.
- Could not finish, "2 attempts left". The parent presses a button to try again with the same code. It never happens automatically. There is no name field here, because the name of the first attempt stays.
- No attempts left: the PC shows a new code, start again.

#### WP-42 One PC and its Windows accounts

Stage 2 | Planned | Ref E09-F06, E04-F02

- The name of the PC and its last contact.
- Grouped by child: each child of the family with its Windows accounts on this PC, each with "Remove", and "Add an account". One child can have several accounts.
- "Add an account" opens a choice in place with the accounts that nobody uses. A press on one saves at once.
- All other accounts are listed below as "Not managed". Accounts of parents stay there, and nobody has to choose it.
- "Remove" asks for a confirmation in place: Brushka stops limiting the time in this account. When it is the child's last account on this PC, it also says that the limit for this PC is reset.
- Accounts with administrator rights are marked "Admin", also in the choice.
- States: the PC has not reported its accounts yet ("Check again"), child without an account, account without a name, no free account, new account found, no children in the family yet, the PC is no longer in the family, the data has changed meanwhile.

#### WP-43 Rename or disconnect a PC

Stage 3 | Planned | Ref E04-F03, E04-F04

- Disconnecting needs a confirmation: the PC stops controlling time at once, or when it is online again.

#### WP-44 Warning: the child is an administrator

Stage 3 | Planned | Ref E04-F05

- A child with administrator rights in Windows can switch Brushka off. The warning stays visible until it is fixed.
- Leads to a guide: how to make the account a normal one, step by step.

### 6.7 Web panel: reports and alerts

#### WP-50 Usage report

Stage 3 | Planned | Ref E09-F04

- Per child: time used per day for the last 7 or 30 days, and how much of it on each PC, in hours and minutes.
- Must be readable on a phone with 30 days.
- States: no data yet, days without use, today is not over yet.

#### WP-51 Alerts

Stage 3 | Planned | Ref E09-F09, E08-F04, E08-F05

- Attempts to get around Brushka, and PCs that have not been in contact for long.
- Examples: the clock of the PC was changed, wrong PIN many times, the PC was started in Safe Mode, Brushka was uninstalled.
- Tone: inform, do not accuse. Many alerts have a harmless reason.
- For each alert: what happened, on which PC, when, what the parent can do.
- States: no alerts, new, already seen.

### 6.8 Web panel: settings

#### WP-60 Profile and language

Stage 3 | Planned | Ref E09-F08

- Name shown to the family, email, language (English or Russian). Later also the choice of a theme.

#### WP-61 Sign-in methods

Stage 3 | Planned | Ref E09-F08, E02-F04, E02-F07

- Google and Microsoft: connect or disconnect.
- Two-step sign-in with an app may be added here.

#### WP-62 Active sessions

Stage 3 | Planned, may be cut | Ref E02-F06

- Where the parent is signed in, and "Sign out everywhere".

#### WP-63 Email notifications

Stage 3 | Planned, may be cut | Ref E11-F03

- Which events send an email to this parent.

#### WP-64 Download my data

Stage 3 | Planned | Ref E13-F02

- One file with all data of the family. States: preparing, ready, failed.

#### WP-65 Delete my account

Stage 3 | Planned | Ref E13-F03

- Confirmation that explains what is deleted.
- If the parent is the Owner of the family: first transfer the family to another parent or delete it.

#### WP-66 Feedback

Stage 3 | Planned, may be cut | Ref E14-F02

- A short form for beta families. States: sent, not sent.

### 6.9 Sign-in pages

#### ID-01 Branding of the sign-in pages

Stage 2 | Exists (standard look of Zitadel) | Ref E02-F01, ADR-0024

- We need from you: a logo that works on these pages, an icon, colors (background, text, main button, warning), and a font choice.
- The pages: sign in, create account (asks for email, first and last name, password), code from the email, password reset, choose an account. Later also Google and Microsoft buttons and two-step sign-in.
- Draw one sign-in page as an example. We send you screenshots of the real pages.

### 6.10 Emails

#### EM-01 Shared layout

Stage 3 | Exists (temporary look) | Ref E11-F02

- Content: logo, greeting, text, one main button, the same link as text, a short note why this email was sent, signature.

#### EM-02 The emails

Stage 3 | Planned | Ref E11-F02, E03-F03, E08-F04, E08-F05, E05-F06

| Email | Main message | Button |
|---|---|---|
| Invitation | Who invites you to which family | See the invitation |
| Alert | What happened on which PC | Open alerts |
| PC is silent | A PC has not been in contact for long | Open devices |
| Request for more time | Which child asks for how many minutes | Answer the request |

The emails with the code for confirming an address and for resetting a password are sent by the sign-in product (ID-01), not by us. You do not need to design them.

### 6.11 Installer and download page

#### IN-01 Installer

Stage 3 | Planned | Ref E12-F01

- A standard Windows installer. We need the app icon and perhaps one or two images. The exact sizes come before stage 3.

#### IN-02 Download page

Stage 3 | Planned | Ref E12-F05

- What it is, for which Windows, the download button, and a link to the guide. Opened on a phone, it must explain that the download is for the PC.

#### IN-03 Install guide

Stage 3 | Planned | Ref E12-F05

- Step by step with pictures:
  - Download and install.
  - Windows shows a warning, because Brushka has no paid certificate during the beta. Explain it honestly.
  - Give each child a normal Windows account without administrator rights.
  - Connect the PC (WP-41).
  - Optional protection for advanced parents: firmware password and disk encryption.

## 7. Main journeys

Please connect the screens of these journeys in a clickable prototype.

| Journey | Screens | Stage |
|---|---|---|
| First setup by a parent | WP-02, ID-01, WP-20, WP-22, WP-41 together with AG-08, WP-42, WP-30 | 2 |
| Time runs out | AG-06 (stage 3), AG-05 | 2 and 3 |
| Child asks for more time | AG-05 or AG-11, AG-13, email, WP-35, AG-13 | 3 |
| Grandparent helps without internet | AG-05, AG-12 | 3 |
| Parent checks and reacts on a phone | WP-10, WP-32 or WP-33 | 3 |
| Second parent joins | WP-25, email, ID-01, WP-26 | 3 |

## 8. Figma file

- Pages: Brand, Components, Agent, Panel, Sign-in, Emails, Installer and download, Prototype.
- Name frames by ID, state, and size, for example `WP-41 / code wrong / 360`.
- Use Figma variables and styles for colors, spacing, corner radius, and text.
- Use components with variants. Minimum set: button, link, text field, code field, time field, selection list, checkbox, switch, tabs, card, list row, table, badge, avatar, menu, dialog, message inside a page, short notification, progress, tooltip.
- Every control has the states normal, hover, pressed, focused, disabled, and error where it applies.
- Windows and web may look slightly different where Windows users expect it, but they share colors, type, and character.

Exports:

| What | Format |
|---|---|
| Logo, mascot, icons, illustrations, avatars | SVG |
| App icon | SVG and PNG at 16, 20, 24, 32, 40, 48, 64, 256 px. Redraw the small sizes, do not only shrink them |
| Tray icon, each state | SVG and PNG at 16, 20, 24, 32 px |
| Browser icon | SVG, PNG at 32, 180, 192, 512 px |
| Logo and images for emails | PNG at double size |

## 9. Open questions on our side

We will answer these before the stage that needs them. Do not guess, ask.

| Question | Screens | Needed for |
|---|---|---|
| How long is the countdown before the sign-out, and how long is the warning before an unexpected end? | AG-05, AG-07 | Stage 2, use "2 minutes" as an example |
| Are warnings visible above every full-screen game? Some games may cover them | AG-06, AG-07 | Stage 2 |
| Do extra time and a PIN also help outside the allowed hours or during a lock? This decides which buttons the overlay shows there | AG-05, AG-12, WP-32 | Stage 3 |
| Can a parent end a lock earlier? | WP-33 | Stage 3 |
| Must an invitation be accepted with the same email it was sent to? | WP-26 | Stage 3 |
| May a parent remove the last way to sign in? | WP-61 | Stage 3 |
| How long is a PIN, and is it digits only? | AG-12, WP-27 | Stage 3 |
| Which amounts of time can be chosen, and is there a maximum? | AG-12, AG-13, WP-32, WP-33 | Stage 3 |
| Does the child get a warning before "Lock now" takes effect? | AG-05, AG-07, WP-33 | Stage 3 |
| Can a parent change the family name and time zone later? | WP-20 | Stage 3 |
| Can a parent approve a different number of minutes than the child asked for? | WP-35, AG-13 | Stage 3 |
| Can a parent choose the language of the child's PC, or does it always follow Windows? | WP-22, WP-42 | Stage 3 |
| Who may report a problem from the PC, and what is sent? | AG-15 | Stage 3 |
| Where does a parent learn that screen time control is off? | AG-16 | Stage 3 |
| Where is the invite code entered, and where are the terms accepted? | WP-07, WP-08 | Stage 3 |

## 10. Later ideas

Not part of this work, but good to know for the style. Planned for the beta and ordered separately: dark and child-friendly themes that parents and children can choose. After the beta: an own picture on the overlay, family chat, a mobile app for parents, time limits for single apps, Android, iOS, and macOS.
