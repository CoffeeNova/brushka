using AngleSharp.Dom;
using Brushka.Shared.Contracts.Devices;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

internal static class DevicePages
{
    public static DeviceResponse NewDevice(string name, DateTimeOffset? lastSyncAt = null) =>
        new(Guid.NewGuid(), name, "windows", "Windows 11", "0.1.0", DateTimeOffset.UnixEpoch, lastSyncAt);

    public static void Press(IRenderedComponent<App> app, string label) => Button(app, label).Click();

    public static IElement Button(IRenderedComponent<App> app, string label) =>
        app.FindAll("main button").Single(button => button.TextContent.Trim() == label);

    public static string MainText(IRenderedComponent<App> app) => app.Find("main").TextContent;
}
