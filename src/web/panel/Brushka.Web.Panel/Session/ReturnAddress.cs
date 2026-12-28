using Brushka.Shared.Contracts.Panel;

namespace Brushka.Web.Panel.Session;

internal static class ReturnAddress
{
    // The parts of the query stay as they are: decoding them could change a code in a scanned link.
    public static string From(string address)
    {
        var uri = new Uri(address);
        var kept = uri
            .Query.TrimStart('?')
            .Split('&', StringSplitOptions.RemoveEmptyEntries)
            .Where(part => !IsMessage(part))
            .ToList();
        return kept.Count == 0 ? uri.AbsolutePath : $"{uri.AbsolutePath}?{string.Join('&', kept)}";
    }

    private static bool IsMessage(string part) => part.Split('=', 2)[0] is SignInQuery.Name or SignOutQuery.Name;
}
