using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Shell;

[SetUICulture("en")]
public sealed class PanelFrameTests
{
    private PanelContext _context;

    [SetUp]
    public void CreateContext() => _context = new PanelContext();

    [TearDown]
    public async Task DisposeContext() => await _context.DisposeAsync();

    [Test]
    public void Render_ShowsNameAsText_WhenItContainsMarkup()
    {
        // Act
        var app = _context.Open("/family", new SignedIn("<b>Anna</b>"));

        // Assert
        app.Find(".parent-name").TextContent.ShouldBe("<b>Anna</b>");
        app.FindAll("b").ShouldBeEmpty();
    }

    [Test]
    public void Render_ShowsNoNameElement_WhenNameIsMissing()
    {
        // Act
        var app = _context.Open("/family", new SignedIn(null));

        // Assert
        app.FindAll(".parent-name").ShouldBeEmpty();
    }

    [Test]
    public void Render_PostsPlainForm_WhenParentSignsOut()
    {
        // Act
        var app = _context.Open("/family", new SignedIn("Anna"));

        // Assert
        var form = app.Find("form");
        form.GetAttribute("method").ShouldBe("post");
        form.GetAttribute("action").ShouldBe("/auth/logout");
        form.QuerySelectorAll("input").ShouldBeEmpty();
        form.QuerySelectorAll("button[type=submit]").ShouldHaveSingleItem().TextContent.ShouldBe("Sign out");
        form.Attributes.ShouldNotContain(attribute => attribute.Name.Contains("onsubmit"));
    }

    [Test]
    public void Render_LinksSourceWithoutReferrer_WhenFooterIsShown()
    {
        // Act
        var app = _context.Open("/", new SignedOut());

        // Assert
        var link = app.Find("footer a");
        link.GetAttribute("href").ShouldNotBeNull().ShouldStartWith("https://github.com/CoffeeNova/brushka");
        link.GetAttribute("rel").ShouldBe("noreferrer");
    }
}
