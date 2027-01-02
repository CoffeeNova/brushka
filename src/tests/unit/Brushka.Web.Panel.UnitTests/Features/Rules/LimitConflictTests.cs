using AngleSharp.Dom;
using Brushka.Shared.Contracts.Policies;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Features.Rules;
using Bunit;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public sealed class LimitConflictTests : LimitFormTest
{
    private const string NewTag = "\"4.abc\"";
    private const string Changed =
        "The data changed in the meantime. Your input is still here: check it and save again.";

    private static readonly PolicyRead _read = new(Policy, Tag);

    [Test]
    public void Submit_KeepsInput_WhenPolicyChanged()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        var app = OpenWithInput();

        // Act
        Submit(app);

        // Assert
        AssertKeptInput(app);
        AlertText(app).ShouldBe(Changed);
        AssertCalls(policies: 2, devices: 1, saves: 1);
    }

    [Test]
    public void Submit_KeepsOtherChange_WhenSavedAfterConflict()
    {
        // Arrange
        Save().Returns(new PolicyChangedError(), new PolicySaved());
        SetPolicy(_read, NewRead(DenLimits.Limits with { Tuesday = 30 }));
        var app = OpenWithInput();
        Submit(app);

        // Act
        Submit(app);

        // Assert
        var (policy, tag) = SentPolicies()[^1];
        tag.ShouldBe(NewTag);
        policy.Devices[1].Limits.ShouldBe(new WeekdayLimits(75, 30, 60, 60, 60, null, 0));
        Context.AssertReplacedBy(LimitsAddress(Den));
    }

    [Test]
    public void Submit_ClosesForm_WhenConflictAlreadyHasInput()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        SetPolicy(_read, NewRead(DenLimits.Limits with { Monday = 75 }));
        var app = OpenWithInput();

        // Act
        Submit(app);

        // Assert
        AssertClosedAsSaved(app, saves: 1);
    }

    [Test]
    public void Retry_ClosesForm_WhenEarlierSaveWorked()
    {
        // Arrange
        Save().Returns(new ServiceUnavailableError(), new PolicyChangedError());
        SetPolicy(_read, NewRead(DenLimits.Limits with { Monday = 75 }));
        var app = OpenWithInput();
        Submit(app);

        // Act
        Press(app, TryAgain);

        // Assert
        AssertClosedAsSaved(app, saves: 2);
    }

    [Test]
    public void Retry_ReadsPolicy_WhenReadingAfterConflictFailed()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        SetPolicy(_read, new ServiceUnavailableError(), NewRead(DenLimits.Limits));
        var app = OpenWithInput();
        Submit(app);

        // Act
        Press(app, TryAgain);

        // Assert
        AssertKeptInput(app);
        AlertText(app).ShouldBe(Changed);
        AssertCalls(policies: 3, devices: 1, saves: 1);
    }

    [Test]
    public void Retry_ClaimsNoSave_WhenNoDayIsChosen()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        SetPolicy(_read, new ServiceUnavailableError(), NewRead(DenLimits.Limits));
        var app = OpenWithInput();
        Submit(app);
        ToggleDay(app, "Monday");

        // Act
        Press(app, TryAgain);

        // Assert
        AlertText(app).ShouldBe(Changed);
        SavedLimit.Take(Mia.Id).ShouldBeNull();
        Context.Navigation.Uri.ShouldEndWith(FormAddress(Den, "monday"));
    }

    [Test]
    public void Submit_ChangesNothing_WhenParentLeftWhileReadingAgain()
    {
        // Arrange
        var reading = new TaskCompletionSource<GetPolicyResult>();
        Save().Returns(new PolicyChangedError());
        Context
            .RulesClient.GetPolicy(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<GetPolicyResult>(_read), reading.Task);
        var app = OpenWithInput();
        Submit(app);
        Navigate(app, PanelContext.UnknownAddress);

        // Act
        app.InvokeAsync(() => reading.SetResult(NewRead(DenLimits.Limits with { Monday = 75 })));

        // Assert
        Context.Navigation.Uri.ShouldEndWith(PanelContext.UnknownAddress);
        SavedLimit.Take(Mia.Id).ShouldBeNull();
    }

    [Test]
    public void Submit_OffersRetry_WhenReadingAfterConflictFails()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        SetPolicy(_read, new ServiceUnavailableError());
        var app = OpenWithInput();

        // Act
        Submit(app);

        // Assert
        AssertKeptInput(app);
        AlertText(app).ShouldStartWith("Service not available");
    }

    [Test]
    public void Submit_SaysDeviceIsNotUsed_WhenConflictUnlinkedIt()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        SetPolicy(_read, new PolicyRead(Policy with { Devices = [LaptopLimits] }, NewTag));
        var app = OpenWithInput();

        // Act
        Submit(app);

        // Assert
        app.Find("main h1").TextContent.ShouldBe("The child no longer uses this device.");
    }

    [Test]
    public void Submit_ShowsMessages_WhenApiRefusesInput()
    {
        // Arrange
        Save().Returns(new InvalidInputError(["Too long.", "Wrong device."]));
        var app = OpenWithInput();

        // Act
        Submit(app);

        // Assert
        app.FindAll("main [role=alert] p").Select(text => text.TextContent).ShouldBe(["Too long.", "Wrong device."]);
        AssertKeptInput(app);
    }

    [Test]
    public void Submit_SaysProfileIsGone_WhenSaveFindsNoChild()
    {
        // Arrange
        Save().Returns(new ChildNotFoundError());
        var app = OpenWithInput();

        // Act
        Submit(app);

        // Assert
        AssertProfileIsGone(app, reports: 1);
    }

    [Test]
    public void Submit_SaysProfileIsGone_WhenReadingAfterConflictFindsNoChild()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        SetPolicy(_read, new ChildNotFoundError());
        var app = OpenWithInput();

        // Act
        Submit(app);

        // Assert
        AssertProfileIsGone(app, reports: 1);
    }

    [Test]
    public void Submit_ShowsNoMessage_WhenSessionIsLost()
    {
        // Arrange
        Save().Returns(new SessionLostError());
        var app = OpenWithInput();

        // Act
        Submit(app);

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        Context.Navigation.Uri.ShouldEndWith(FormAddress(Den, "monday"));
    }

    [Test]
    public void Retry_SendsCurrentInput_WhenTimeWasEdited()
    {
        // Arrange
        Save().Returns(new ServiceUnavailableError(), new PolicySaved());
        var app = OpenWithInput();
        Submit(app);
        TypeTime(app, "2", "0");

        // Act
        Press(app, TryAgain);

        // Assert
        SentPolicies().Count.ShouldBe(2);
        SentPolicies()[^1].Policy.Devices[1].Limits.Monday.ShouldBe(120);
    }

    [Test]
    public void Submit_ClearsOldMessage_WhenSentAgain()
    {
        // Arrange
        Save()
            .Returns(
                Task.FromResult<SavePolicyResult>(new ServiceUnavailableError()),
                new TaskCompletionSource<SavePolicyResult>().Task
            );
        var app = OpenWithInput();
        Submit(app);

        // Act
        Submit(app);

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Submit_FocusesSave_WhenSaveFails()
    {
        // Arrange
        Save().Returns(new ServiceUnavailableError());
        var app = OpenForm("monday");
        var save = SaveButton(app);
        TypeTime(app, "1", "15");

        // Act
        Submit(app);

        // Assert
        Context.AssertFocused(save, calls: 2);
    }

    [Test]
    public void Submit_FocusesSave_WhenPolicyChanged()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        var app = OpenForm("monday");
        var save = SaveButton(app);
        TypeTime(app, "1", "15");

        // Act
        Submit(app);

        // Assert
        Context.AssertFocused(save, calls: 2);
    }

    [Test]
    public void Retry_FocusesSave_WhenPolicyIsReadAgain()
    {
        // Arrange
        Save().Returns(new PolicyChangedError());
        SetPolicy(_read, new ServiceUnavailableError(), NewRead(DenLimits.Limits));
        var app = OpenForm("monday");
        var save = SaveButton(app);
        TypeTime(app, "1", "15");
        Submit(app);

        // Act
        Press(app, TryAgain);

        // Assert
        Context.AssertFocused(save, calls: 3);
    }

    [Test]
    public void Retry_FocusesSave_WhenInputIsRefused()
    {
        // Arrange
        Save().Returns(new ServiceUnavailableError());
        var app = OpenForm("monday");
        var save = SaveButton(app);
        TypeTime(app, "1", "15");
        Submit(app);
        ToggleDay(app, "Monday");

        // Act
        Press(app, TryAgain);

        // Assert
        Context.AssertFocused(save, calls: 3);
    }

    // A copy, taken right after opening: bUnit leaves the element reference out of the markup after another render.
    private static IElement SaveButton(IRenderedComponent<App> app) =>
        (IElement)app.Find("main button[type=submit]").Clone();

    private IRenderedComponent<App> OpenWithInput()
    {
        var app = OpenForm("monday");
        TypeTime(app, "1", "15");
        return app;
    }

    private static PolicyRead NewRead(WeekdayLimits den) =>
        new(Policy with { Devices = [LaptopLimits, DenLimits with { Limits = den }] }, NewTag);

    private static void AssertKeptInput(IRenderedComponent<App> app)
    {
        ChosenDays(app).ShouldBe(["Monday"]);
        AssertTime(app, "1", "15");
    }

    private void AssertClosedAsSaved(IRenderedComponent<App> app, int saves)
    {
        Context.AssertReplacedBy(LimitsAddress(Den));
        MainText(app).ShouldContain(SavedMessage);
        SentPolicies().Count.ShouldBe(saves);
    }
}
