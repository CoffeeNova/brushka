using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Bunit;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public sealed class RulesScreenTests : RulesTest
{
    [Test]
    public void Open_ListsChildrenInOrder_WhenFamilyHasSeveral()
    {
        // Arrange
        var bold = new FamilyChildResponse(Guid.NewGuid(), "<b>Max</b>");
        Context.SetFamily(Family with { Children = [Mia, bold, Adam] });

        // Act
        var app = Open("/rules");

        // Assert
        var links = app.FindAll("main li a");
        links.Select(link => link.TextContent.Trim()).ShouldBe(["Mia", "<b>Max</b>", "Adam"]);
        links
            .Select(link => link.GetAttribute("href"))
            .ShouldBe([$"/rules/children/{Mia.Id}", $"/rules/children/{bold.Id}", $"/rules/children/{Adam.Id}"]);
        app.FindAll("main b").ShouldBeEmpty();
    }

    [Test]
    public void Open_OpensChild_WhenItIsTheOnlyOne()
    {
        // Arrange
        Context.SetFamily(Family with { Children = [Mia] });

        // Act
        Open("/rules");

        // Assert
        Context.AssertReplacedBy($"/rules/children/{Mia.Id}");
    }

    [Test]
    public void Open_AsksForChild_WhenThereIsNone()
    {
        // Arrange
        Context.SetFamily(Family with { Children = [] });

        // Act
        var app = Open("/rules");

        // Assert
        AssertLeadsToFamily(app, "Add a child first.");
    }

    [Test]
    public void Open_StaysOnPage_WhenParentHasNoFamily()
    {
        // Arrange
        Context.SetFamily(new NoFamilyYet());

        // Act
        var app = Open("/rules");

        // Assert
        AssertLeadsToFamily(app, "Create a family first.");
    }

    [Test]
    public void Open_ShowsHeading_WhenFamilyIsLoading()
    {
        // Arrange
        var pending = new TaskCompletionSource<ParentFamilyResult>();
        Context.ParentFamily.Get(Arg.Any<CancellationToken>()).Returns(pending.Task);

        // Act
        var app = Open("/rules");

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Rules");
        app.Find("main [role=status]").TextContent.ShouldBe("Loading");
    }

    [Test]
    public void Retry_ShowsChildren_WhenServiceWasUnavailable()
    {
        // Arrange
        Context.SetFamily(new ServiceUnavailableError(), Family);
        var app = Open("/rules");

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
        Context.SetFamily(new SessionLostError());

        // Act
        var app = Open("/rules");

        // Assert
        MainText(app).Trim().ShouldBe("Rules");
    }

    private void AssertLeadsToFamily(IRenderedComponent<App> app, string text)
    {
        MainText(app).ShouldContain(text);
        app.FindAll("main a[href='/family']").ShouldHaveSingleItem();
        Context.Navigation.Uri.ShouldEndWith("/rules");
    }
}
