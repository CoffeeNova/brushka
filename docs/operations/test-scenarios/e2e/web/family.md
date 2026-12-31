# Family and children (web)

A new parent creates the family and adds, renames, and removes children. Source story: [E09-F07-S01](../../../../backlog/epics/E09-web-panel.md). Format: [catalog README](../README.md). Setup and parents as in [sign-in](sign-in.md).

### WEB-FAM-01 Create a family

Status: Planned: E15-F03-S01
Source: E09-F07-S01

Preconditions:
- The parent is signed in and has no family.
- The browser's time zone is `Asia/Tokyo`.

Steps:
- When the browser opens `/family`
- Then the page has the heading "Create your family", and the time zone `Asia/Tokyo` is selected
- When the parent presses "Create family" without a name
- Then the field says that a name is needed, and no request is sent
- When the parent enters `Smith` and presses "Create family"
- Then the page has the heading "Family Smith", says that nobody is here yet, and has the button "Add a child"
- When the browser loads the page again
- Then it shows the same family

Observation: the page. `GET /api/v1/families/{familyId}` answers with the time zone `Asia/Tokyo`.

### WEB-FAM-02 Create a family with an unconfirmed email

Status: Planned: E15-F03-S01
Source: E09-F07-S01

Preconditions:
- The parent is signed in and has no family.

Steps:
- Given `POST /api/v1/families` answers `403` with the type `email-verification-required`
- When the parent enters `Smith` and presses "Create family"
- Then the page asks to confirm the email address and to sign in again
- And the field still has `Smith`

Observation: the page. The test answers the request itself, because the provider asks for the emailed code before it finishes a sign-in.

### WEB-FAM-03 The family was created in another tab

Status: Planned: E15-F03-S01
Source: E09-F07-S01

Preconditions:
- The parent is signed in and has no family.
- Two tabs show the form at `/family`.

Steps:
- When the parent creates the family `Smith` in the first tab
- And presses "Create family" with the name `Jones` in the second tab
- Then the second tab shows "Family Smith" without a message

Observation: the page of the second tab.

### WEB-FAM-04 Add a child

Status: Planned: E15-F03-S01
Source: E09-F07-S01

Preconditions:
- The parent has a family without children and without devices.

Steps:
- When the parent presses "Add a child"
- Then the browser is at `/family/children/new`
- When the parent enters `Mia` and presses Enter
- Then the browser is at `/family`, and the list has `Mia`
- And a hint names the next step, with a link to `/devices`
- When the parent goes back in the browser
- Then the form does not open again

Observation: the page and its address.

### WEB-FAM-05 Rename a child

Status: Planned: E15-F03-S01
Source: E09-F07-S01

Preconditions:
- The family has the child `Mia`.

Steps:
- When the parent opens `Mia` in the list
- Then the page has the heading `Mia`, and the field has the same name
- When the parent changes the name to `Max` and presses "Save"
- Then the browser is at `/family`, and the list has `Max` and not `Mia`

Observation: the page and its address.

### WEB-FAM-06 Remove a child

Status: Planned: E15-F03-S01
Source: E09-F07-S01

Preconditions:
- The family has the child `Mia`.

Steps:
- When the parent opens `Mia` and presses "Remove child"
- Then the page asks whether to remove the profile of `Mia` and says that the profile, the limits, and the usage history are deleted for good
- When the parent presses "Do not remove"
- Then the form is back, and `Mia` is still in the list at `/family`
- When the parent opens `Mia` again, presses "Remove child", then "Remove for good"
- Then the browser is at `/family`, and the list is empty
- When the browser opens the old address of the child
- Then the page says that this profile no longer exists

Observation: the page and its address.

### WEB-FAM-07 The answer to adding a child is lost

Status: Planned: E15-F03-S01
Source: E09-F07-S01

Preconditions:
- The family has no children.

Steps:
- Given the request `POST /api/v1/families/{familyId}/children` reaches the API, but the browser loses the answer
- When the parent adds the child `Mia`
- Then the page says that the service is not available and that the child may already be in the list
- And the field still has `Mia`, and the panel sent the request once
- When the parent follows the link to the list
- Then the list has `Mia` once

Observation: the page and the browser's requests. The test lets the request through and drops its answer.
