# ADR-0032: Structure of the web panel

Status: Accepted

## Context

The panel project (`Brushka.Web.Panel`, [ADR-0007](0007-blazor-wasm-web-panel.md)) has only the template folders `Pages/` and `Layout/`. E09 adds screens for families, devices, and rules, and several agents will work on them in parallel, so the structure must be set before the first screen.

The layers of [ADR-0014](0014-clean-architecture-modules.md) do not fit. They protect domain logic, and the panel has none: it shows values the API computes ([ADR-0017](0017-independent-web-panel.md)).

## Decision

One project with vertical slices. A screen, its components, its API client, and its texts sit together in one feature folder. From Clean Architecture the panel takes only the rule that dependencies go in one direction.

### Folders

| Folder | Contents | Uses |
|---|---|---|
| `Bootstrap` | Registration of services | every folder |
| `Shell` | The frame with navigation, sign-out, and footer; the welcome, "Service not available", and "Page not found" pages; the choice of the language | `Session`, `Live`, `Api`, `Addresses`, `Ui` |
| `Features/<Feature>` | Screens, their components, the feature's API client and texts. First features: `Family`, `Devices`, `Rules` | `CurrentFamily`, `Session`, `Live`, `Api`, `Addresses`, `Ui` |
| `CurrentFamily` | The family of the signed-in parent with its children, and the loader that shows a screen once the family is known, shared by all features | `Session`, `Api`, `Addresses`, `Ui` |
| `Session` | The state of the session, the signed-in parent, start of a sign-in | `Api` |
| `Live` | The SignalR connection and its nudges | `Session`, `Api` |
| `Api` | HTTP setup, the CSRF header, translation of failed answers into errors | nothing |
| `Addresses` | The addresses of the screens | nothing |
| `Ui` | Components and services without knowledge of the product: buttons, fields, dialogs, error messages, the history of the browser | nothing |

- Dependencies go only in the direction of the table, never in a circle.
- A feature never uses another feature. It links to another feature's screen by an address from `Addresses`, not through a type. A component that two features need moves to `Ui` when it knows nothing about the product; otherwise each feature keeps its own.
- `Ui` does not use `Brushka.Shared.Contracts`. Its components take plain values as parameters, so an API change never reaches them.
- `App.razor`, `Program.cs`, and `_Imports.razor` stay in the project root and may use every folder.

### Components and API calls

- A screen (a component with a route) loads its data through the feature's typed client, for example `IFamilyClient`. Components never use `HttpClient`. Child components get values as parameters and report through `EventCallback`, except those of the next point.
- Two kinds of components without a route may use services and hold state, as a screen does:
  - A loader that several screens share (`FamilyLoader` in `CurrentFamily`, because the screens of every feature need the family).
  - The content of a screen whose path has an ID, such as `/family/children/{ChildId}`. The screen leaves the data of the item to exactly one component, whether it edits the item (`ChildEditor`) or shows it (`ChildLimits`). `@key` with every ID of the path stands on this component or on the loader around it. Blazor keeps a screen when only the ID changes; the key makes it create the content again, so input and late answers of another item are dropped. Values of the query are plain parameters and not part of the key. A screen without an ID in its path loads its data itself.
- Every other component may inject only `IStringLocalizer<T>` and the text services of its feature (`IDurationText`, `IDayNames`). A text service has no state, returns only texts, and takes nothing but `IStringLocalizer<T>` in its constructor, so its result depends only on the arguments and the language. Everything else is a parameter, also the current time and the time zone.
- All other state lives in the screen. A component keeps only what its own elements need: an element reference, a generated `id`, or a flag that decides about the focus. State that several screens of one feature need is a service of that feature.
- A screen with steps (`AddDeviceScreen`) has one address. The steps after the first share one entry in the history of the browser, marked by its state, so "Back" on a phone returns to the first step with its input instead of leaving the page. When the screen itself returns to the first step, it goes back in the history, because replacing the entry would leave two equal steps in a row. An address per step would need shared state and a guard against opening a later step directly; no history at all would lose the input on "Back". Blazor does not render again when only the state of the entry changes, so the screen listens to `NavigationManager.LocationChanged`.
- The only state that features share is the parent's family, in `CurrentFamily` (owner decision of 2026-12-28): almost every request needs the family's ID, and devices and rules need its children. It is loaded when a screen first asks for it. A feature that changes the family tells `CurrentFamily` to load it again and never edits the shared copy. It does so after every write, whatever the result, also when the call ends with an exception: the API may have applied the change, and a refusal can mean that the shared copy is old.
- `CurrentFamily` never keeps a failure, so the next screen that asks loads again. A load that started before a reported change may still answer the callers that already wait for it. No later caller gets the old family, even when the new load fails.
- Accepted limit (owner decision of 2026-12-28): a change made in another browser or by the other parent is visible only after a page load, until live updates exist.
- `Api` has one method that takes an `ApiRequest`, the shape of the server and the Windows client ([ADR-0025](0025-outbound-http-api-client.md), [ADR-0029](0029-windows-client-server-connection.md); owner decision of 2026-12-28). The code is not shared, because the panel references no server or Windows project. The log names the operation of a request, never its address, body, or `ETag`, so no ID of a family or child reaches it.
- All JSON goes through one source-generated `PanelJsonContext` in `Api`, and `IApiClient` takes the `JsonTypeInfo<T>` of a body and of an answer, as in ADR-0025. Trimming the published panel can break JSON that is found by reflection, and unit tests do not show it. A type that is missing in the context fails the build.
- A running write is not cancelled when the parent leaves the screen, because they already pressed "Save". The screen does not navigate after it was left.
- A refusal carries the field errors of a `400`. The API reports errors of its domain validation under an empty name; a screen shows them next to the form.
- A client returns expected failures as a `union` ([ADR-0013](0013-expected-errors-as-unions.md)). It returns the DTOs of `Brushka.Shared.Contracts` as they are; a feature adds its own model only when a form needs another shape.

### Texts

- Texts are read with `IStringLocalizer<T>`, the documented way for Blazor. Each folder with texts has one marker class and its files, for example `ShellText`, `ShellText.resx`, and `ShellText.ru.resx`. The localizer in a component is always called `Text`: a test finds the used keys by this name, because the compiler does not check them.
- `Ui` has texts only for messages that are the same in every feature, such as an unavailable service. All other texts reach its components as parameters.
- The texts are Russian when the browser's first language is Russian, otherwise English. Dates and numbers follow the browser's culture. A new language needs only new `.resx` files.
- Exception: the error bar in `index.html` has both languages at once, because .NET may not run when it is shown.

### Session states

At every start the panel asks `GET /auth/user` and then sends `POST /api/v1/parents`, which creates the account after the first sign-in and refreshes email and login. No screen is shown before both succeeded.

| State | Cause | The parent sees |
|---|---|---|
| Starting | No answer yet | A loading text |
| Signed out | `401` of `/auth/user` at the start | Welcome page |
| Session ended | `401` on any later request, `POST /api/v1/parents` at the start included | Welcome page with a message |
| Unavailable | At the start: `5xx`, no connection, timeout, or an unexpected answer | "Service not available" with "Try again" |
| Signed in | Both calls succeeded | The requested page |

- The panel never leaves the page by itself. The parent starts a sign-in with a button of the welcome page, and `Session` alone performs it. A redirect would hide the message after a failed sign-in and send the parent back to the sign-in after a sign-out (owner decision of 2026-12-28).
- The welcome page replaces the content of every address and keeps the address, so the sign-in returns to it.

### Lost session and unavailable service

- `401` is handled in one place. `Api` reports it through an interface that it declares and `Session` implements. A feature never handles it. The error value still reaches the feature, because the union lists it: the feature's client and `CurrentFamily` pass it on, and the screen shows nothing for it, because the welcome page has already replaced the screen (owner decision of 2026-12-28).
- `503` becomes an error value that the screen shows with a component from `Ui`. It keeps the extension members of the problem details, because a refused pairing says there how many attempts remain. The members can be missing, because the panel host also answers `503`, so a screen must work without them. It never starts a sign-in, and `Api` never repeats a request on its own: some requests, such as confirming a pairing, use up an attempt.
- An unhandled error shows the error bar of `index.html`. Blazor shows it by itself only after its own files have loaded, so `wwwroot/js/start.js` starts Blazor and shows the bar when that fails. It listens for unhandled rejections, because the promise of `Blazor.start()` stays pending when `dotnet.js` cannot be loaded (observed on 2026-12-28 with SDK 11.0.101).

### Tests

Component tests use [bUnit](https://www.nuget.org/packages/bunit) (MIT, has a `net11.0` build) in `Brushka.Web.Panel.UnitTests`. They replace the feature's client, not the HTTP layer. `Api` is tested over a scripted HTTP handler.

### Enforcement

Folder borders are not project borders, so the compiler does not check them. Architecture tests in `src/tests/fitness/Brushka.Web.ArchitectureTests` do, for the panel's folders above and for the host's folders ([ADR-0016](0016-web-panel-bff.md), Host structure). They read the compiled assemblies, so they also see a component that is used only in markup. They do not see a constant or a `nameof` of another folder, because the compiler replaces both with their value; review checks these. A folder that is not in the table fails them, so a new folder needs a change of this ADR. The tables of the panel and the host exempt the logging code that `stbychkov.AutoLoggerMessage` emits, by the same three full names as the server tests ([ADR-0014](0014-clean-architecture-modules.md), Enforcement).

## Alternatives

- Layer projects as in the server modules: no domain to protect, and every screen would be spread over several projects.
- One project per feature: the compiler checks the borders, but three small features do not pay for the extra projects. Moving a feature folder into its own project later is mechanical, because features do not use each other.
- Folders by kind (`Pages/`, `Components/`, `Services/`), as in the template: no rules to learn, but one change touches every folder and nothing separates the features.
- Fluxor or another central store: useful when many screens change the same state. Here the API holds the state, and live updates only tell a screen to load it again.
- The family as part of `Session`: one folder less, but it mixes the sign-in with family data, and every change of the family would touch the code that decides whether a parent is signed in.
- Every feature loads the family itself: no shared state, but the same requests and the same "no family yet" case in each feature.
- Loading the family each time a screen opens: changes made elsewhere appear sooner, but every screen waits for two more requests, and live updates will replace it.
- One method per verb in `IApiClient` (`Get`, `Post`, `Put`, `Delete`): shorter calls, but another shape than the other two clients, and overloads for the body and `If-Match`.
- The screen loads the data of its item itself, and its components only get values: one kind of component less, but each such screen must reset its state and recognize late answers by hand. The first version of `ChildScreen` did, and its comparison of IDs missed a parent who left a child and came back.
- Finished texts as parameters instead of text services: one rule less, but the component above would prepare every text of a list, such as the names and limits of seven days, and the result would be the same.
- Mediator in the panel: another step between a screen and its client, without a second caller or shared pipeline that needs it.

## Consequences

- Several features can be built in parallel with few merge conflicts.
- Similar components can exist in two features. That is accepted until they are clearly the same.
- `Ui` can move to a Razor class library when a mobile parent app needs it.
- The template folders `Pages/` and `Layout/` are gone.
