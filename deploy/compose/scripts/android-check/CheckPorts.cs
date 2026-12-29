internal static class CheckPorts
{
    public static IReadOnlyList<int> All { get; } =
    [new Uri(DevEnvironment.PanelHostUrl).Port, new Uri(DevEnvironment.ZitadelUrl).Port];
}
