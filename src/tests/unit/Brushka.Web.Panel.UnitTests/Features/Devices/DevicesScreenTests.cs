using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Devices;
using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

[SetUICulture("en")]
[SetCulture("en-GB")]
public sealed class DevicesScreenTests
{
    private static readonly FamilyResponse _family = new(Guid.NewGuid(), "Smith", "Europe/Berlin", [], []);

    private PanelContext _context;

    [SetUp]
    public void CreateContext()
    {
        _context = new PanelContext();
        _context.SetFamily(_family);
    }

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void Open_ListsDevicesInOrder_WhenFamilyHasThem()
    {
        // Arrange
        var laptop = NewDevice("Laptop", new DateTimeOffset(2026, 12, 31, 13, 5, 0, TimeSpan.Zero));
        var den = NewDevice("Den", null);
        Devices().Returns(new DevicesListed([laptop, den]));

        // Act
        var app = Open();

        // Assert
        var links = app.FindAll("main li a");
        links.Select(link => link.GetAttribute("href")).ShouldBe([$"/devices/{laptop.Id}", $"/devices/{den.Id}"]);
        links[0].TextContent.ShouldContain("Laptop");
        links[0].TextContent.ShouldContain("Last contact: today, 14:05");
        links[1].TextContent.ShouldContain("Den");
        links[1].TextContent.ShouldContain("Has not been in contact yet");
        app.Find("main a[href='/devices/add']").ClassName.ShouldBe("button primary");
        _context.DeviceClient.Received(1).ListDevices(_family.Id, Arg.Any<CancellationToken>());
    }

    [Test]
    public void Open_ShowsEmptyText_WhenFamilyHasNoDevices()
    {
        // Act
        var app = Open();

        // Assert
        MainText(app).ShouldContain("No devices yet.");
        app.Find("main a[href='/devices/add']").TextContent.ShouldBe("Add a device");
        app.FindAll("main li").ShouldBeEmpty();
    }

    [Test]
    public void Open_StaysOnPage_WhenParentHasNoFamily()
    {
        // Arrange
        _context.SetFamily(new NoFamilyYet());

        // Act
        var app = Open();

        // Assert
        Heading(app).ShouldBe("Devices");
        MainText(app).ShouldContain("Create a family first.");
        app.FindAll("main a[href='/family']").ShouldHaveSingleItem();
        app.FindAll("main a[href='/devices/add']").ShouldBeEmpty();
        _context.Navigation.Uri.ShouldEndWith("/devices");
        _context.DeviceClient.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public void Open_ShowsHeading_WhenFamilyIsLoading()
    {
        // Arrange
        _context
            .ParentFamily.Get(Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ParentFamilyResult>().Task);

        // Act
        var app = Open();

        // Assert
        Heading(app).ShouldBe("Devices");
        app.Find("main [role=status]").TextContent.ShouldBe("Loading");
    }

    [Test]
    public void Open_ShowsLoading_WhenDevicesAreLoading()
    {
        // Arrange
        Devices().Returns(new TaskCompletionSource<ListDevicesResult>().Task);

        // Act
        var app = Open();

        // Assert
        app.Find("main [role=status]").TextContent.ShouldBe("Loading");
        MainText(app).ShouldNotContain("No devices yet.");
    }

    [Test]
    public void Retry_ShowsDevices_WhenServiceWasUnavailable()
    {
        // Arrange
        var den = NewDevice("Den", null);
        Devices().Returns(new ServiceUnavailableError(), new DevicesListed([den]));
        var app = Open();

        // Act
        app.Find("main [role=alert] button").Click();

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        app.FindAll("main li a").ShouldHaveSingleItem().TextContent.ShouldContain("Den");
    }

    [Test]
    public void Open_ShowsNothing_WhenSessionIsLost()
    {
        // Arrange
        Devices().Returns(new SessionLostError());

        // Act
        var app = Open();

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        app.FindAll("main li").ShouldBeEmpty();
        MainText(app).ShouldNotContain("No devices yet.");
    }

    [Test]
    public void Open_ShowsText_WhenNameHoldsMarkup()
    {
        // Arrange
        Devices().Returns(new DevicesListed([NewDevice("<b>Den</b>", null)]));

        // Act
        var app = Open();

        // Assert
        MainText(app).ShouldContain("<b>Den</b>");
        app.FindAll("main b").ShouldBeEmpty();
    }

    private IRenderedComponent<App> Open() => _context.Open("/devices", new SignedIn("Anna"));

    private Task<ListDevicesResult> Devices() =>
        _context.DeviceClient.ListDevices(Arg.Any<Guid>(), Arg.Any<CancellationToken>());

    private static string Heading(IRenderedComponent<App> app) => app.Find("main h1").TextContent;

    private static string MainText(IRenderedComponent<App> app) => app.Find("main").TextContent;

    private static DeviceResponse NewDevice(string name, DateTimeOffset? lastSyncAt) =>
        new(Guid.NewGuid(), name, "windows", "Windows 11", "0.1.0", DateTimeOffset.UnixEpoch, lastSyncAt);
}
