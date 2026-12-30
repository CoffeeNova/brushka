# Stricter provider address and quieter HTTP logs in the panel host

Story: E09-F11-S03
Communication: comm/e09-f11-s03

The channel is local to this clone (`story-comm.sh init --local`): the developer works on the same PC, in this clone or one of its worktrees.

## Intent

The panel host (`Brushka.Web.Host`) differs from the API in two small points: it accepts an identity provider address that the API would refuse, and it logs its calls to the provider with the default `HttpClient` logging. Both become the same as on the server (owner decision of 2026-12-31).

Non-goals: changes in the API, in the panel, in the forwarding to the API (YARP), or in the host's existing log records. No retries, no `ApiClient` in the host, no shared code between the host and the server.

## What the default logging writes today

Measured on 2026-12-31 with the panel host, `FakeProvider`, and every log level on, for a sign-in, a sign-out, and a sign-in whose token request answers `503`:

- Four `Information` records per call (start and end, each from two handlers) with the full address, and on `Trace` four more with the header names. Header values are written as `*`.
- No token, code, or client secret appeared in the sign-in and sign-out logs. No provider address in these flows had a query, so its handling was not observed.
- For the `503`, the host's own record is `Sign-in failed: ProviderUnavailable, provider error (null).` Only the default logging showed the status. The records of a failed token renewal have no status either (read in the code). So the default logging cannot be removed without a replacement.

## Behavior

### Provider address

`Oidc:Authority` is refused at startup when it has a query, a fragment, or user information. The message is `Oidc:Authority must not contain a query, fragment, or user information.`, as in `IdentityProviderOptionsValidator` of the API. The message never contains the value, because user information can be a password.

Unchanged: `http` or `https` only, `https` unless `Oidc:AllowInsecureHttp` is `true`, a path is allowed. As in the API, an address that breaks both the `https` rule and the new rule reports both. The local and compose value `http://localhost:8080` stays valid.

### Log of the provider calls

A new `ProviderHttpLogger` (`IHttpClientLogger`, folder `Provider`) replaces the default logging of the client `identity-provider`. It writes what `ApiHttpLogger` of the server writes, with the same levels and message templates:

| Event | Level | Values |
|---|---|---|
| Call starts | Debug | method, path, host |
| Status below 400 | Information | method, path, host, status, milliseconds |
| Status 400 or higher | Warning | method, path, host, status, milliseconds |
| No answer (connection error, timeout) | Warning, with the exception | method, path, host, milliseconds |

- `ApiHttpLogger` logs an operation name, or the path when a request has none. The host has no operation names, so it always logs the path (`Uri.AbsolutePath`). The provider's paths are fixed and hold no identifiers. The placeholder keeps the name `Operation`, so that one log query finds the calls of both hosts.
- Never logged: query, fragment, user information, headers, bodies.
- With `Oidc:BackchannelAddress` the host in the record is the one that was really called, because the logger runs after `BackchannelHandler`, as on the server.
- The host's own records (`SignInEvents`, `ProviderTokenClient`, `ProviderDiscovery`) do not change. A failed call therefore gives two records: the HTTP warning with the status and the host's own record with the meaning. The own record keeps its level: usually Warning, but Information for a refused renewal (`400`), which is a normal end of an old session and now also gives an HTTP warning.
- No entry in `_categoryLimits` of `WebHostBootstrap`. `.agents/rules/web.md` asks for a limit when a component logs addresses or tokens; the limits there silence framework components that write query strings, parents' addresses, or secrets. This logger writes only the provider's host and a fixed path, and a limit would remove the records it exists for.

## Approaches

1. Own logger with the behavior of the server's `ApiHttpLogger`. **Chosen by the owner ("the same as on server").** Keeps the status of a failed call and makes the logs of both hosts alike. Costs one small class that repeats the server's, because the host references no server project (ADR-0016, Consequences).
2. Only `RemoveAllLoggers()`, as in the web panel. One line, but a `503` can no longer be told from a timeout.
3. `RemoveAllLoggers()` and a status in the host's own records. No new class, but changes in several places, and the framework's sign-in handler does not hand over the status of its token request.

The designer first proposed lower levels (Debug for success, Information for failures); the owner chose the server's levels.

## Acceptance criteria and tests

| Criterion | Test | Level |
|---|---|---|
| Query, fragment, or user information in `Oidc:Authority` is refused, one case each, with a message that does not repeat the value | `OidcOptionsValidatorTests`, fails before the change | unit |
| An authority with a path stays valid; the local value stays valid | `OidcOptionsValidatorTests` (the local value has a test already) | unit |
| Startup validation of the host is wired | existing `ConfigurationTests.Start_Throws_WhenSettingIsMissing`; no new case | integration |
| Level and values of a start, a success, a `4xx`/`5xx`, and a failed call | new `ProviderHttpLoggerTests` | unit |
| An address with a query and user information, a bearer header, and bodies do not reach the log | new `ProviderHttpLoggerTests` | unit |
| The default logging is gone and the new logger is in use: after a sign-in no record comes from `System.Net.Http.HttpClient`, and the token call has a record from `ProviderHttpLogger` | new test in `SignInTests` | integration |
| No token, code, or personal data in the logs of sign-in, renewal, and sign-out | existing tests with `AssertLogsArePrivate`, which now also read the new records | integration |
| The host's own records of failures stay | existing `SignInFailureTests` and `SignOutTests` | integration |

`SignOutTests.PostLogout_StillSignsOut_WhenRevocationFails` expects a single warning from `Brushka.`. It now gets two, so it looks for the one from `Brushka.Web.Host.Provider.ProviderTokenClient`. This is an intended change of the test, not a weaker one.

## Documentation

- ADR-0016, Token renewal, next to the paragraph about the named `HttpClient`: what the host logs about calls to the provider, and why the class repeats the server's. An update of an accepted ADR, no new one.
- `docs/operations/server-development.md`: the row `Oidc__Authority` says that a query, fragment, or user information is refused.
- `docs/backlog/epics/E09-web-panel.md`: status `Done` and notes with the measurement above. `docs/backlog/README.md`: the line "Next, before E09-F07-S01 and E04-F01-S03: E09-F11-S03." is removed.

No new dependency, no new kind of child data, no hosting cost, no change of a rule. No user flow changes, so no e2e scenario changes.

## Left to the developer

The layout inside `ProviderHttpLogger` and how the unit tests build a client around it.
