# Common base for the panel's screens

Story: E09-F01-S03
Communication: comm/e09-f01-s03

The channel is local (`story-comm.sh init --local`): the developer works in this clone or one of its worktrees.

## Intent

The family, devices, and rules screens will be built side by side by several agents. This story gives them one API client, one copy of the parent's family, one list of addresses, and one message for an unavailable service, so that no screen builds its own.

Goals:

- A screen story needs no change in `Api`, `CurrentFamily`, `Addresses`, or the unavailable message.
- No failure is lost: a screen can always tell the parent what went wrong.

Non-goals: content of the three sections, creating or changing a family (E09-F07-S01), live updates (E11-F01), a choice between several families, any change of the API or the panel host.

Anti-goals: automatic retries, handling `401` in a feature, a stale family shown after a failed reload.

## Approaches

The open choice was the shape of `IApiClient`.

| Approach | Trade-off | Outcome |
|---|---|---|
| One `Send` that takes an `ApiRequest` | Longer calls, and `SessionStarter` with its tests changes. A new request property needs no new method | Chosen by the owner on 2026-12-28: the server and the Windows client have the same shape (ADR-0025, ADR-0029) |
| One method per verb (`Get`, `Post`, `Put`, `Delete`) | Short calls, but another shape than the other two clients, and overloads for body and `If-Match` | Rejected |

The code is not shared with the other clients: the panel references no server or Windows project (ADR-0017).

## Design

### `Api`

```csharp
internal interface IApiClient
{
    Task<ApiAnswer<NoContent>> Send(ApiRequest request, CancellationToken cancellationToken);

    Task<ApiAnswer<T>> Send<T>(ApiRequest request, CancellationToken cancellationToken);
}

internal sealed record ApiRequest
{
    public required HttpMethod Method { get; init; }
    public required Uri Uri { get; init; }          // relative to the panel's origin, for example /api/v1/families
    public required string Operation { get; init; } // stable name for the log, for example families.list
    public object? Content { get; init; }           // sent as JSON; null sends no body
    public string? IfMatch { get; init; }           // the ETag of an earlier answer, unchanged
}
```

`Get<T>` and `Post<T>` are removed. `SessionStarter` uses `Send<T>`.

- `ApiContent<T>` gets the property `ETag` (`string?`): the header value as received, quotes included.
- `Send` without a type: every `2xx` is a success, and the body is ignored. `Send<T>` expects a body: an empty or unreadable one is still `ServiceUnavailableError`, as today.
- `RequestRefusedError` keeps `Status` and `ProblemType` and gets `FieldErrors` (`IReadOnlyDictionary<string, IReadOnlyList<string>>`), empty when there are none. The names are compared without case. `412` and `428` arrive here like every other `4xx` except `401`.
- The API reports errors of the domain validation under an empty name (`ValidationProblems.From`). They stay in the dictionary under the empty name. A screen shows them next to the form, so it must not drop them.
- `ServiceUnavailableError` gets `Extensions` (`IReadOnlyDictionary<string, JsonElement>`), filled only by a `503` with readable problem details, without the standard members (`type`, `title`, `status`, `detail`, `instance`). It is empty for every other `5xx`, a lost connection, a timeout, and a `503` without them. The panel host sends such a `503` itself, so `remainingAttempts` can be missing and a screen must cope with that.
- The defaults of `FieldErrors` and `Extensions` are one shared empty instance, so that two errors without details stay equal.
- The log names `Operation` instead of the path, like the other two clients. This also keeps family and child IDs out of the log. Never the body, the query string, or the ETag. The default logging of the client factory, which writes addresses, is removed.
- No request is ever repeated.
- JSON is written with `JsonSerializerOptions.Web`, like the reading today. The source-generated JSON of ADR-0025 is a rule for the server.

### `CurrentFamily`

```csharp
internal interface IParentFamily
{
    Task<ParentFamilyResult> Get(CancellationToken cancellationToken);

    void ReportChange();
}

internal union ParentFamilyResult(FamilyResponse, NoFamilyYet, SessionLostError, ServiceUnavailableError);
```

The type is not called `CurrentFamily`, because a class with the name of its namespace is hard to use.

- Loading: `GET /api/v1/families`; an empty list is `NoFamilyYet`; otherwise `GET /api/v1/families/{familyId}` for the first entry. The result is the DTO `FamilyResponse` as it is (ADR-0032): ID, name, time zone, members, children.
- `FamilyResponse` and `NoFamilyYet` are kept until `ReportChange` or a page load. A failure is never kept, so the next `Get` loads again.
- Callers that ask during a load share it. A caller that cancels (its screen was closed) stops only its own waiting.
- `ReportChange` forgets the kept family and any load in progress. A load that started before the report may still answer its callers, but its result is not kept.
- After a change, a failed load gives "unavailable" and never the old family.
- `SessionLostError` is passed on. A refusal (`403`, or `404` when the family disappeared between the two calls) becomes `ServiceUnavailableError`: the screen shows "Try again", and the next try starts from the list.
- One instance for the whole panel. It never survives a change of the parent, because sign-in and sign-out load the page again.
- A feature also reports a change when its changing request ended with `ServiceUnavailableError`: the API may have applied it.

Accepted limit (owner decision of 2026-12-28): a change made in another browser or by the other parent becomes visible only after a page load. Loading the family at every opening of a screen was rejected, because live updates (E11-F01) replace it anyway. The reminder goes into the notes of E11-F01 and of this story: on a nudge, `CurrentFamily` loads again and the open screen updates, which needs an event on `IParentFamily` and a decision in ADR-0032 how `Live` reaches `CurrentFamily`, because the folder table has no such dependency.

### `Addresses`

`ScreenAddresses`, a static class with constants: `Start` (`/`), `Family`, `Devices`, `Rules`, `NotFound` (`/not-found`). Used by the routes (`@attribute [Route(ScreenAddresses.Family)]`), the navigation, the start page, and the link on "Page not found". `PanelSections` is deleted. The addresses do not change.

### `Ui`

`ServiceUnavailableMessage`: uses `ErrorMessage`, has the parameter `OnRetry`, and takes title, text, and button label from the new `UiText` (`UiText.resx`, `UiText.ru.resx`). The keys `UnavailableTitle`, `UnavailableText`, and `TryAgain` move there from `ShellText` with unchanged texts.

`UnavailablePage` uses it. Its browser tab title becomes "Brushka", as on the welcome page, because `Shell` must not read the texts of `Ui`. This is the only visible change (proposed to the owner on 2026-12-28).

### Folder rules and documents

- `PanelFolderTests.Table` matches the table of ADR-0032: new rows `CurrentFamily` (`Session`, `Api`) and `Addresses` (nothing); `Shell` also uses `Addresses`; `Features` also use `CurrentFamily` and `Addresses`.
- `BadPanel` gets two planted violations: `CurrentFamily` uses a feature, `Session` uses `CurrentFamily`. `GoodPanel` gets an allowed use of `CurrentFamily` and of `Addresses` by a feature. The addresses there are not constants, because the compiler removes the use of a constant.
- ADR-0032: `Api` takes an `ApiRequest` as in ADR-0025 and ADR-0029 and logs its operation; refusals carry field errors, also under an empty name; the accepted limit of `CurrentFamily`.
- `.agents/rules/web.md`: the folders `CurrentFamily` and `Addresses`; a screen shows nothing for `SessionLostError`; report a change also after an unavailable answer; field errors with an empty name are shown; routes come from `ScreenAddresses`.
- `.agents/rules/tests.md`: new test helpers, if any.
- Backlog: status and notes of this story, the note at E11-F01.

## Acceptance criteria and tests

All tests are unit or fitness tests. The story adds no endpoint, so the integration minimum does not apply.

| Criterion | Proof | Level |
|---|---|---|
| All four methods, with and without a JSON body (a `GET` only without: browsers refuse one) | `ApiClientTests`: method, address, body, and content type of the sent request; CSRF header still sent | Unit |
| `204` is a success | `Send` returns `ApiContent<NoContent>`; `Send<T>` with an empty body stays unavailable | Unit |
| `ETag`, `If-Match`, `412` | The tag of an answer goes back unchanged in `If-Match`; `412` is a refusal with its status | Unit |
| Field errors of a `400` | By name without case; under an empty name; a refusal without `errors` has none | Unit |
| `503` keeps extensions | `remainingAttempts` is readable; `500`, `502`, `504` with the same body have none; `503` with HTML or without a body has none | Unit |
| Never repeated | `PUT`, `POST`, `DELETE` with `503`, a lost connection, and a timeout: one request each | Unit |
| Nothing private in the log | Unreadable answer to a request with a body and a query string: the log has the operation and none of both; a successful request logs no address | Unit |
| Outcomes of `CurrentFamily` | Family, no family yet, unavailable, lost session, refusal of each of the two requests | Unit |
| One load, shared | Two callers during a load send one pair of requests; a later caller sends none; one caller's cancellation leaves the other one its result | Unit |
| Load again | After `ReportChange`; after a failure; a load that was running during `ReportChange` is not kept | Unit |
| Addresses | Existing `NavigationTests` stay green with literal addresses | Unit |
| Unavailable message | `ServiceUnavailableMessageTests`: texts in English and Russian, retry calls back; `UnavailablePageTests` stay green; `TextFileTests` cover the new files | Unit |
| Folder borders | `PanelFolderTests`, two new `PlantedViolationTests` | Fitness |

Security: the story touches no token, no sign-in, and no authorization. The negative cases are the lost session (reported once, never as "unavailable") and the log test. Family isolation is enforced and tested by the API.

## Approvals

- ADR: ADR-0032 is updated, no new ADR.
- Rules: `web.md` as the story asks.
- New dependency, new data about children, hosting cost: none.

## Left to the developer

Private helpers, the split of `ApiClient` into methods, and names of tests within the rules.
