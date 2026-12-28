namespace Brushka.Web.Host.PanelFiles;

// ADR-0016, Content Security Policy.
internal static class ContentSecurityPolicy
{
    private const string DevelopmentConnections = " http://localhost:* ws://localhost:*";

    public static string Create(string authority) => Build(authority, string.Empty);

    public static string CreateForDevelopment(string authority) => Build(authority, DevelopmentConnections);

    private static string Build(string authority, string localConnections)
    {
        var provider = new Uri(authority).GetLeftPart(UriPartial.Authority);
        string[] directives =
        [
            "default-src 'self'",
            "script-src 'self' 'wasm-unsafe-eval'",
            "style-src 'self'",
            "img-src 'self'",
            $"connect-src 'self'{localConnections}",
            $"form-action 'self' {provider}",
            "base-uri 'self'",
            "object-src 'none'",
            "frame-ancestors 'none'",
        ];
        return string.Join("; ", directives);
    }
}
