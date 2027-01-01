namespace Brushka.E2ETests.Support.Stack;

internal static class Reachability
{
    public const string Guide = "See docs/operations/server-development.md.";

    public static Uri Discovery(Uri authority) => new(authority, "/.well-known/openid-configuration");

    public static Uri MailpitInfo(Uri mailpit) => new(mailpit, "/api/v1/info");

    public static Uri Ready(Uri service) => new(service, "/health/ready");

    public static async Task<string?> FindProblem(Uri uri, HttpClient http, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(3));
        try
        {
            using var response = await http.GetAsync(uri, timeout.Token);
            return response.IsSuccessStatusCode
                ? null
                : $"Unavailable: {uri} (HTTP {(int)response.StatusCode}). {Guide}";
        }
        catch (HttpRequestException exception)
        {
            return $"Unavailable: {uri} ({exception.Message}). {Guide}";
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return $"Unavailable: {uri} (timeout). {Guide}";
        }
    }
}
