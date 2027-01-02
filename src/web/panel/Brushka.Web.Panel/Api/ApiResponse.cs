using System.Collections.ObjectModel;
using System.Net;
using System.Text.Json;

namespace Brushka.Web.Panel.Api;

internal union ApiResponse<T>(ApiReplied<T>, SessionLostError, ServiceUnavailableError, RequestRefusedError);

internal sealed record ApiReplied<T>(T Value)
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
    private const string EmailVerificationRequired = "email-verification-required";

    public IReadOnlyDictionary<string, IReadOnlyList<string>> FieldErrors { get; init; } =
        ReadOnlyDictionary<string, IReadOnlyList<string>>.Empty;

    public IReadOnlyList<string> Messages => [.. FieldErrors.Values.SelectMany(texts => texts)];

    public bool IsEmailUnconfirmed => Status == HttpStatusCode.Forbidden && ProblemType == EmailVerificationRequired;
}
