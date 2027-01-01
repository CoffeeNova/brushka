namespace Brushka.E2ETests.Support.Stack;

// Has no setting: the redirect URIs of the client are registered for this address.
internal static class ClientAddress
{
    public const string Origin = "http://localhost:5090";

    public static bool IsClientUrl(string url) => url.StartsWith($"{Origin}/", StringComparison.Ordinal);
}
