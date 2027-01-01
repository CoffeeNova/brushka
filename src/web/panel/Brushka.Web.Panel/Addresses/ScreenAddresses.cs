namespace Brushka.Web.Panel.Addresses;

internal static class ScreenAddresses
{
    private const string Children = $"{Family}/children";

    public const string Start = "/";
    public const string Family = "/family";
    public const string NewChild = $"{Children}/new";
    public const string ChildRoute = Children + "/{ChildId:guid}";
    public const string Devices = "/devices";
    public const string AddDevice = $"{Devices}/add";
    public const string DeviceRoute = Devices + "/{DeviceId:guid}";
    public const string Rules = "/rules";
    public const string NotFound = "/not-found";

    public static string Child(Guid childId) => $"{Children}/{childId}";

    public static string Device(Guid deviceId) => $"{Devices}/{deviceId}";
}
