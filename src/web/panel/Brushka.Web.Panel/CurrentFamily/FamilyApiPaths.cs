namespace Brushka.Web.Panel.CurrentFamily;

internal static class FamilyApiPaths
{
    public const string Families = "/api/v1/families";

    public static string Family(Guid familyId) => $"{Families}/{familyId}";

    public static string Devices(Guid familyId) => $"{Family(familyId)}/devices";
}
