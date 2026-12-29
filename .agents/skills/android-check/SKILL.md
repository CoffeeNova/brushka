---
name: android-check
description: Use when a screen of the Brushka web panel has to be checked in Chrome on Android, on the emulator or a real phone, for example a form with the on-screen keyboard, a phone layout, or landscape.
---

# Android check

You operate the panel on an emulated or real Android phone through `deploy/compose/scripts/android-check.cs`. All commands, sizes, and problems: [Check the panel on Android](../../../docs/operations/android-check.md).

## 1. Before you start

1. Work in the checkout that has the tested commit.
2. Run `status` of both scripts below. When one shows a check or an environment that you did not start, somebody may be using it: ask first.
3. Tools not installed: tell the owner that `install` downloads about 3 GB and needs 13 GB, and that it accepts the Android SDK terms in their name. Install only after they agree.
4. Use the emulator. Use a phone only when the owner asks, and ask them for the current address from "Wireless debugging".

## 2. Run

From `src/`, with Docker running:

```powershell
$t = '../deploy/compose/scripts/dev-test.cs'; $a = '../deploy/compose/scripts/android-check.cs'
dotnet run $t -- up
dotnet run $t -- parent                                     # prints email and password
dotnet run --project web/host/Brushka.Web.Host              # in the background, keep it running
dotnet run $a -- up                                         # or: up --phone <address:port>
```

Sign in like a parent:

```powershell
dotnet run $a -- page take_snapshot                         # find "Sign in" and its uid
dotnet run $a -- page click <uid>
dotnet run $a -- tap 'input[name=loginName]'                # opens the keyboard
dotnet run $a -- page type_text '<email>'
dotnet run $a -- tap '[data-testid=submit-button]'
dotnet run $a -- tap 'input[name=password]'
dotnet run $a -- page type_text '<password>'
dotnet run $a -- tap '[data-testid=submit-button]'
```

The proxy allows one password step in 10 seconds.

Always at the end, also after a failure: `dotnet run $a -- down` (for a phone whose address has changed `down --phone <address:port>`), stop the panel host, `dotnet run $t -- down`.

## 3. Check a screen

- Touch with `tap`, not `page click`, whenever the keyboard can be open: `page click` can report success while it only closes the keyboard.
- On a phone Chrome can offer a saved password of the owner. `tap` and `visible` close the offer and say so; then `tap` the field again to open the keyboard.
- `tap` waits 10 seconds for its element. For anything else repeat `page take_snapshot`. Snapshots give new `uid` values each time.
- Forms: tap each field, then run `visible` on that field and on the submit button, in portrait and in landscape. A field that the keyboard covers is a defect. A button that can be reached by scrolling is not: in landscape the keyboard leaves room for one field.
- Scroll as the parent would before you call an element unreachable: `page evaluate_script "() => document.querySelector('<selector>').scrollIntoView({ block: 'center' })"`.
- Close the keyboard with `page evaluate_script "() => document.activeElement.blur()"`.
- Look at the pictures of `screenshot`; do not judge a layout from the snapshot alone.
- Read `page list_console_messages --types error` at the end.

## 4. Rules

- Never call `adb` or the page tool directly during a check on a phone. The script protects the owner's tabs and apps; a direct call does not.
- Never print `state.json` of either script, tokens, User Secrets, or `.env`.
- Never present a failure that your setup caused as a defect of the panel.

## 5. Report

- Tested commit, device, Android and Chrome version.
- Table: screen, orientation, action, expected, actual. Paths of the screenshots.
- What was not checked, and the output of both `down` commands.
