using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Devices;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class AddDeviceScreenTests : AddDeviceTest
{
    [Test]
    public void Open_ShowsInstructions_WhenOpenedFromThePanel()
    {
        // Act
        var app = Open();

        // Assert
        AssertCodeStep(app, string.Empty);
        MainText(app).ShouldContain("1. Install Brushka");
        MainText(app).ShouldContain("The download link will appear here soon.");
        app.Find("main label").TextContent.ShouldBe("2. Enter the code from the computer's screen");
        app.FindAll("main a[href='/devices']").ShouldHaveSingleItem();
    }

    [Test]
    public void Open_ShowsTwoInstallSteps_WhenCodeStepIsOpen()
    {
        // Act
        var app = Open();

        // Assert
        app.FindAll("main li")
            .Select(step => step.TextContent)
            .ShouldBe(["Turn on your child's Windows 11 computer.", "Download and install Brushka."]);
    }

    [Test]
    public void Open_TurnsOffTextHelp_WhenCodeIsTyped()
    {
        // Act
        var input = Open().Find("main input");

        // Assert
        input.GetAttribute("autocapitalize").ShouldBe("characters");
        input.GetAttribute("autocomplete").ShouldBe("off");
        input.GetAttribute("autocorrect").ShouldBe("off");
        input.GetAttribute("spellcheck").ShouldBe("false");
    }

    [Test]
    public void Open_ShowsLoading_WhenFamilyIsNotLoaded()
    {
        // Arrange
        Context
            .ParentFamily.Get(Arg.Any<CancellationToken>())
            .Returns(new TaskCompletionSource<ParentFamilyResult>().Task);

        // Act
        var app = Open();

        // Assert
        app.Find("main [role=status]").TextContent.ShouldBe("Loading");
    }

    [Test]
    public void Open_OpensFamily_WhenParentHasNoFamily()
    {
        // Arrange
        Context.SetFamily(new NoFamilyYet());

        // Act
        Open();

        // Assert
        Context.AssertReplacedBy("/family");
    }

    [Test]
    public void Open_ShowsNothing_WhenSessionIsLost()
    {
        // Arrange
        Context.SetFamily(new SessionLostError());

        // Act
        var app = Open();

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        app.FindAll("main form").ShouldBeEmpty();
    }

    [Test]
    public void SubmitCode_ShowsCheck_WhenCodeIsValid()
    {
        // Arrange
        var app = Open();

        // Act
        SubmitCode(app, " bcdf ghjk ");

        // Assert
        Context.DeviceClient.Received(1).PreviewPairing(Family.Id, Code, Arg.Any<CancellationToken>());
        AssertCalls(previews: 1, confirmations: 0);
        Heading(app).ShouldBe("Is this device in front of you?");
        string[] texts = [Code, "14:32", "3 min ago", "Windows 11 (26300)", "0.1.0", "We cannot verify this."];
        foreach (var text in texts)
            MainText(app).ShouldContain(text);
        MainText(app).ShouldContain("Never confirm a code that someone sent you");
    }

    [TestCase("")]
    [TestCase("BCDF-GHJ")]
    [TestCase("\u0412\u0421DF-GHJK", Description = "Cyrillic letters that look like B and C")]
    public void SubmitCode_SendsNothing_WhenCodeIsMalformed(string code)
    {
        // Arrange
        var app = Open();

        // Act
        SubmitCode(app, code);

        // Assert
        var problem = app.Find("main [role=alert]");
        problem.TextContent.ShouldBe("The code has 8 Latin letters, for example BCDF-GHJK.");
        app.Find("main input").GetAttribute("aria-invalid").ShouldBe("true");
        app.Find("main input").GetAttribute("aria-describedby").ShouldBe(problem.Id);
        AssertCalls(previews: 0, confirmations: 0);
    }

    [Test]
    public void ChangeCode_RemovesProblem_WhenCodeWasMalformed()
    {
        // Arrange
        var app = Open();
        SubmitCode(app, "BCDF");

        // Act
        app.Find("main input").Input("BCDFG");

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [TestCase(-30, "Pairing started at 14:34 (just now).")]
    [TestCase(-60, "Pairing started at 14:34 (1 min ago).")]
    [TestCase(120, "Pairing started at 14:37.", Description = "the clock of the phone is behind")]
    [TestCase(-1200, "Pairing started at 14:15 (20 min ago).")]
    [TestCase(-7200, "Pairing started at 12:35.", Description = "the clock of the phone is ahead")]
    public void Check_ShowsAge_WhenClockDiffers(int seconds, string expected)
    {
        // Arrange
        Preview().Returns(NewPreview(Context.Clock.GetUtcNow().AddSeconds(seconds)));

        // Act
        var app = OpenCheck();

        // Assert
        MainText(app).ShouldContain(expected);
    }

    [Test]
    public void Refuse_EmptiesCode_WhenDeviceIsNotTheirs()
    {
        // Arrange
        var app = OpenCheck();

        // Act
        Press(app, No);

        // Assert
        AssertCodeStep(app, string.Empty);
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void Confirm_AsksForName_WhenCodeMatches()
    {
        // Arrange
        var app = OpenCheck();

        // Act
        Press(app, Yes);

        // Assert
        Heading(app).ShouldBe("Name the device");
        MainText(app).ShouldContain("\"Potato PC\"");
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void SubmitName_ShowsDevice_WhenApiAccepts()
    {
        // Arrange
        Confirm().Returns(NewDevice("Stored"));
        var app = OpenName();

        // Act
        SubmitName(app, " Den ");

        // Assert
        Context.DeviceClient.Received(1).ConfirmPairing(Family.Id, Code, "Den", Arg.Any<CancellationToken>());
        AssertCalls(previews: 1, confirmations: 1);
        Heading(app).ShouldBe("Done! The device \"Stored\" is connected.");
        MainText(app).ShouldContain("Its time is not limited yet.");
        MainText(app).ShouldContain("You will soon be able to choose the child here.");
        app.Find("main a[href='/devices']").TextContent.ShouldBe("Go to devices");
    }

    [TestCase("", "Enter a name.")]
    [TestCase(
        "aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa",
        "Use at most 60 characters.",
        Description = "61 letters"
    )]
    [TestCase("a\u200Bb", "The name has characters that cannot be used. Type it again by hand.")]
    public void SubmitName_SendsNothing_WhenNameIsRefused(string name, string message)
    {
        // Arrange
        var app = OpenName();

        // Act
        SubmitName(app, name);

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldBe(message);
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void SubmitCode_SendsOnce_WhenPressedTwice()
    {
        // Arrange
        Preview().Returns(new TaskCompletionSource<PreviewPairingResult>().Task);
        var app = OpenCheck();

        // Act
        app.Find("main form").Submit();

        // Assert
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeTrue();
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void SubmitName_SendsOnce_WhenPressedTwice()
    {
        // Arrange
        Confirm().Returns(new TaskCompletionSource<ConfirmPairingResult>().Task);
        var app = OpenConfirmed();

        // Act
        app.Find("main form").Submit();

        // Assert
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeTrue();
        AssertCalls(previews: 1, confirmations: 1);
    }

    [Test]
    public void Check_ShowsText_WhenVersionHoldsMarkup()
    {
        // Arrange
        Preview().Returns(NewPreview(StartedAt) with { OsVersion = "<i>x</i>" });

        // Act
        var app = OpenCheck();

        // Assert
        MainText(app).ShouldContain("<i>x</i>");
        app.FindAll("main i").ShouldBeEmpty();
    }

    [Test]
    public void SubmitName_ShowsText_WhenNameHoldsMarkup()
    {
        // Arrange
        Confirm().Returns(NewDevice("<b>Den</b>"));

        // Act
        var app = OpenConfirmed();

        // Assert
        Heading(app).ShouldContain("<b>Den</b>");
        app.FindAll("main b").ShouldBeEmpty();
    }

    [Test]
    public void AddAnother_StartsAgain_WhenPressed()
    {
        // Arrange
        var app = OpenConfirmed();

        // Act
        Press(app, AddAnother);

        // Assert
        AssertCodeStep(app, string.Empty);
        app.FindAll("main li").Count.ShouldBe(2);
    }

    [Test]
    public void AddAnother_AsksForNewName_WhenOneDeviceWasNamed()
    {
        // Arrange
        var app = OpenConfirmed();
        Press(app, AddAnother);
        SubmitCode(app, OtherCode);

        // Act
        Press(app, Yes);

        // Assert
        app.Find("main input").GetAttribute("value").ShouldBeEmpty();
    }

    [Test]
    public void Devices_LinksToAddDevice_WhenOpened()
    {
        // Act
        var app = Open("/devices");

        // Assert
        var link = app.Find("main a[href='/devices/add']");
        link.TextContent.ShouldBe("Add a device");
        link.ClassList.ShouldBe(["button", "primary"], ignoreOrder: true);
        MainText(app).ShouldContain("The list of your devices will appear here soon.");
    }
}
