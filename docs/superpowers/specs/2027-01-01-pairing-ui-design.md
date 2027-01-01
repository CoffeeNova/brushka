# Pairing UI design

Story: E07-F07-S01
Communication: comm/e07-f07-s01

## 1. Intent

A parent installs Brushka on a PC and has to connect that PC to the family. The PC shows a code, the parent scans or types it in the web panel, and the PC says which family it joined. This story builds everything the parent sees on the PC, the messages between service and agent behind it, the way to start over, and the family name in the API. It does not build the real pairing.

Goals:

- The parent never types the address of the panel.
- It works in any Windows account, because a parent often installs from the child's account and confirms with UAC.
- Several Windows accounts for different children on one PC keep working.
- As few screens, actions, and messages as possible.

Not in this story (E04-F01-S03 does it): RSA keys, the request for a code, polling, tokens, the 24-hour timer, and the real request for the family name.

Must not happen: the normal agent, which runs as the child, can change or remove a working pairing.

## 2. Approaches

| Approach | Trade-off | Outcome |
|---|---|---|
| Two stories: UI, messages, reset, and the family name in the API here; real pairing in E04-F01-S03 | Smaller and safer to review. Until S03 the states come from a developer mode | Chosen by the owner |
| UI and real pairing in one story | Usable at once, but one large change with keys, tokens, polling, UAC, and UI together | Rejected |

## 3. Decisions of the owner

| # | Decision | Reason |
|---|---|---|
| D1 | While the PC is unpaired, the code is shown in every Windows account. Replaces the rule "administrator sessions only" | A parent may install from the child's account. The service does not have to find out who is an administrator |
| D2 | The window opens by itself after installation and at each sign-in while unpaired. It can be closed and opened again from the tray | The parent finds it without instructions |
| D3 | The window shows a large code, a QR code, and the button "Open in browser". The address is not shown as text. Replaces the story criterion about the URL | Nobody should type an address |
| D4 | A renewed code replaces the old one, with a note that the code was updated | Nobody keeps typing the old code |
| D5 | After 24 hours unpaired no more codes are issued and the window no longer opens by itself. Starting again needs no UAC. The stop survives a restart of the service and of the PC: the time of the first start is stored on the PC, and a new start or a reset begins a new period. E04-F01-S03 builds the timer and stores the time | The code was visible in every account before, so UAC would protect nothing. Without the stored time, the codes of a PC that is restarted every day would never stop, and the stop is one of the limits on guessing |
| D6 | The address of the confirmation page is a setting of the Windows service, next to the address of the API. The server does not know the panel. For a move to another domain, server and panel run on the new domain while the old one still works, and all PCs are updated by force before the old one is switched off | The PC needs the address of the API anyway, so a move needs an update of the clients in any case. An address sent by the server would make the backend depend on its client |
| D7 | The PC asks for the family name after pairing with its own token. The anonymous poll does not carry it. It is never written to disk or to logs | The name may contain a surname |
| D8 | The connected state shows the family name to whoever has the window open, and the next step: choose in the panel which account belongs to which child. It does not close by itself and asks no question | The parent notices a wrong family |
| D9 | One action, "Connect this PC again", in the tray of every account of a paired PC: UAC, one warning, then a new code | One way for a wrong family, a move, and a fresh start |
| D10 | The reset runs in a second, elevated process of the agent program over a separate pipe for administrators only | The normal agent still cannot change a pairing |
| D11 | The reset deletes all data of the family on the PC, usage included. Usage that was not uploaded is lost, and today's count on this PC starts at zero | Data of one family must never reach another one |
| D12 | The reset and the API field for the family name are in this story. The request for the real name is in E04-F01-S03 | A device token exists only after S03 |
| D13 | `Net.Codecrete.QrCodeGenerator` 3.2.1 (MIT) draws the QR code | It returns the modules of the code, so the window draws them itself. QRCoder brings `System.Drawing.Common` for some targets |
| D14 | The PIN is a second, independent way to the same reset, in M2. Only recorded in the backlog here | Not both PIN and UAC |
| D15 | The rights of the administrators' pipe are enough; the service does not check which program is connected. Recorded as an exception in ADR-0005 and the Windows client rules | An administrator can stop the service or delete its data anyway, so the check would protect almost nothing |
| D16 | The step "Sign in as an administrator" is removed from the Add a device screen of the panel, in both languages | The code is visible in every account |
| D17 | The code of the developer mode is compiled only in Debug builds | It must not be in the installed program |
| D18 | The architecture test for direct infrastructure calls exempts one more file by its exact path, `windows/Brushka.Windows.Agent/Reset/WindowsElevation.cs` | The agent has no `Infrastructure` layer, and a new project for one call is too much. The rule stays for every other file of the agent |

Accepted risks, to be recorded in the security document:

- A child can connect a PC that is not connected yet to a family of their own. The parent sees the wrong family, or no PC in the panel, and connects it again with UAC.
- On an administrator account shared with the child, UAC asks for no password, so the child can reset the PC.
- After "Open in browser", the parent's sign-in in that browser can last up to 14 days, and a child who uses the same Windows account can reach it.

## 4. States

The service owns one pairing status and sends it to every agent. The agent only displays it.

| Status | Data | Window | Tray tooltip | Tray item |
|---|---|---|---|---|
| Not reported | none | Closed; an open one shows "Unavailable" | As today | None |
| Preparing | none | "Preparing the code" | "This PC is not set up yet" | "Connect this PC" |
| Code | user code, link | Code, QR code, button, short instructions | The same | The same |
| Unavailable | none | "No connection. Trying again." | The same | The same |
| Stopped | none | Codes have stopped, button "Get a new code" | The same | "Connect this PC", which also requests the start |
| Connected | family name or nothing | "This PC is connected", the family name when known, the next step | Time left, as today | "Connect this PC again" |

"About" is always in the menu.

Rules of the agent:

- The window opens by itself when the first status after the start of the agent is Preparing, Code, or Unavailable, and when the status changes from Connected to one of these. In every other case it stays as the user left it. There is at most one window.
- A Code with another value than the last shown code of this agent shows the note "The code was updated". The first code shows no note.
- When the pipe is lost, the status becomes "Not reported". It returns with the first status after the reconnect, and this does not open a window that the user closed.
- The family name can arrive later: a second Connected status with a name updates the open window.

Rules of the service:

- At start the status is Connected without a name when `IDeviceCredentials.Load` returns a credential, otherwise "Not reported". A credential that cannot be decrypted counts as not paired, as today. E04-F01-S03 replaces "Not reported" with the real states.
- No separate paired marker and no migration: a credential in the database means paired. So E04-F01-S03 commits the credential only when pairing succeeds and keeps the key of an open pairing in memory; a restart of the service before that starts a new pairing. Before it commits a new pairing it deletes leftover family data with the same code as the reset (for example after an unreadable credential). Both go into the notes of E04-F01-S03.
- A database that could not be read is not "no credential": the service warns once, tries again every 30 seconds, and starts no pairing before a read succeeds. So a paired PC never shows codes because of a fault.
- An operation that waits for something (the family name, a poll) reports its result only when the status is still the one it began with. So a late answer never brings back a family after a reset.
- A start request of an agent is honored only when the status is Stopped. It changes the status to Preparing. In any other status it is ignored, without ending the connection.
- A successful reset changes the status to Preparing.
- Whoever issues codes (the developer mode now, S03 later) treats Preparing as the signal to work, so no further event is needed.

## 5. Window

Based on the mockup `docs/design/images/ag-08-pairing-light.png`, plus the QR code and the button. Avalonia, current `Simple` theme, generated tokens; E07-F09-S05 restyles it.

- The code is shown as the server sends it, `XXXX-XXXX`, with the largest text of the window, readable from a distance.
- The QR code holds the link unchanged. It is dark on light with a quiet zone of four modules, and is drawn from modules, so it stays sharp at every scaling.
- "Open in browser" opens the same link in the default browser.
- The service builds the link: the setting `Pairing:ConfirmationPage` (for example `https://panel.example/devices/add`) plus `?code=XXXX-XXXX`. The agent uses it unchanged.
- `Pairing:ConfirmationPage` is required and checked at start, like `Server:BaseUrl` ([ADR-0029](../../architecture/decisions/0029-windows-client-server-connection.md)): an absolute `https` address, `http` only in the Development environment, a path is allowed, no user info, query, or fragment. It stands in the same configuration files as `Server:BaseUrl`, which only administrators can change.
- The family name is plain text. A long name wraps and does not push the next step out of the window.
- Every action works with the keyboard. The QR code has an accessible name.
- All texts are in the resources of all 7 languages.

## 6. Messages

Added to `Brushka.Windows.Contracts/Channel`. Service and agent are installed together, so the protocol version stays 1.

- Service to agent: one message `pairing` carrying the status of section 4. It is sent after the welcome when a status is reported, and at every change. An agent that is slow gets the latest status, not every step.
- Agent to service: one message `startPairing` without data. Before the hello it ends the connection like a heartbeat does.

`startPairing` is the only message of the normal agent that causes an action. ADR-0005 gets this as its single exception: it works only on an unpaired PC whose codes have stopped.

Messages on one connection are never written at the same time.

## 7. Reset

1. The tray item starts `Brushka.Windows.Agent.exe --reset-pairing` from the agent's own path, elevated. When UAC is declined, nothing happens and nothing is shown.
2. The elevated process has no tray icon and no normal channel. It shows one window: this PC leaves the family, limits stop at once, screen time that was not sent yet is lost, and the PC stays in the list of the old family until a parent removes it there. Buttons: "Connect again" and "Cancel". "Cancel" has the focus.
3. After confirmation it connects to the administrators' pipe, sends `resetPairing`, and waits up to 10 seconds for `resetDone` or `resetFailed`.
4. On success it ends, and the pairing window opens in the running agents. On a failure or timeout the window says that it did not work and offers to try again.

The administrators' pipe:

- Name `ProtectedPrefix\Administrators\Brushka.Pairing`. Only administrators can create a pipe under this prefix, so a child cannot take the name while the service is stopped. This comes from secondary sources, so the first plan task about the pipe proves it on Windows.
- Rights: SYSTEM full control, Administrators only what reading and writing need, network sign-ins denied. A process of an administrator that is not elevated has the group only for denying, so it is refused.
- One connection at a time, one request per connection, the same line format and size limit as the agent channel, and a limit of 10 seconds for the request. Anything unexpected ends the connection.
- The client asks for the anonymous impersonation level.
- The service does not check the connected process (D15).
- When the pipe cannot be created, the service logs one warning and runs on without the reset.

What the service deletes, in one transaction: the device credential, `controlled_accounts`, all usage intervals, and the family time zone. The clock state that does not belong to the family stays. When the transaction fails, nothing changes, the status stays Connected, and the answer is `resetFailed`.

- The reset and an accounting step never overlap, and no step writes data of the old family after the reset.
- A test goes through every table of the local database and fails when a new table is neither emptied by the reset nor named as kept. Later stories that store rules cannot forget it.
- The server is not informed. The device stays in the old family's panel until it is unpaired there (E04-F04).

The log says that the pairing was reset, without names, SIDs, or codes.

## 8. API

Family name:

- `GET /api/v1/devices/me` gets the required field `familyName`. Responses to parents do not change.
- The Devices module reads it through a new contract of the Families module, `IFamilyNames`, built like `IFamilyTimeZones`: null for a family outside the caller's scope.
- A device without a row or a family without a name answers `404`, as today for a missing row.
- The name is never logged.

The start of a pairing and its response do not change. The Bruno collection and the OpenAPI document follow the change.

## 9. Developer mode

Compiled only in Debug builds and runs only with `--console` in the Development environment. A Release build, and so the installed program, does not contain it.

- It walks through Preparing, Code, another Code, Unavailable, Code, and Stopped, with about 20 seconds for each.
- In Stopped it waits for the start request, then shows Preparing, Code, and Connected without a name, then with the name "Test family".
- In Connected it waits for a reset and then starts from the beginning.
- The link in it points to the local panel.
- The reset works when the console runs as administrator, because only then can the pipe be created. It deletes the local data of the developer's PC, which the operations guide says.

## 10. Security

- No authority moves to the normal agent. Its one new message cannot touch a paired PC.
- The codes, the link, and the family name are never logged, on either side.
- The family name is now sent to a paired PC and can be seen by a child there. It is not new data about children. The owner approved it (D7, D8); the security document records it.
- The elevated process takes no input except its fixed argument, and reads no file of the user. Hypothesis: with another administrator account, Windows does not pass the environment of the child's account to it. Otherwise a variable such as `DOTNET_STARTUP_HOOKS` would run code of the child with administrator rights. The developer checks this by hand from a standard account and stops if it is false.

## 11. Acceptance criteria and tests

Unit tests unless marked "integration". Levels follow `.agents/rules/tests.md`.

| # | Criterion | Proof |
|---|---|---|
| A1 | On an unpaired PC the window opens by itself in every account, once per agent start and again after a reset | Window rules for every first status and every change; a closed window stays closed after a renewal and a reconnect |
| A2 | The window shows code, QR code, and button for the same link | View model per status; the modules of the QR code equal those the library gives for the link; the button opens exactly the link |
| A3 | A renewed code replaces the old one with a note | First code without the note, second with it, the same code again without a change |
| A4 | After the stop the window does not open by itself, and the tray can start again without UAC | Window rules; the service honors `startPairing` in Stopped only, tested for every other status, Connected included |
| A5 | The connected state shows the family and the next step | View model with a name, without one, and with a name that arrives later |
| A6 | The tray shows the right tooltip and items in every status | Tray view model for every row of section 4 |
| A7 | Every agent gets the current status after the welcome and at every change | Channel tests with two channels; a late agent; writes do not interleave; integration: one real pipe round trip |
| A8 | An elevated administrator can reset, a standard user cannot | Integration: the rights of the pipe, a refused process without elevation, a name that a standard user cannot create. Manual: the real UAC dialog from a standard and from an administrator account |
| A9 | The reset deletes all family data or nothing | Integration on SQLite: every table, a failing save leaves everything; unit: status and answer for both results, no overlap with an accounting step |
| A10 | Wrong input on the administrators' pipe changes nothing | Malformed, too long, a wrong message, silence until the limit, a second request |
| A11 | The link is built from the setting and the code | Built link; every refused form of the setting; the service does not start without it |
| A12 | The PC reads its family name, never another one | Integration: own name; a device of another family gets only its own; `IFamilyNames` returns null outside the scope; parents' responses unchanged |
| A13 | No code, link, or family name in logs | Log assertions in the channel, reset, and API tests |
| A14 | All texts exist in 7 languages | Existing resource test, extended by the new keys |
| A15 | The developer mode is registered only for `--console` in Development, and is missing in Release | Host registration tests in Debug. Release is a manual run of the same tests, because CI builds only Debug; E12-F01 checks it for the installer |
| A16 | The panel no longer tells the parent to sign in as an administrator | Component test of the Add a device screen; the text key is gone in both languages |

Checked by hand in the developer mode: layout in the longest language at 100% and 200% scaling, keyboard, and scanning the QR code with a phone.

## 12. Documents to change in the story

| Document | Change |
|---|---|
| ADR-0005 | Update: pairing status and `startPairing` as the single exception, the administrators' pipe, the elevated process, rejected alternatives |
| `security-and-privacy.md` | Replace the rule "code only in administrator sessions", the restart by an administrator, and the sentence about it in the risk of 2026-12-31. Add the three accepted risks, the family name on the PC, the reset, and the two exceptions in the row about the agent channel |
| `.agents/rules/windows-client.md` | The administrators' pipe as a second exception from checking the connected process; `startPairing` and the reset in the rule about the agent |
| `overview.md` | Pairing flow and the new setting of the service, where they are described |
| ADR-0014 | Enforcement: the second named exemption (D18) |
| ADR-0029 | The setting `Pairing:ConfirmationPage`, why the server does not send the address, and how a move to another domain works (D6) |
| `E07-windows-agent.md` | Criteria and notes of this story as decided here; a note for E07-F05 about the PIN as a second way to the reset |
| `E04-devices.md` | E04-F01-S03: codes in every account, restart without UAC, use of the status, request for the family name; stop after 24 hours stays and survives a restart (D5); results of waiting operations and the credential only when the pairing was not reset meanwhile |
| `E06` epic | E06-F09: the service verifies the PIN for the reset. E06-F06-S02: a sync answer that arrives after a reset changes nothing, the clock in memory included; the time left is a second message to the agent, so writes on one connection are serialized |
| `E08` epic | E08-F05: a PC that was reset while offline shows up as silent |
| Notifications epic | Tell the parents when a PC is reset locally: panel first, push later |
| `E12-distribution.md` | Recommend a standard account for the child before installation |
| `ui-design-brief.md` | AG-03, AG-08, AG-09, AG-10, and the answered open questions |
| `docs/operations/` | Developer mode, the new setting of the service, manual checks of the reset |

Approved by the owner: the dependency (D13), the family name on the PC (D7, D8), the exceptions in ADR-0005 (D5, D15), and the exemption in ADR-0014 (D18). No new ADR, no hosting cost, no new data about children.

## 13. Left to the developer

- Names of types and files, within the rules and the names fixed above.
- How the accounting step and the reset are kept apart.
- Exact wording of the texts, close to sections 4, 5, and 7.

Calls made by the designer, not by the owner, open to objection: the name `Pairing:ConfirmationPage`, the field `familyName` in `GET /devices/me`, "Connect this PC again" only on a paired PC, the time limits of 10 seconds, no message when UAC is declined, and the steps of the developer mode.
