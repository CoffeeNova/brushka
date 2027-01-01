# Devices (web)

A parent connects a PC to the family with the code that the PC shows, sees the devices of the family, and links the accounts of a device to children. Source stories: [E09-F06-S01 and E09-F06-S02](../../../../backlog/epics/E09-web-panel.md). Format: [catalog README](../README.md). Setup and parents as in [sign-in](sign-in.md). A PC is simulated: it starts a pairing through `POST /api/v1/devices/pairings` and polls it, as in the [server scenarios](../server/device-pairing.md). Once paired, it reports its accounts through `PUT /api/v1/devices/me/accounts` and syncs through `POST /api/v1/devices/me/sync`.

### WEB-DEV-01 Connect a device by hand

Status: Planned: E15-F03-S02
Source: E09-F06-S01

Preconditions:
- The parent is signed in and has a family.
- A PC has started a pairing and has a code.

Steps:
- When the parent opens `/devices` and presses "Add a device"
- Then the page is at `/devices/add` and shows the install instructions and an empty code field
- When the parent types the code in small letters with a space in the middle and presses "Next"
- Then the page asks "Is this device in front of you?" and shows the code as `XXXX-XXXX`, the start time, the versions with the note that they are not verified, and the warning about a code that someone sent
- When the parent presses "Yes, the code matches", enters `Potato PC`, and presses "Connect"
- Then the page says that the device "Potato PC" is connected

Observation: the page. The next poll of the PC says that it is paired, and `GET /api/v1/families/{familyId}/devices` lists `Potato PC`.

### WEB-DEV-02 Open the link of the PC without a session

Status: Planned: E15-F03-S02
Source: E09-F06-S01

Preconditions:
- The browser has no session at the panel. The parent has a family.
- A PC has started a pairing and has a code.

Steps:
- When the browser opens `/devices/add?code=XXXX-XXXX` with the code of the PC
- Then the panel shows the welcome page
- When the parent signs in
- Then the page is at `/devices/add` without the code in the address, the field has the code, and there are no install instructions
- And no pairing request was sent
- When the parent presses "Next"
- Then the page asks to check the device, as in `WEB-DEV-01`

Observation: the page, its address, and the requests of the browser.

### WEB-DEV-03 A code that does not work

Status: Planned: E15-F03-S02
Source: E09-F06-S01

Preconditions:
- The parent is signed in and has a family.

Steps:
- When the parent enters `BCDF-GHJ` on `/devices/add` and presses "Next"
- Then the field says that the code has 8 Latin letters, and no request is sent
- When the parent enters a well-formed code that no PC has and presses "Next"
- Then the page says that the code does not work, without a reason, and the field keeps the code

Observation: the page and the requests of the browser.

### WEB-DEV-04 The device is not in front of the parent

Status: Planned: E15-F03-S02
Source: E09-F06-S01

Preconditions:
- The parent is signed in and has a family.
- A PC has started a pairing and has a code.

Steps:
- When the parent enters the code, presses "Next", and presses "No" on the check
- Then the page shows the code step with an empty field
- When the parent presses "Back" in the browser
- Then the browser is at the page it came from

Observation: the page. The browser sent no confirmation, and the PC still waits.

### WEB-DEV-05 The provider is not available during the confirmation

Status: Planned: E15-F03-S02
Source: E09-F06-S01

Preconditions:
- The parent is signed in and has a family.
- A PC has started a pairing and has a code.

Steps:
- Given the parent has entered the code, confirmed the check, and entered the name `Den`
- And the identity provider is stopped
- When the parent presses "Connect"
- Then the page says that the connection could not be finished and that 2 attempts are left, and has no name field
- And no further request is sent by itself
- When the provider runs again and the parent presses "Try again"
- Then the page says that the device "Den" is connected

Observation: the page and the requests of the browser: one confirmation per press, both with the same code and name.

### WEB-DEV-06 "Back" returns to the code

Status: Planned: E15-F03-S02
Source: E09-F06-S01

Preconditions:
- The parent is signed in and has a family.
- A PC has started a pairing and has a code.
- The browser has opened `/devices`, then `/devices/add` through its button.

Steps:
- When the parent goes to the name step and presses "Back" in the browser
- Then the page shows the code step, and the field has the code
- When the parent presses "Back" again
- Then the browser is at `/devices`
- When the parent goes to the check and loads the page again
- Then the page shows the code step with an empty field

Observation: the page and its address.

### WEB-DEV-07 The list of devices

Status: Planned: E15-F03-S02
Source: E09-F06-S02

Preconditions:
- The parent is signed in and has a family without devices.

Steps:
- When the parent opens `/devices`
- Then the page says "No devices yet." and has the button "Add a device"
- When a PC with the name `Potato PC` is paired to the family, and the parent loads the page again
- Then the list has `Potato PC` with "Has not been in contact yet"
- When the PC syncs, and the parent loads the page again
- Then the list shows "Last contact: today" with the time of the sync in the time zone of the browser
- When the parent presses `Potato PC`
- Then the page of this device opens at `/devices/{deviceId}`

Observation: the page. `GET /api/v1/families/{familyId}/devices` has the same `lastSyncAt`.

### WEB-DEV-08 Link an account after adding a device

Status: Planned: E15-F03-S02
Source: E09-F06-S02

Preconditions:
- The parent is signed in and has a family with one child.
- The parent has just connected a PC and is at its last step, as in `WEB-DEV-01`.

Steps:
- When the parent presses "Choose who uses it"
- Then the page of the new device opens and says that the device has not reported its accounts yet
- When the PC reports the account `masha` and the account `Dad` with administrator rights, and the parent presses "Check again"
- Then the child "Does not use this device.", and both accounts are under "Not managed", `Dad` with the badge "Admin"
- When the parent presses "Add an account" at the child
- Then the page asks which account the child uses, and offers `masha` and `Dad`
- When the parent presses `masha`
- Then `masha` is at the child, and only `Dad` is under "Not managed"

Observation: the page. `GET /api/v1/devices/{deviceId}/accounts` has the child's ID at `masha` and none at `Dad`.

### WEB-DEV-09 Take an account from a child

Status: Planned: E15-F03-S02
Source: E09-F06-S02

Preconditions:
- The parent is signed in and has a family with one child.
- A paired PC has reported the account `masha`, and it is the only account of the child on this device.

Steps:
- When the parent opens the page of the device and presses "Remove" at `masha`
- Then the page asks whether to remove `masha`, and says that Brushka will stop limiting the time in this account and that the limit for this device is reset
- When the parent presses "Do not remove"
- Then `masha` is still at the child, and no request was sent
- When the parent presses "Remove" and then "Remove" in the question
- Then `masha` is under "Not managed", and the child "Does not use this device."

Observation: the page and the requests of the browser. `GET /api/v1/devices/{deviceId}/accounts` has no child at `masha` at the end.

### WEB-DEV-10 A device that has not reported accounts

Status: Planned: E15-F03-S02
Source: E09-F06-S02

Preconditions:
- The parent is signed in and has a family with one child.
- A PC is paired to the family and has reported no accounts.

Steps:
- When the parent opens the page of the device
- Then the page says that the device has not reported its accounts yet, and shows no child and no "Not managed"
- When the parent presses "Check again"
- Then the page says the same
- When the PC reports the account `masha`, and the parent presses "Check again"
- Then the page shows the child, and `masha` under "Not managed"

Observation: the page and the requests of the browser: none is sent without a press.
