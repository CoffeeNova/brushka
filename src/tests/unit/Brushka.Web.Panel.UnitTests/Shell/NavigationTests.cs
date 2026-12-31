using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Shell;

[SetUICulture("en")]
public sealed class NavigationTests
{
    private PanelContext _context;

    [SetUp]
    public void CreateContext() => _context = new PanelContext();

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void Render_LinksSections_WhenParentIsSignedIn()
    {
        // Act
        var app = _context.Open("/family", new SignedIn("Anna"));

        // Assert
        app.FindAll("nav a").Select(link => link.GetAttribute("href")).ShouldBe(["/family", "/devices", "/rules"]);
    }

    [TestCase("/devices/abc", "Devices")]
    [TestCase("/devices/add", "Devices")]
    [TestCase("/family/children/new", "Family")]
    public void Render_MarksOnlyCurrentSection_WhenAddressIsBelowIt(string address, string section)
    {
        // Arrange
        _context.SetFamily(new FamilyResponse(Guid.NewGuid(), "Smith", "Europe/Berlin", [], []));

        // Act
        var app = _context.Open(address, new SignedIn("Anna"));

        // Assert
        var current = app.FindAll("nav a[aria-current=page]").ShouldHaveSingleItem();
        current.TextContent.Trim().ShouldBe(section);
    }

    [Test]
    public void Open_ReplacesHistoryEntry_WhenStartIsOpened()
    {
        // Act
        _context.Open("/", new SignedIn("Anna"));

        // Assert
        _context.AssertReplacedBy("/family");
    }

    [Test]
    public void Open_ShowsNotFound_WhenAddressIsUnknown()
    {
        // Act
        var app = _context.Open("/nope", new SignedIn("Anna"));

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Page not found");
        app.Find("main a").GetAttribute("href").ShouldBe("/");
    }

    [TestCase("/family", "Create your family")]
    [TestCase("/devices", "Devices")]
    [TestCase("/rules", "Rules")]
    public void Open_ShowsScreen_WhenAddressIsASection(string address, string heading)
    {
        // Act
        var app = _context.Open(address, new SignedIn("Anna"));

        // Assert
        app.Find("main h1").TextContent.ShouldBe(heading);
    }
}
