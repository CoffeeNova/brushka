using Brushka.E2ETests.Support.Stack;
using Brushka.Server.E2ETests.Settings;
using Microsoft.Extensions.Configuration;

namespace Brushka.Server.E2ETests.Scenarios;

internal static class StackProbe
{
    public static async Task<string?> FindUnavailableReason(
        IConfiguration configuration,
        HttpClient http,
        CancellationToken cancellationToken
    )
    {
        var missing = E2ESettings.FindMissingKeys(configuration);
        if (missing.Count > 0)
            return $"Missing settings: {string.Join(", ", missing)}. {Reachability.Guide}";
        var settings = E2ESettings.Read(configuration);
        return await Reachability.FindProblem(Reachability.Discovery(settings.Authority), http, cancellationToken)
            ?? await Reachability.FindProblem(
                Reachability.MailpitInfo(settings.MailpitBaseUrl),
                http,
                cancellationToken
            )
            ?? await Reachability.FindProblem(Reachability.Ready(settings.ApiBaseUrl), http, cancellationToken);
    }
}
