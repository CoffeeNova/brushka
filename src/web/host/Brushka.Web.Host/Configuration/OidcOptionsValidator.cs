using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.Configuration;

internal sealed class OidcOptionsValidator : IValidateOptions<OidcOptions>
{
    public ValidateOptionsResult Validate(string? name, OidcOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        List<string> failures =
        [
            .. CheckAuthority(options),
            .. CheckClient(options),
            .. CheckAudienceScope(options),
            .. CheckBackchannel(options),
        ];
        return failures.Count == 0 ? ValidateOptionsResult.Success : ValidateOptionsResult.Fail(failures);
    }

    private static IEnumerable<string> CheckAuthority(OidcOptions options)
    {
        var key = Key(nameof(options.Authority));
        if (!HttpAddress.TryParse(options.Authority, out var authority))
        {
            yield return $"{key} is required and must be an absolute URL.";
            yield break;
        }

        if (!authority.IsHttps && !options.AllowInsecureHttp)
            yield return $"{key} must use https unless {Key(nameof(options.AllowInsecureHttp))} is true.";

        if (authority is not { Query: "", Fragment: "", UserInfo: "" })
            yield return $"{key} must not contain a query, fragment, or user information.";
    }

    private static IEnumerable<string> CheckClient(OidcOptions options)
    {
        if (string.IsNullOrWhiteSpace(options.ClientId))
            yield return $"{Key(nameof(options.ClientId))} is required.";

        if (string.IsNullOrWhiteSpace(options.ClientSecret))
            yield return $"{Key(nameof(options.ClientSecret))} is required.";
    }

    private static IEnumerable<string> CheckAudienceScope(OidcOptions options)
    {
        if (string.IsNullOrEmpty(options.AudienceScope) || options.AudienceScope.Any(char.IsWhiteSpace))
            yield return $"{Key(nameof(options.AudienceScope))} is required and must be one scope without whitespace.";
    }

    private static IEnumerable<string> CheckBackchannel(OidcOptions options)
    {
        if (string.IsNullOrEmpty(options.BackchannelAddress))
            yield break;

        var key = Key(nameof(options.BackchannelAddress));
        if (!options.AllowInsecureHttp)
            yield return $"{key} is allowed only when {Key(nameof(options.AllowInsecureHttp))} is true.";
        else if (!HttpAddress.TryParse(options.BackchannelAddress, out var address) || !address.IsOriginOnly)
            yield return $"{key} must be a URL without a path.";
    }

    private static string Key(string property) => $"{OidcOptions.SectionName}:{property}";
}
