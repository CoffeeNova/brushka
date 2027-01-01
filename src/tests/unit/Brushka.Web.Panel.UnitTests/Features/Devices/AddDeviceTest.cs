using AngleSharp.Dom;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Features.Devices;
using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

[SetUICulture("en")]
[SetCulture("en-GB")]
public abstract class AddDeviceTest
{
    private protected const string Address = "/devices/add";
    private protected const string Code = "BCDF-GHJK";
    private protected const string OtherCode = "ZZZZ-ZZZZ";
    private protected const string Next = "Next";
    private protected const string Yes = "Yes, the code matches";
    private protected const string No = "No";
    private protected const string AddAnother = "Add another device";

    private protected static readonly FamilyResponse Family = new(Guid.NewGuid(), "Smith", "Europe/Berlin", [], []);
    private protected static readonly DateTimeOffset StartedAt = new(2026, 12, 31, 13, 32, 0, TimeSpan.Zero);

    private protected PanelContext Context { get; private set; }

    [SetUp]
    public void CreateContext()
    {
        Context = new PanelContext();
        Context.SetFamily(Family);
        Preview().Returns(NewPreview(StartedAt));
        Confirm().Returns(NewDevice("Den"));
    }

    [TearDown]
    public async Task DisposeContext() => await Context.DisposeAsync();

    private protected IRenderedComponent<App> Open(string address = Address) =>
        Context.Open(address, new SignedIn("Anna"));

    private protected IRenderedComponent<App> OpenCheck()
    {
        var app = Open();
        SubmitCode(app, Code);
        return app;
    }

    private protected IRenderedComponent<App> OpenName()
    {
        var app = OpenCheck();
        Press(app, Yes);
        return app;
    }

    // Opens the screen and sends the name, so the scripted answer of the confirmation is shown.
    private protected IRenderedComponent<App> OpenConfirmed(string name = "Den")
    {
        var app = OpenName();
        SubmitName(app, name);
        return app;
    }

    private protected Task<PreviewPairingResult> Preview() =>
        Context.DeviceClient.PreviewPairing(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>());

    private protected Task<ConfirmPairingResult> Confirm() =>
        Context.DeviceClient.ConfirmPairing(
            Arg.Any<Guid>(),
            Arg.Any<string>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>()
        );

    private protected void AssertCalls(int previews, int confirmations)
    {
        var calls = Context.DeviceClient.ReceivedCalls().Select(call => call.GetMethodInfo().Name).ToList();
        calls.Count(name => name == nameof(IDeviceClient.PreviewPairing)).ShouldBe(previews);
        calls.Count(name => name == nameof(IDeviceClient.ConfirmPairing)).ShouldBe(confirmations);
    }

    private protected static PairingPreviewResponse NewPreview(DateTimeOffset startedAt) =>
        new("Windows 11 (26300)", "0.1.0", startedAt);

    private protected static DeviceResponse NewDevice(string name) =>
        new(Guid.NewGuid(), name, "windows", "Windows 11 (26300)", "0.1.0", DateTimeOffset.UnixEpoch, null);

    private protected static void SubmitCode(IRenderedComponent<App> app, string code)
    {
        app.Find("main input").Input(code);
        app.Find("main form").Submit();
    }

    private protected static void SubmitName(IRenderedComponent<App> app, string name) => SubmitCode(app, name);

    private protected static void Press(IRenderedComponent<App> app, string label) => Button(app, label).Click();

    private protected static IElement Button(IRenderedComponent<App> app, string label) =>
        app.FindAll("main button").Single(button => button.TextContent.Trim() == label);

    private protected static string Heading(IRenderedComponent<App> app) => app.Find("main h1").TextContent.Trim();

    private protected static string MainText(IRenderedComponent<App> app) => app.Find("main").TextContent;

    private protected static void AssertCodeStep(IRenderedComponent<App> app, string code)
    {
        Heading(app).ShouldBe("Add a device");
        app.Find("main input").GetAttribute("value").ShouldBe(code);
    }
}
