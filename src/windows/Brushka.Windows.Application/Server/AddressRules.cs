namespace Brushka.Windows.Application.Server;

// Rules: ADR-0029, decision 3.
internal static class AddressRules
{
    // Null when valid.
    public static string? FindProblem(string key, string? value, ServerAddressPolicy policy)
    {
        if (string.IsNullOrWhiteSpace(value))
            return Message(key, "is required");

        if (!Uri.TryCreate(value, UriKind.Absolute, out var uri))
            return Message(key, "must be an absolute URL");

        if (FindSchemeProblem(uri, policy) is { } problem)
            return Message(key, problem);

        if (uri.UserInfo.Length > 0)
            return Message(key, "must not contain user information");

        // In the text: Uri reports nothing for an empty query or fragment.
        return value.AsSpan().ContainsAny('?', '#') ? Message(key, "must not contain a query or a fragment") : null;
    }

    public static string Message(string key, string rule) => $"{key} {rule}.";

    private static string? FindSchemeProblem(Uri uri, ServerAddressPolicy policy)
    {
        if (uri.Scheme == Uri.UriSchemeHttps)
            return null;

        if (uri.Scheme == Uri.UriSchemeHttp)
            return policy == ServerAddressPolicy.AllowHttp ? null : "must use https outside Development";

        return "must use the https scheme";
    }
}
