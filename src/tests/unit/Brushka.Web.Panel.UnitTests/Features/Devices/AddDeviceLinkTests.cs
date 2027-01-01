using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Session;
using Bunit;
using static Brushka.Web.Panel.UnitTests.Features.Devices.DevicePages;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class AddDeviceLinkTests : AddDeviceTest
{
    private const string Link = "/devices/add?code=bcdf-ghjk";

    [Test]
    public void Open_FillsCode_WhenLinkHasOne()
    {
        // Act
        var app = Open(Link);

        // Assert
        AssertCodeStep(app, Code);
        app.FindAll("main li").ShouldBeEmpty();
        app.Find("main label").TextContent.ShouldBe("Code from the computer's screen");
        AssertCalls(previews: 0, confirmations: 0);
        Context.AssertReplacedBy(Address);
    }

    [TestCase("/devices/add?code=BCDF")]
    [TestCase("/devices/add?code=")]
    public void Open_IgnoresCode_WhenItIsMalformed(string link)
    {
        // Act
        var app = Open(link);

        // Assert
        AssertCodeStep(app, string.Empty);
        app.FindAll("main li").Count.ShouldBe(3);
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        Context.AssertReplacedBy(Address);
    }

    [Test]
    public void SubmitCode_ShowsCheck_WhenCodeCameFromLink()
    {
        // Arrange
        var app = Open(Link);

        // Act
        app.Find("main form").Submit();

        // Assert
        Heading(app).ShouldBe("Is this device in front of you?");
        MainText(app).ShouldContain("Never confirm a code that someone sent you");
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void Refuse_EmptiesCode_WhenCodeCameFromLink()
    {
        // Arrange
        var app = Open(Link);
        app.Find("main form").Submit();

        // Act
        Press(app, No);

        // Assert
        AssertCodeStep(app, string.Empty);
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void AddAnother_ShowsInstructions_WhenFirstCodeCameFromLink()
    {
        // Arrange
        var app = Open(Link);
        app.Find("main form").Submit();
        Press(app, Yes);
        SubmitName(app, "Den");

        // Act
        Press(app, AddAnother);

        // Assert
        AssertCodeStep(app, string.Empty);
        app.FindAll("main li").Count.ShouldBe(3);
    }

    [Test]
    public void Retry_KeepsCode_WhenFamilyWasUnavailable()
    {
        // Arrange
        Context.SetFamily(new ServiceUnavailableError(), Family);
        var app = Open(Link);

        // Act
        Press(app, "Try again");

        // Assert
        AssertCodeStep(app, Code);
    }

    [Test]
    public void Open_OpensFamily_WhenParentWithLinkHasNoFamily()
    {
        // Arrange
        Context.SetFamily(new NoFamilyYet());

        // Act
        Open(Link);

        // Assert
        Context.AssertReplacedBy("/family");
    }

    [Test]
    public void Open_KeepsLink_WhenParentIsSignedOut()
    {
        // Act
        var app = Context.Open(Link, new SignedOut());

        // Assert
        Heading(app).ShouldBe("Welcome to Brushka");
        Context.Navigation.Uri.ShouldEndWith(Link);
    }
}
