using System.Collections.ObjectModel;
using System.Net;
using System.Text.Json;

namespace Brushka.Web.Panel.Api;

internal union ApiAnswer<T>(ApiContent<T>, SessionLostError, ServiceUnavailableError, RequestRefusedError);

internal sealed record ApiContent<T>(T Value)
{
    public string? ETag { get; init; }
}

internal sealed record NoContent;

internal sealed record SessionLostError;

// The defaults are shared instances, so errors without details are equal.
internal sealed record ServiceUnavailableError
{
    public IReadOnlyDictionary<string, JsonElement> Extensions { get; init; } =
        ReadOnlyDictionary<string, JsonElement>.Empty;
}

internal sealed record RequestRefusedError(HttpStatusCode Status, string? ProblemType)
{
    // Errors without a field have an empty name.
    public IReadOnlyDictionary<string, IReadOnlyList<string>> FieldErrors { get; init; } =
        ReadOnlyDictionary<string, IReadOnlyList<string>>.Empty;
}
