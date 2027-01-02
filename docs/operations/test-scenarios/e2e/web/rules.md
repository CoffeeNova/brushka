# Rules (web)

A parent sees how much time a child has left today on each device and sets a limit for each day of the week. Source story: [E09-F03-S01](../../../../backlog/epics/E09-web-panel.md). Format: [catalog README](../README.md). Setup and parents as in [sign-in](sign-in.md), the simulated PC as in [devices](devices.md).

### WEB-RUL-01 Set a limit for several days

Status: Planned: E15-F03-S02
Source: E09-F03-S01

Preconditions:
- The parent is signed in and has a family with one child.
- The child has an account on one paired PC with the name `Potato PC`, and no limits.

Steps:
- When the parent opens `/rules`
- Then the browser is at `/rules/children/{childId}`, and the page shows the child, `Potato PC`, "No limit today", and seven days from Monday with "No limit"
- When the parent presses Monday
- Then the form has Monday on, empty time fields, and "No limit" on
- When the parent presses "Select all days", turns "No limit" off, enters 1 hour and 30 minutes, and presses "Save"
- Then the page of the child says "Saved. The device applies the limit when it is in contact.", and every day has "1 h 30 min"
- When the parent presses Sunday, turns "No limit" on, and presses "Save"
- Then Sunday has "No limit", and the other days still have "1 h 30 min"
- When the parent presses "Back" in the browser
- Then the browser is at the page that was open before `/rules`

Observation: the page. `GET /api/v1/children/{childId}/policy` has 90 for the PC from Monday to Saturday and `null` on Sunday, and `null` on every day of `shared`.

### WEB-RUL-02 Two devices with different limits

Status: Planned: E15-F03-S02
Source: E09-F03-S01

Preconditions:
- The parent is signed in and has a family with one child.
- The child has an account on the paired PCs `Laptop` and `Den`. The limit is 120 minutes on every day on `Laptop` and 60 minutes on `Den`.

Steps:
- When the parent opens the page of the child from `/family` by its address `/rules/children/{childId}`
- Then the page has a switch with `Laptop` and `Den`, and shows the limits of the first one
- When the parent presses `Den`
- Then the address has `?device=` with the ID of `Den`, every day has "1 h", and the browser sent no request to the API
- When the parent presses Monday, enters 0 hours and 45 minutes, and presses "Save"
- Then the page shows `Den` with "45 min" on Monday and "1 h" on the other days
- When the parent presses `Laptop`
- Then every day has "2 h", and the message about the saved limit is gone
- When the parent presses "Back" in the browser
- Then the browser is at `/family`

Observation: the page, its address, and the requests of the browser. `GET /api/v1/children/{childId}/policy` has 45 only for Monday of `Den`.

### WEB-RUL-03 The limits change while the form is open

Status: Planned: E15-F03-S02
Source: E09-F03-S01

Preconditions:
- The parent is signed in and has a family with one child.
- The child has an account on one paired PC, and the limit is 60 minutes on every day.

Steps:
- Given the parent has opened the form of Monday and entered 1 hour and 15 minutes
- And meanwhile the limit of Tuesday is set to 30 minutes through `PUT /api/v1/children/{childId}/policy`
- When the parent presses "Save"
- Then the form says "The data changed in the meantime. Your input is still here: check it and save again.", and Monday, 1 hour, and 15 minutes are still there
- And no further save is sent by itself
- When the parent presses "Save" again
- Then the page of the child has "1 h 15 min" on Monday, "30 min" on Tuesday, and "1 h" on the other days

Observation: the page and the requests of the browser: one `PUT` per press, the second with the `ETag` of the policy that was read after the first.

### WEB-RUL-04 A child without a device

Status: Planned: E15-F03-S02
Source: E09-F03-S01

Preconditions:
- The parent is signed in and has a family with one child. No account is linked to the child.

Steps:
- When the parent opens `/rules`
- Then the page of the child says "To set a limit, first choose which device the child uses." and shows no days
- When the parent presses "Go to devices"
- Then the browser is at `/devices`

Observation: the page and its address.
