namespace Brushka.Web.Host.PanelFiles;

internal static class ContentSecurityPolicy
{
    // dotnet watch talks to the open page through a local port of its own.
    private const string DevelopmentConnections = " http://localhost:* ws://localhost:*";

    public static string Create(string authority, bool isDevelopment)
    {
        var provider = new Uri(authority).GetLeftPart(UriPartial.Authority);
        var localConnections = isDevelopment ? DevelopmentConnections : string.Empty;
        string[] directives =
        [
            "default-src 'self'",
            "script-src 'self' 'wasm-unsafe-eval'",
            "style-src 'self'",
            "img-src 'self'",
            $"connect-src 'self'{localConnections}",
            // The sign-out form is redirected to the provider.
            $"form-action 'self' {provider}",
            "base-uri 'self'",
            "object-src 'none'",
            "frame-ancestors 'none'",
        ];
        return string.Join("; ", directives);
    }
}
