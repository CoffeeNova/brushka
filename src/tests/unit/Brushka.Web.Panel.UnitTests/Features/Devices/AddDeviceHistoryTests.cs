using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Devices;
using Bunit;
using Microsoft.AspNetCore.Components;
using static Brushka.Web.Panel.UnitTests.Features.Devices.TestDevices;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class AddDeviceHistoryTests : AddDeviceTest
{
    private const string BackCall = "history.back";
    private const string TryAgain = "Try again";
    private const string EnterNewCode = "Enter the new code";

    // Every section loads the family.
    private const string NoSection = "/no-such-page";

    [Test]
    public void Steps_AddOneEntry_WhenParentGoesOn()
    {
        // Arrange
        var app = Open();
        var visited = Context.Navigation.History.Count;
        SubmitCode(app, Code);
        Press(app, Yes);

        // Act
        SubmitName(app, "Den");

        // Assert
        Heading(app).ShouldContain("Done!");
        Context.Navigation.History.Count.ShouldBe(visited + 1);
        AssertMarkedEntry();
    }

    [Test]
    public void Back_ShowsCode_WhenCheckIsOpen()
    {
        // Arrange
        var app = OpenCheck();

        // Act
        GoBack(app);

        // Assert
        AssertCodeStep(app, Code);
    }

    [TestCase("/devices/add/")]
    [TestCase("/Devices/add")]
    public void Back_ShowsCode_WhenAddressIsSpelledDifferently(string address)
    {
        // Arrange
        var app = Open(address);
        SubmitCode(app, Code);

        // Act
        app.InvokeAsync(() => Context.Navigation.NavigateTo(address));

        // Assert
        AssertCodeStep(app, Code);
    }

    [Test]
    public void Back_ShowsCode_WhenNameIsOpen()
    {
        // Arrange
        var app = OpenName();

        // Act
        GoBack(app);

        // Assert
        AssertCodeStep(app, Code);
    }

    [Test]
    public void Back_ShowsCode_WhenPairingIsUnfinished()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(2));
        var app = OpenConfirmed();

        // Act
        GoBack(app);

        // Assert
        AssertCodeStep(app, Code);
    }

    [Test]
    public void Back_ShowsEmptyCode_WhenDeviceIsConnected()
    {
        // Arrange
        var app = OpenConfirmed();

        // Act
        GoBack(app);

        // Assert
        AssertCodeStep(app, string.Empty);
    }

    [Test]
    public void Back_ShowsEmptyCode_WhenNoAttemptIsLeft()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(0));
        var app = OpenConfirmed();

        // Act
        GoBack(app);

        // Assert
        AssertCodeStep(app, string.Empty);
    }

    // After a reload the browser has one marked entry that Blazor does not know, and the next step adds another.
    [Test]
    public void Back_ShowsCode_WhenEarlierEntryIsMarkedToo()
    {
        // Arrange
        var app = OpenCheck();
        var mark = Context.Navigation.HistoryEntryState;

        // Act
        app.InvokeAsync(() => OpenMarkedEntry(mark));

        // Assert
        AssertCodeStep(app, Code);
    }

    [Test]
    public void Refuse_GoesBack_WhenCheckIsOpen()
    {
        // Arrange
        var app = OpenCheck();

        // Act
        Press(app, No);

        // Assert
        Context.JSInterop.VerifyInvoke(BackCall);
    }

    [Test]
    public void SubmitName_GoesBack_WhenCodeIsRefused()
    {
        // Arrange
        Confirm().Returns(new CodeRefusedError());

        // Act
        OpenConfirmed();

        // Assert
        Context.JSInterop.VerifyInvoke(BackCall);
    }

    [Test]
    public void EnterNewCode_GoesBack_WhenNoAttemptIsLeft()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(0));
        var app = OpenConfirmed();

        // Act
        Press(app, EnterNewCode);

        // Assert
        Context.JSInterop.VerifyInvoke(BackCall);
    }

    [Test]
    public void AddAnother_GoesBack_WhenDeviceIsConnected()
    {
        // Arrange
        var app = OpenConfirmed();

        // Act
        Press(app, AddAnother);

        // Assert
        Context.JSInterop.VerifyInvoke(BackCall);
    }

    [Test]
    public void SubmitName_KeepsProblem_WhenBrowserHasGoneBack()
    {
        // Arrange
        Confirm().Returns(new CodeRefusedError());
        var app = OpenConfirmed();

        // Act
        GoBack(app);

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldStartWith("The code does not work.");
        AssertCodeStep(app, Code);
    }

    [Test]
    public void Forward_KeepsCodeStep_WhenParentWentBack()
    {
        // Arrange
        var app = OpenCheck();
        var mark = Context.Navigation.HistoryEntryState;
        GoBack(app);

        // Act
        app.InvokeAsync(() => OpenMarkedEntry(mark));

        // Assert
        AssertCodeStep(app, Code);
    }

    [Test]
    public void Open_ShowsCode_WhenEntryIsMarked()
    {
        // Act
        var app = OpenOnMarkedEntry();

        // Assert
        Heading(app).ShouldBe("Add a device");
    }

    [Test]
    public void SubmitCode_AddsNoEntry_WhenEntryIsMarked()
    {
        // Arrange
        var app = OpenOnMarkedEntry();
        var visited = Context.Navigation.History.Count;

        // Act
        SubmitCode(app, Code);

        // Assert
        Heading(app).ShouldBe("Is this device in front of you?");
        Context.Navigation.History.Count.ShouldBe(visited);
    }

    [Test]
    public void Back_KeepsConfirmation_WhenItRuns()
    {
        // Arrange
        var answer = new TaskCompletionSource<ConfirmPairingResult>();
        var token = CancellationToken.None;
        Context
            .DeviceClient.ConfirmPairing(Family.Id, Code, "Den", Arg.Do<CancellationToken>(sent => token = sent))
            .Returns(answer.Task);
        var app = OpenConfirmed();
        GoBack(app);

        // Act
        app.InvokeAsync(() => answer.SetResult(NewDevice("Den")));

        // Assert
        Heading(app).ShouldBe("Done! The device \"Den\" is connected.");
        AssertMarkedEntry();
        token.IsCancellationRequested.ShouldBeFalse();
    }

    [Test]
    public void AddAnother_ShowsCode_WhenParentWentBackDuringConfirmation()
    {
        // Arrange
        var answer = new TaskCompletionSource<ConfirmPairingResult>();
        Confirm().Returns(answer.Task);
        var app = OpenConfirmed();
        GoBack(app);
        app.InvokeAsync(() => answer.SetResult(NewDevice("Den")));

        // Act
        Press(app, AddAnother);

        // Assert
        AssertCodeStep(app, string.Empty);
        Context.Navigation.Uri.ShouldEndWith(Address);
    }

    [Test]
    public void SubmitCode_WaitsForConfirmation_WhenParentWentBack()
    {
        // Arrange
        Confirm().Returns(new TaskCompletionSource<ConfirmPairingResult>().Task);
        var app = OpenConfirmed();
        GoBack(app);

        // Act
        app.Find("main form").Submit();

        // Assert
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeTrue();
        AssertCalls(previews: 1, confirmations: 1);
    }

    [Test]
    public void SubmitCode_ShowsUnfinished_WhenCodeIsTheSame()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(2));
        var app = OpenConfirmed();
        GoBack(app);

        // Act
        SubmitCode(app, "bcdfghjk");

        // Assert
        Heading(app).ShouldBe("Connecting \"Den\"");
        MainText(app).ShouldContain("Attempts left: 2.");
        AssertCalls(previews: 1, confirmations: 1);
    }

    [Test]
    public void Retry_SendsSameName_WhenUnfinishedPairingIsOpenedAgain()
    {
        // Arrange
        Confirm().Returns(new ServiceUnavailableError(), NewDevice("Den"));
        var app = OpenConfirmed();
        GoBack(app);
        SubmitCode(app, Code);

        // Act
        Press(app, TryAgain);

        // Assert
        Context.DeviceClient.Received(2).ConfirmPairing(Family.Id, Code, "Den", Arg.Any<CancellationToken>());
        Heading(app).ShouldContain("Done!");
    }

    [Test]
    public void SubmitCode_SendsPreview_WhenCodeIsAnotherOne()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(2));
        var app = OpenConfirmed();
        GoBack(app);

        // Act
        SubmitCode(app, OtherCode);

        // Assert
        Heading(app).ShouldBe("Is this device in front of you?");
        MainText(app).ShouldContain(OtherCode);
        AssertCalls(previews: 2, confirmations: 1);
    }

    [Test]
    public void SubmitCode_SendsPreview_WhenUnfinishedCodeWasRefused()
    {
        // Arrange
        Confirm().Returns(new PairingUnfinishedError(2), new CodeRefusedError());
        var app = OpenConfirmed();
        Press(app, TryAgain);

        // Act
        SubmitCode(app, Code);

        // Assert
        AssertCalls(previews: 2, confirmations: 2);
    }

    [Test]
    public void SubmitCode_SendsPreview_WhenUnfinishedNameWasRefused()
    {
        // Arrange
        Confirm().Returns(new ServiceUnavailableError(), new NameRefusedError(["Bad name."]));
        var app = OpenConfirmed();
        Press(app, TryAgain);
        GoBack(app);

        // Act
        SubmitCode(app, Code);

        // Assert
        AssertCalls(previews: 2, confirmations: 2);
    }

    [Test]
    public void Confirmation_LeavesHistoryAlone_WhenCodeIsRefusedAfterBack()
    {
        // Arrange
        var answer = new TaskCompletionSource<ConfirmPairingResult>();
        Confirm().Returns(answer.Task);
        var app = OpenConfirmed();
        GoBack(app);

        // Act
        app.InvokeAsync(() => answer.SetResult(new CodeRefusedError()));

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldStartWith("The code does not work.");
        Context.JSInterop.VerifyNotInvoke(BackCall);
    }

    [Test]
    public void Preview_StaysOnOtherPage_WhenParentLeft()
    {
        // Arrange
        var answer = new TaskCompletionSource<PreviewPairingResult>();
        Preview().Returns(answer.Task);
        var app = OpenCheck();
        app.InvokeAsync(() => Context.Navigation.NavigateTo("/rules"));

        // Act
        app.InvokeAsync(() => answer.SetResult(NewPreview(StartedAt)));

        // Assert
        Heading(app).ShouldBe("Rules");
        Context.Navigation.Uri.ShouldEndWith("/rules");
    }

    [Test]
    public void Confirmation_StaysOnOtherPage_WhenParentLeft()
    {
        // Arrange
        var answer = new TaskCompletionSource<ConfirmPairingResult>();
        Confirm().Returns(answer.Task);
        var app = OpenConfirmed();
        app.InvokeAsync(() => Context.Navigation.NavigateTo("/rules"));

        // Act
        app.InvokeAsync(() => answer.SetResult(NewDevice("Den")));

        // Assert
        Heading(app).ShouldBe("Rules");
        Context.Navigation.Uri.ShouldEndWith("/rules");
    }

    [Test]
    public void Confirmation_LoadsNoFamily_WhenParentLeft()
    {
        // Arrange
        var answer = new TaskCompletionSource<ConfirmPairingResult>();
        Confirm().Returns(answer.Task);
        var app = OpenConfirmed();
        app.InvokeAsync(() => Context.Navigation.NavigateTo(NoSection));

        // Act
        app.InvokeAsync(() => answer.SetResult(new FamilyNotFoundError()));

        // Assert
        Context.ParentFamily.Received(1).ReportChange();
        Context.ParentFamily.Received(1).Get(Arg.Any<CancellationToken>());
        Context.Navigation.Uri.ShouldEndWith(NoSection);
    }

    [Test]
    public void Confirmation_AddsNoEntry_WhenFamilyIsGoneAndParentWentBack()
    {
        // Arrange
        var answer = new TaskCompletionSource<ConfirmPairingResult>();
        Confirm().Returns(answer.Task);
        Context.SetFamily(Family, new NoFamilyYet());
        var app = OpenConfirmed();
        GoBack(app);

        // Act
        app.InvokeAsync(() => answer.SetResult(new FamilyNotFoundError()));

        // Assert
        Context.AssertReplacedBy("/family");
    }

    [Test]
    public void OpenName_ShowsNoProblem_WhenParentWentBackFromOne()
    {
        // Arrange
        var app = OpenName();
        SubmitName(app, string.Empty);
        GoBack(app);
        SubmitCode(app, Code);

        // Act
        Press(app, Yes);

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Open_TakesNoFocus_WhenNoStepWasLeft()
    {
        // Act
        Open();

        // Assert
        Context.JSInterop.VerifyNotInvoke("Blazor._internal.domWrapper.focus");
    }

    [Test]
    public void Steps_FocusHeading_WhenTheyChange()
    {
        // Act
        var app = OpenCheck();

        // Assert
        var focus = Context.JSInterop.VerifyFocusAsyncInvoke();
        focus.Arguments[0].ShouldBeElementReferenceTo(app.Find("main h1"));
    }

    [Test]
    public void Back_FocusesHeading_WhenStepIsOpen()
    {
        // Arrange
        var app = OpenCheck();

        // Act
        GoBack(app);

        // Assert
        var focus = Context.JSInterop.VerifyFocusAsyncInvoke(2);
        focus[^1].Arguments[0].ShouldBeElementReferenceTo(app.Find("main h1"));
    }

    // bUnit has no browser history, so "Back" is a navigation to the same address without the mark.
    private void GoBack(IRenderedComponent<App> app) => app.InvokeAsync(() => Context.Navigation.NavigateTo(Address));

    private void OpenMarkedEntry(string? mark) =>
        Context.Navigation.NavigateTo(Address, new NavigationOptions { HistoryEntryState = mark });

    // As after a reload on a later step, or after "Back" from another page.
    private IRenderedComponent<App> OpenOnMarkedEntry()
    {
        var app = OpenCheck();
        var mark = Context.Navigation.HistoryEntryState;
        app.InvokeAsync(() => Context.Navigation.NavigateTo("/rules"));
        app.InvokeAsync(() => OpenMarkedEntry(mark));
        return app;
    }

    private void AssertMarkedEntry()
    {
        var newest = Context.Navigation.History.First();
        newest.Uri.ShouldBe(Address);
        newest.Options.HistoryEntryState.ShouldNotBeNullOrEmpty();
        newest.Options.ReplaceHistoryEntry.ShouldBeFalse();
    }
}
