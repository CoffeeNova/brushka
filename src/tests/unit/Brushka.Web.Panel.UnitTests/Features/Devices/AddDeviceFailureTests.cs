using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Devices;
using Bunit;
using static Brushka.Web.Panel.UnitTests.Features.Devices.TestDevices;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class AddDeviceFailureTests : AddDeviceTest
{
    private const string TryAgain = "Try again";
    private const string Unavailable = "Service not available";
    private const string Attempts = "Attempts left";
    private const string Wait = "Too many attempts. Wait a few minutes and try again.";
    private const string ConfirmEmail = "Confirm your email address, then sign out and sign in again.";

    [Test]
    public void Open_ShowsRetry_WhenFamilyIsUnavailable()
    {
        // Arrange
        Context.SetFamily(new ServiceUnavailableError(), Family);
        var app = Open();

        // Act
        Press(app, TryAgain);

        // Assert
        AssertCodeStep(app, string.Empty);
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void SubmitCode_ShowsProblem_WhenApiRefusesCode()
    {
        // Arrange
        Preview().Returns(new CodeRefusedError());

        // Act
        var app = OpenCheck();

        // Assert
        AssertRefusedCode(app);
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void SubmitCode_ShowsProblem_WhenThereWereTooManyAttempts()
    {
        // Arrange
        Preview().Returns(new TooManyRequestsError());

        // Act
        var app = OpenCheck();

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldBe(Wait);
        AssertCodeStep(app, Code);
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void SubmitCode_KeepsCode_WhenServiceIsUnavailable()
    {
        // Arrange
        Preview().Returns(new ServiceUnavailableError());

        // Act
        var app = OpenCheck();

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldContain(Unavailable);
        AssertCodeStep(app, Code);
        AssertCalls(previews: 1, confirmations: 0);
    }

    [Test]
    public void RetryCode_SendsPreviewOnce_WhenServiceWasUnavailable()
    {
        // Arrange
        Preview().Returns(new ServiceUnavailableError(), NewPreview(StartedAt));
        var app = OpenCheck();

        // Act
        Press(app, TryAgain);

        // Assert
        Heading(app).ShouldBe("Is this device in front of you?");
        AssertCalls(previews: 2, confirmations: 0);
    }

    [Test]
    public void SubmitCode_ShowsNoMessage_WhenSessionIsLost()
    {
        // Arrange
        Preview().Returns(new SessionLostError());

        // Act
        var app = OpenCheck();

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void SubmitName_ShowsNoMessage_WhenSessionIsLost()
    {
        // Arrange
        Confirm().Returns(new SessionLostError());

        // Act
        var app = OpenConfirmed();

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void SubmitCode_OpensFamily_WhenFamilyIsGone()
    {
        // Arrange
        Context.SetFamily(Family, new NoFamilyYet());
        Preview().Returns(new FamilyNotFoundError());

        // Act
        OpenCheck();

        // Assert
        Context.ParentFamily.Received(1).ReportChange();
        Context.AssertReplacedBy("/family");
    }

    [Test]
    public void SubmitName_OpensFamily_WhenFamilyIsGone()
    {
        // Arrange
        Context.SetFamily(Family, new NoFamilyYet());
        Confirm().Returns(new FamilyNotFoundError());

        // Act
        OpenConfirmed();

        // Assert
        Context.ParentFamily.Received(1).ReportChange();
        Context.AssertReplacedBy("/family");
    }

    [Test]
    public void SubmitCode_ShowsUnavailable_WhenFamilyIsNotFoundButStillThere()
    {
        // Arrange
        Preview().Returns(new FamilyNotFoundError());

        // Act
        var app = OpenCheck();

        // Assert
        Context.ParentFamily.Received(1).ReportChange();
        app.Find("main [role=alert]").TextContent.ShouldContain(Unavailable);
        AssertCodeStep(app, Code);
    }

    [Test]
    public void SubmitName_ShowsUnfinished_WhenFamilyIsNotFoundButStillThere()
    {
        // Arrange
        Confirm().Returns(new FamilyNotFoundError());

        // Act
        var app = OpenConfirmed();

        // Assert
        Context.ParentFamily.Received(1).ReportChange();
        Heading(app).ShouldBe("Connecting \"Den\"");
        app.Find("main [role=alert]").TextContent.ShouldContain(Unavailable);
    }

    [Test]
    public void Reload_BringsStepBack_WhenFamilyWasUnavailable()
    {
        // Arrange
        Context.SetFamily(Family, new ServiceUnavailableError(), Family);
        Confirm().Returns(new FamilyNotFoundError());
        var app = OpenConfirmed();

        // Act
        Press(app, TryAgain);

        // Assert
        Heading(app).ShouldBe("Connecting \"Den\"");
    }

    [Test]
    public void Retry_SendsSameInput_WhenFamilyWasUnavailable()
    {
        // Arrange
        Context.SetFamily(Family, new ServiceUnavailableError(), Family);
        Confirm().Returns(new FamilyNotFoundError(), NewDevice("Den"));
        var app = OpenConfirmed();
        Press(app, TryAgain);

        // Act
        Press(app, TryAgain);

        // Assert
        Context.DeviceClient.Received(2).ConfirmPairing(Family.Id, Code, "Den", Arg.Any<CancellationToken>());
        Heading(app).ShouldContain("Done!");
    }

    [Test]
    public void RetryCode_SendsNewFamily_WhenParentHasAnotherOne()
    {
        // Arrange
        var other = new FamilyResponse(Guid.NewGuid(), "Jones", "Europe/Berlin", [], []);
        Context.SetFamily(Family, other);
        Preview().Returns(new FamilyNotFoundError(), NewPreview(StartedAt));
        var app = OpenCheck();

        // Act
        Press(app, TryAgain);

        // Assert
        Context.DeviceClient.Received(1).PreviewPairing(other.Id, Code, Arg.Any<CancellationToken>());
    }

    [Test]
    public void SubmitName_ShowsCodeStep_WhenCodeIsRefused()
    {
        // Arrange
        Confirm().Returns(new CodeRefusedError());

        // Act
        var app = OpenConfirmed();

        // Assert
        AssertRefusedCode(app);
    }

    [Test]
    public void SubmitName_KeepsField_WhenApiRefusesName()
    {
        // Arrange
        Confirm().Returns(new NameRefusedError(["Bad name."]));

        // Act
        var app = OpenConfirmed();

        // Assert
        app.Find("main [role=alert]").TextContent.Trim().ShouldBe("Bad name.");
        app.Find("main input").GetAttribute("value").ShouldBe("Den");
    }

    [Test]
    public void SubmitName_SendsNewName_WhenApiRefusedTheFirst()
    {
        // Arrange
        Confirm().Returns(new NameRefusedError(["Bad name."]), NewDevice("Max"));
        var app = OpenConfirmed();

        // Act
        SubmitName(app, "Max");

        // Assert
        Context.DeviceClient.Received(1).ConfirmPairing(Family.Id, Code, "Max", Arg.Any<CancellationToken>());
        Heading(app).ShouldContain("Max");
    }

    [Test]
    public void SubmitName_ShowsAttempts_WhenPairingIsUnfinished()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(2));

        // Act
        var app = OpenConfirmed();

        // Assert
        Heading(app).ShouldBe("Connecting \"Den\"");
        MainText(app).ShouldContain("The connection could not be finished.");
        MainText(app).ShouldContain("Attempts left: 2.");
        app.FindAll("main input").ShouldBeEmpty();
        AssertCalls(previews: 1, confirmations: 1);
    }

    [Test]
    public void SubmitName_ShowsNoNumber_WhenServiceIsUnavailable()
    {
        // Arrange
        Confirm().Returns(new ServiceUnavailableError());

        // Act
        var app = OpenConfirmed();

        // Assert
        Heading(app).ShouldBe("Connecting \"Den\"");
        MainText(app).ShouldContain(Unavailable);
        MainText(app).ShouldNotContain(Attempts);
        app.FindAll("main input").ShouldBeEmpty();
        AssertCalls(previews: 1, confirmations: 1);
    }

    [Test]
    public void SubmitName_KeepsNameField_WhenFirstConfirmationIsLimited()
    {
        // Arrange
        Confirm().Returns(new TooManyRequestsError());

        // Act
        var app = OpenConfirmed();

        // Assert
        app.Find("main [role=alert]").TextContent.Trim().ShouldBe(Wait);
        app.Find("main input").GetAttribute("value").ShouldBe("Den");
        AssertCalls(previews: 1, confirmations: 1);
    }

    [Test]
    public void Retry_AsksToWait_WhenRetryIsLimited()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(2), new TooManyRequestsError());
        var app = OpenConfirmed();

        // Act
        Press(app, TryAgain);

        // Assert
        MainText(app).ShouldContain(Wait);
        app.FindAll("main input").ShouldBeEmpty();
        Button(app, TryAgain).HasAttribute("disabled").ShouldBeFalse();
    }

    [Test]
    public void SubmitCode_AsksToConfirmEmail_WhenEmailIsUnconfirmed()
    {
        // Arrange
        Preview().Returns(new EmailNotConfirmedError());

        // Act
        var app = OpenCheck();

        // Assert
        app.Find("main [role=alert]").TextContent.Trim().ShouldBe(ConfirmEmail);
        app.Find("main input").HasAttribute("aria-invalid").ShouldBeFalse();
        AssertCodeStep(app, Code);
    }

    [Test]
    public void SubmitName_AsksToConfirmEmail_WhenEmailIsUnconfirmed()
    {
        // Arrange
        Confirm().Returns(new EmailNotConfirmedError());

        // Act
        var app = OpenConfirmed();

        // Assert
        app.Find("main [role=alert]").TextContent.Trim().ShouldBe(ConfirmEmail);
        app.Find("main input").GetAttribute("value").ShouldBe("Den");
    }

    [Test]
    public void Retry_SendsSameInput_WhenPressed()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(2), NewDevice("Den"));
        var app = OpenConfirmed();

        // Act
        Press(app, TryAgain);

        // Assert
        Context.DeviceClient.Received(2).ConfirmPairing(Family.Id, Code, "Den", Arg.Any<CancellationToken>());
        Heading(app).ShouldBe("Done! The device \"Den\" is connected.");
    }

    [Test]
    public void Retry_CannotBePressedAgain_WhenRequestRuns()
    {
        // Arrange
        var pending = new TaskCompletionSource<ConfirmPairingResult>().Task;
        Confirm().Returns(Task.FromResult<ConfirmPairingResult>(new PairingUnfinishedError(2)), pending);
        var app = OpenConfirmed();

        // Act
        Press(app, TryAgain);

        // Assert
        app.FindAll("main button").ShouldHaveSingleItem().HasAttribute("disabled").ShouldBeTrue();
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        AssertCalls(previews: 1, confirmations: 2);
    }

    [Test]
    public void SubmitName_AsksForNewCode_WhenNoAttemptIsLeft()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(0));

        // Act
        var app = OpenConfirmed();

        // Assert
        Heading(app).ShouldBe("This code can no longer be used.");
        MainText(app).ShouldContain("The device will soon show a new one.");
        app.FindAll("main button").ShouldHaveSingleItem().TextContent.Trim().ShouldBe("Enter the new code");
    }

    [Test]
    public void EnterNewCode_EmptiesCode_WhenNoAttemptIsLeft()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(0));
        var app = OpenConfirmed();

        // Act
        Press(app, "Enter the new code");

        // Assert
        AssertCodeStep(app, string.Empty);
    }

    [Test]
    public void SubmitCode_RemovesLastMessage_WhenCodeIsMalformedNow()
    {
        // Arrange
        Preview().Returns(new ServiceUnavailableError());
        var app = OpenCheck();

        // Act
        SubmitCode(app, "BCDF");

        // Assert
        app.FindAll("main [role=alert]").ShouldHaveSingleItem();
        MainText(app).ShouldNotContain(Unavailable);
    }

    private static void AssertRefusedCode(IRenderedComponent<App> app)
    {
        var problem = app.FindAll("main [role=alert]").ShouldHaveSingleItem();
        problem.TextContent.ShouldBe(
            "The code does not work. Check that the device still shows the same code: it changes every 10 minutes."
        );
        AssertCodeStep(app, Code);
    }
}
