using Brushka.E2ETests.Support.Stack;
using Microsoft.Extensions.Configuration;

namespace Brushka.Server.E2ETests.Settings;

internal sealed record E2ESettings(
    Uri Authority,
    Uri MailpitBaseUrl,
    Uri ApiBaseUrl,
    string ClientId,
    string ClientSecret,
    string ProjectId
)
{
    public const string RedirectUri = $"{ClientAddress.Origin}/signin-oidc";
    public const string PostLogoutRedirectUri = $"{ClientAddress.Origin}/signout-callback-oidc";

    private static readonly string[] _requiredKeys = ["Oidc:ClientId", "Oidc:ClientSecret", "Oidc:Audience"];

    public static IConfiguration LoadConfiguration() =>
        new ConfigurationBuilder().AddUserSecrets("brushka-web-host").AddEnvironmentVariables().Build();

    public static IReadOnlyList<string> FindMissingKeys(IConfiguration configuration) =>
        [.. _requiredKeys.Where(key => string.IsNullOrWhiteSpace(configuration[key]))];

    public static E2ESettings Read(IConfiguration configuration)
    {
        var missing = FindMissingKeys(configuration);
        if (missing.Count > 0)
            throw new InvalidOperationException($"Missing settings: {string.Join(", ", missing)}");

        var addresses = StackAddresses.Read(configuration);
        return new E2ESettings(
            addresses.Authority,
            addresses.Mailpit,
            addresses.Api,
            configuration["Oidc:ClientId"]!,
            configuration["Oidc:ClientSecret"]!,
            configuration["Oidc:Audience"]!
        );
    }

    // Holds the client secret.
    public override string ToString() => nameof(E2ESettings);
}
