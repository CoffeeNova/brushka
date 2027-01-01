using AngleSharp.Dom;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Features.Devices;
using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

[SetUICulture("en")]
[SetCulture("en-GB")]
public abstract class DeviceScreenTest
{
    private protected const string NotManaged = "Not managed";
    private protected const string Unnamed = "Unnamed account";
    private protected const string Add = "Add an account";
    private protected const string Remove = "Remove";
    private protected const string CheckAgain = "Check again";
    private protected const string TryAgain = "Try again";

    private protected static readonly FamilyChildResponse Mia = new(Guid.NewGuid(), "Mia");
    private protected static readonly FamilyChildResponse Adam = new(Guid.NewGuid(), "Adam");
    private protected static readonly FamilyResponse Family = new(
        Guid.NewGuid(),
        "Smith",
        "Europe/Berlin",
        [],
        [Mia, Adam]
    );

    private protected static readonly DeviceResponse Den = NewDevice("Den");
    private protected static readonly DeviceAccountResponse MiaAccount = NewAccount("mia", Mia.Id);
    private protected static readonly DeviceAccountResponse Dad = NewAccount("Dad") with { IsAdmin = true };
    private protected static readonly DeviceAccountResponse NoName = NewAccount(null);

    private IReadOnlyList<IElement> _headings = [];

    private protected PanelContext Context { get; private set; }

    [SetUp]
    public void CreateContext()
    {
        Context = new PanelContext();
        Context.SetFamily(Family);
        Device().Returns(Den);
        SetAccounts(Listed(MiaAccount, Dad, NoName));
        Map().Returns(new AccountMapped());
    }

    [TearDown]
    public async Task DisposeContext() => await Context.DisposeAsync();

    private protected IRenderedComponent<App> Open()
    {
        var app = Context.Open($"/devices/{Den.Id}", new SignedIn("Anna"));
        _headings = [.. app.FindAll("main h2").Select(heading => (IElement)heading.Clone())];
        return app;
    }

    private protected Task<GetDeviceResult> Device() =>
        Context.DeviceClient.GetDevice(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

    private protected Task<MapAccountResult> Map() =>
        Context.DeviceClient.MapAccount(
            Arg.Any<Guid>(),
            Arg.Any<Guid>(),
            Arg.Any<Guid?>(),
            Arg.Any<CancellationToken>()
        );

    // Each read gets the next result; the last one repeats.
    private protected void SetAccounts(ListAccountsResult first, params ListAccountsResult[] next) =>
        Accounts().Returns(first, next);

    private protected Task<ListAccountsResult> Accounts() =>
        Context.DeviceClient.ListAccounts(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

    private protected void AssertCalls(int devices, int accounts, int writes)
    {
        var calls = Context.DeviceClient.ReceivedCalls().Select(call => call.GetMethodInfo().Name).ToList();
        calls.Count(name => name == nameof(IDeviceClient.GetDevice)).ShouldBe(devices);
        calls.Count(name => name == nameof(IDeviceClient.ListAccounts)).ShouldBe(accounts);
        calls.Count(name => name == nameof(IDeviceClient.MapAccount)).ShouldBe(writes);
    }

    // The last focus call went to this element; `calls` counts all of them since the page was opened.
    private protected void AssertFocused(IElement element, int calls)
    {
        var focus = Context.JSInterop.VerifyFocusAsyncInvoke(calls);
        focus[^1].Arguments[0].ShouldBeElementReferenceTo(element);
    }

    // As the page was opened: bUnit drops the element reference from the markup when a component renders again.
    private protected IElement Heading(string child) => _headings.Single(heading => heading.TextContent == child);

    private protected static AccountsListed Listed(params IReadOnlyList<DeviceAccountResponse> accounts) =>
        new(accounts);

    private protected static DeviceResponse NewDevice(string name) =>
        new(Guid.NewGuid(), name, "windows", "Windows 11", "0.1.0", DateTimeOffset.UnixEpoch, null);

    private protected static DeviceAccountResponse NewAccount(string? name, Guid? childId = null) =>
        new(Guid.NewGuid(), name, false, childId);

    private protected static void Press(IRenderedComponent<App> app, string label) => Button(app, label).Click();

    private protected static IElement Button(IRenderedComponent<App> app, string label) =>
        app.FindAll("main button").Single(button => button.TextContent.Trim() == label);

    private protected static void PressAdd(IRenderedComponent<App> app, string child) =>
        Section(app, child).QuerySelectorAll("button").Single(button => button.TextContent.Trim() == Add).Click();

    private protected static IElement Section(IRenderedComponent<App> app, string heading) =>
        app.FindAll("main section").Single(section => HeadingOf(section) == heading);

    private protected static string[] SectionNames(IRenderedComponent<App> app) =>
        [.. app.FindAll("main section").Select(HeadingOf)];

    // The accounts of a child or of nobody, without those that an open choice offers.
    private protected static string[] AccountNames(IRenderedComponent<App> app, string heading) =>
        [.. Section(app, heading).QuerySelectorAll(".accounts .name").Select(name => name.TextContent)];

    private protected static string MainText(IRenderedComponent<App> app) => app.Find("main").TextContent;

    private static string HeadingOf(IElement section) => section.QuerySelector("h2")!.TextContent.Trim();
}
