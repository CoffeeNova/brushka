namespace Brushka.Web.E2ETests.Browsing;

internal static class PanelPaths
{
    public const string Family = "/family";
    public const string Devices = "/devices";
    public const string Rules = "/rules";

    // "Page not found" has the navigation. Every section loads the family, and the panel keeps it.
    public const string Unknown = "/no-such-page";

    public const string User = "/auth/user";
    public const string Parents = "/api/v1/parents";
}
