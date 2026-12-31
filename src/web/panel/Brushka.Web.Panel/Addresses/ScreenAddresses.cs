namespace Brushka.Web.Panel.Addresses;

internal static class ScreenAddresses
{
    public const string Start = "/";
    public const string Family = "/family";
    public const string NewChild = "/family/children/new";
    public const string ChildRoute = "/family/children/{ChildId:guid}";
    public const string Devices = "/devices";
    public const string Rules = "/rules";
    public const string NotFound = "/not-found";

    public static string Child(Guid childId) => $"/family/children/{childId}";
}
