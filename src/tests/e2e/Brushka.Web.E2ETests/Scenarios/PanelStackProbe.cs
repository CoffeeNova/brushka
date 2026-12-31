using Brushka.E2ETests.Support.Stack;

namespace Brushka.Web.E2ETests.Scenarios;

internal static class PanelStackProbe
{
    public static async Task<string?> FindUnavailableReason(
        StackAddresses addresses,
        HttpClient http,
        CancellationToken cancellationToken
    )
    {
        Uri[] checks =
        [
            Reachability.Discovery(addresses.Authority),
            Reachability.MailpitInfo(addresses.Mailpit),
            Reachability.Ready(addresses.Api),
            Reachability.Ready(new Uri(ClientAddress.Origin)),
        ];
        foreach (var check in checks)
        {
            if (await Reachability.FindProblem(check, http, cancellationToken) is { } problem)
                return problem;
        }
        return null;
    }
}
