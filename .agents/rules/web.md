---
paths: "src/web/**, src/tests/*/Brushka.Web.*/**"
globs:
  - "src/web/**"
  - "src/tests/*/Brushka.Web.*/**"
---

# Web panel rules

- Blazor WebAssembly, responsive (phone first). DTOs from `src/shared/contracts`.
- Independent of the backend (ADR-0017): no domain logic, never reference `Brushka.Shared.Policy` or server projects; show values the API computes. Needs a new API field? Add it additively to `/api/v1` and update the committed OpenAPI document.
- Panel structure ([ADR-0032](../../docs/architecture/decisions/0032-web-panel-structure.md)): folders `Bootstrap`, `Shell`, `Session`, `CurrentFamily`, `Api`, `Addresses`, `Live`, `Ui`, `Features/<Feature>`. A screen, its components, client, and texts go into its feature folder. Never add `Pages/`, `Components/`, or `Services/`. `Brushka.Web.ArchitectureTests` checks the folder tables of the panel and the host; when it fails, fix the code.
- A feature never uses another feature; link by address. `Ui` never uses `Api`, `Features`, or `Brushka.Shared.Contracts`.
- Components never use `HttpClient`: call the feature's typed client, which returns expected failures as a `union`. Never handle `401` in a feature: `Session` shows the welcome page, and only its buttons start a sign-in. Never redirect to a sign-in or retry a request automatically.
- Addresses of screens come from `ScreenAddresses`, routes too: `@attribute [Route(ScreenAddresses.Family)]`, never `@page`.
- The parent's family and its children come from `IParentFamily`, never from a request of the feature. Call `ReportChange` in a `finally` after every request that changes the family, whatever its result: the API may have applied it. Send such a request with `CancellationToken.None`.
- Errors on a screen: nothing for `SessionLostError`; `ServiceUnavailableMessage` for `ServiceUnavailableError`, whose `Extensions` can be empty; `FieldErrors` with an empty name next to the form.
- No Mediator, Fluxor, or project per feature in the panel.
- UI uses theme tokens (CSS custom properties) only, no literal colors or sizes. Theme switch must work without reload.
- Auth: backend for frontend (ADR-0016). The panel host (`Brushka.Web.Host`) holds all tokens in its encrypted HttpOnly cookie; the SPA never sees a token and calls `/auth`, `/api`, `/hubs` on its own origin with the header `X-CSRF: 1`. Never store tokens in browser storage.
- Panel host endpoints: every one declares its CSRF check with `RequireCsrf(...)`; use `CsrfCheck.Header` unless the browser cannot send a header (ADR-0016, HTTP contract). Endpoints that need a parent add `RequireAuthorization(SessionPolicy.Name)`; there is no default scheme.
- Blazor stays in one place of the host, the folder `PanelFiles`. The rest of the host must work with any UI.
- Panel host folders depend in one direction (ADR-0016, Host structure): calls to the identity provider go into `Provider`, the cookie session into `Sessions`. Values that the host and the panel share go into `Brushka.Shared.Contracts.Panel`.
- Run the panel only through `Brushka.Web.Host`; it has no launch profile of its own.
- No token, code, cookie, name, email, or `sub` in the host's logs. A new component that logs tokens, parents' addresses, or request addresses with a query gets a limit in `WebHostBootstrap`. `ProviderHttpLogger` has none on purpose: it logs only the provider's host and path (ADR-0016, Token renewal).
- Every type that the panel sends or reads as JSON is in `Api/PanelJsonContext`; pass its `JsonTypeInfo`. Never call a `JsonSerializer` method that takes options or finds the type at run time.
- Names that a parent types go through `NameField` and `NameCheck` of `Ui`. Send the trimmed name.
- No inline scripts (CSP). No third-party analytics or trackers.
- All strings through resource files (English and Russian): one marker class per folder, for example `FamilyText` with `FamilyText.resx` and `FamilyText.ru.resx`. Inject `IStringLocalizer<FamilyText>` always under the name `Text`; a test finds the keys by it.
- Texts say "device" and name no platform (owner decision of 2026-12-31). A text that is useless without the platform goes into the exception list of `TextFileTests`.
- In `@code` use a private static property instead of a private `static readonly` field (ADR-0015).
- Live updates via SignalR nudges, then re-fetch through REST.
