using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Session;
using Bunit;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

[SetUICulture("en")]
public sealed class RulesScreenTests
{
    private static readonly FamilyChildResponse _mia = new(Guid.NewGuid(), "Mia");
    private static readonly FamilyChildResponse _adam = new(Guid.NewGuid(), "Adam");
    private static readonly FamilyResponse _family = new(Guid.NewGuid(), "Smith", "Europe/Berlin", [], [_mia, _adam]);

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
    public void Open_ListsChildrenInOrder_WhenFamilyHasSeveral()
    {
        // Arrange
        var bold = new FamilyChildResponse(Guid.NewGuid(), "<b>Max</b>");
        _context.SetFamily(_family with { Children = [_mia, bold, _adam] });

        // Act
        var app = Open();

        // Assert
        var links = app.FindAll("main li a");
        links.Select(link => link.TextContent.Trim()).ShouldBe(["Mia", "<b>Max</b>", "Adam"]);
        links
            .Select(link => link.GetAttribute("href"))
            .ShouldBe([$"/rules/children/{_mia.Id}", $"/rules/children/{bold.Id}", $"/rules/children/{_adam.Id}"]);
        app.FindAll("main b").ShouldBeEmpty();
    }

    [Test]
    public void Open_OpensChild_WhenItIsTheOnlyOne()
    {
        // Arrange
        _context.SetFamily(_family with { Children = [_mia] });

        // Act
        Open();

        // Assert
        _context.AssertReplacedBy($"/rules/children/{_mia.Id}");
    }

    [Test]
    public void Open_AsksForChild_WhenThereIsNone()
    {
        // Arrange
        _context.SetFamily(_family with { Children = [] });

        // Act
        var app = Open();

        // Assert
        AssertLeadsToFamily(app, "Add a child first.");
    }

    [Test]
    public void Open_StaysOnPage_WhenParentHasNoFamily()
    {
        // Arrange
        _context.SetFamily(new NoFamilyYet());

        // Act
        var app = Open();

        // Assert
        AssertLeadsToFamily(app, "Create a family first.");
    }

    [Test]
    public void Open_ShowsHeading_WhenFamilyIsLoading()
    {
        // Arrange
        var pending = new TaskCompletionSource<ParentFamilyResult>();
        _context.ParentFamily.Get(Arg.Any<CancellationToken>()).Returns(pending.Task);

        // Act
        var app = Open();

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Rules");
        app.Find("main [role=status]").TextContent.ShouldBe("Loading");
    }

    [Test]
    public void Retry_ShowsChildren_WhenServiceWasUnavailable()
    {
        // Arrange
        _context.SetFamily(new ServiceUnavailableError(), _family);
        var app = Open();

        // Act
        Press(app, "Try again");

        // Assert
        app.FindAll("main li a").Count.ShouldBe(2);
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Open_ShowsNothing_WhenSessionIsLost()
    {
        // Arrange
        _context.SetFamily(new SessionLostError());

        // Act
        var app = Open();

        // Assert
        MainText(app).Trim().ShouldBe("Rules");
    }

    private IRenderedComponent<App> Open() => _context.Open("/rules", new SignedIn("Anna"));

    private void AssertLeadsToFamily(IRenderedComponent<App> app, string text)
    {
        MainText(app).ShouldContain(text);
        app.FindAll("main a[href='/family']").ShouldHaveSingleItem();
        _context.Navigation.Uri.ShouldEndWith("/rules");
    }
}
