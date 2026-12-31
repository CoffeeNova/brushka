using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Family;
using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Family;

[SetUICulture("en")]
public sealed class ChildScreenTests
{
    private const string Gone = "This profile no longer exists.";

    private static readonly FamilyChildResponse _child = new(Guid.NewGuid(), "<b>Mia</b>", "old-key");
    private static readonly FamilyChildResponse _adam = new(Guid.NewGuid(), "Adam");
    private static readonly FamilyResponse _family = new(Guid.NewGuid(), "Smith", "Europe/Berlin", [], [_child]);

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
    public void Open_ShowsName_WhenChildExists()
    {
        // Act
        var app = Open();

        // Assert
        app.Find("main h1").TextContent.ShouldBe("<b>Mia</b>");
        app.Find("input").GetAttribute("value").ShouldBe("<b>Mia</b>");
        app.Find("main").TextContent.ShouldNotContain("nickname");
        app.FindAll("main a[href='/family']").ShouldHaveSingleItem();
    }

    [Test]
    public void Open_SaysProfileIsGone_WhenChildIsUnknown()
    {
        // Act
        var app = _context.Open($"/family/children/{Guid.NewGuid()}", new SignedIn("Anna"));

        // Assert
        AssertGone(app);
    }

    [Test]
    public void Open_OpensFamily_WhenParentHasNoFamily()
    {
        // Arrange
        _context.SetFamily(new NoFamilyYet());

        // Act
        Open();

        // Assert
        _context.AssertReplacedBy("/family");
    }

    [Test]
    public void Open_ShowsRetry_WhenFamilyIsUnavailable()
    {
        // Arrange
        _context.SetFamily(new ServiceUnavailableError(), _family);
        var app = Open();

        // Act
        app.Find("main [role=alert] button").Click();

        // Assert
        app.Find("input").GetAttribute("value").ShouldBe("<b>Mia</b>");
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Open_ShowsOtherChild_WhenOnlyTheIdChanges()
    {
        // Arrange
        _context.SetFamily(_family with { Children = [_child, _adam] });
        var app = Open();
        app.Find("input").Input("Max");
        Click(app, "Remove child");

        // Act
        OpenAdam(app);

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Adam");
        app.Find("input").GetAttribute("value").ShouldBe("Adam");
    }

    [Test]
    public void Submit_StaysOnOtherChild_WhenParentLeftDuringSave()
    {
        // Arrange
        _context.SetFamily(_family with { Children = [_child, _adam] });
        var answer = new TaskCompletionSource<RenameChildResult>();
        Rename().Returns(answer.Task);
        var app = Open();
        Submit(app, "Max");
        OpenAdam(app);

        // Act
        app.InvokeAsync(() => answer.SetResult(new ServiceUnavailableError()));

        // Assert
        _context.Navigation.Uri.ShouldEndWith(_adam.Id.ToString());
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeFalse();
    }

    [Test]
    public void Submit_KeepsNewInput_WhenParentReturnsBeforeSaveAnswers()
    {
        // Arrange
        _context.SetFamily(_family with { Children = [_child, _adam] });
        var answer = new TaskCompletionSource<RenameChildResult>();
        Rename().Returns(answer.Task);
        var app = Open();
        Submit(app, "Max");
        OpenAdam(app);
        app.InvokeAsync(() => _context.Navigation.NavigateTo($"/family/children/{_child.Id}"));
        app.Find("input").Input("Tom");

        // Act
        app.InvokeAsync(() => answer.SetResult(new ChildProfileResponse(_child.Id, "Max", "old-key")));

        // Assert
        _context.Navigation.Uri.ShouldEndWith(_child.Id.ToString());
        app.Find("input").GetAttribute("value").ShouldBe("Tom");
    }

    [Test]
    public void Submit_RenamesChild_WhenNameIsValid()
    {
        // Arrange
        AnswerRename(new ChildProfileResponse(_child.Id, "Max", "old-key"));
        var app = Open();

        // Act
        Submit(app, " Max ");

        // Assert
        _context.FamilyClient.Received(1).RenameChild(_family.Id, _child, "Max", Arg.Any<CancellationToken>());
        _context.AssertReplacedBy("/family");
    }

    [Test]
    public void Submit_SendsNothing_WhenNameIsRefused()
    {
        // Arrange
        var app = Open();

        // Act
        Submit(app, " ");

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldBe("Enter a name.");
        AssertRenameCalls(0);
    }

    [Test]
    public void Submit_SaysProfileIsGone_WhenChildWasRemoved()
    {
        // Arrange
        AnswerRename(new ChildNotFoundError());
        var app = Open();

        // Act
        Submit(app, "Max");

        // Assert
        AssertGone(app);
    }

    [Test]
    public void Submit_ShowsMessages_WhenApiRefusesInput()
    {
        // Arrange
        AnswerRename(new InvalidInputError(["Bad name."]));
        var app = Open();

        // Act
        Submit(app, "Max");

        // Assert
        app.Find("main [role=alert]").TextContent.Trim().ShouldBe("Bad name.");
        app.Find("input").GetAttribute("value").ShouldBe("Max");
    }

    [Test]
    public void Submit_KeepsInput_WhenServiceIsUnavailable()
    {
        // Arrange
        AnswerRename(new ServiceUnavailableError());
        var app = Open();

        // Act
        Submit(app, "Max");

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldContain("Service not available");
        app.Find("main").TextContent.ShouldNotContain("already be in the list");
        app.Find("input").GetAttribute("value").ShouldBe("Max");
    }

    [Test]
    public void Submit_SendsOnce_WhenPressedTwice()
    {
        // Arrange
        Rename().Returns(new TaskCompletionSource<RenameChildResult>().Task);
        var app = Open();
        Submit(app, "Max");

        // Act
        app.Find("main form").Submit();

        // Assert
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeTrue();
        AssertRenameCalls(1);
    }

    [Test]
    public void Submit_ShowsNoMessage_WhenSessionIsLost()
    {
        // Arrange
        AnswerRename(new SessionLostError());
        var app = Open();

        // Act
        Submit(app, "Max");

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        _context.Navigation.Uri.ShouldEndWith(_child.Id.ToString());
    }

    [Test]
    public void Retry_SendsCurrentInput_WhenNameWasEdited()
    {
        // Arrange
        AnswerRename(new ServiceUnavailableError());
        var app = Open();
        Submit(app, "Max");
        app.Find("input").Input("Tom");

        // Act
        app.Find("main [role=alert] button").Click();

        // Assert
        _context.FamilyClient.Received(1).RenameChild(_family.Id, _child, "Tom", Arg.Any<CancellationToken>());
        AssertRenameCalls(2);
    }

    [Test]
    public void Remove_AsksFirst_WhenPressed()
    {
        // Arrange
        var app = Open();

        // Act
        Click(app, "Remove child");

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Remove the profile of <b>Mia</b>?");
        var text = app.Find("main").TextContent;
        foreach (var lost in (string[])["the profile", "the limits", "the usage history", "all their devices"])
            text.ShouldContain(lost);
        app.FindAll("main form").ShouldBeEmpty();
        _context.JSInterop.VerifyFocusAsyncInvoke();
        AssertRemoveCalls(0);
    }

    [Test]
    public void Remove_HidesOldMessage_WhenPressedAfterAFailedSave()
    {
        // Arrange
        AnswerRename(new ServiceUnavailableError());
        var app = Open();
        Submit(app, "Max");

        // Act
        Click(app, "Remove child");

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Cancel_ShowsForm_WhenRemovalIsNotWanted()
    {
        // Arrange
        var app = Open();
        Click(app, "Remove child");

        // Act
        Click(app, "Do not remove");

        // Assert
        app.FindAll("main form").ShouldHaveSingleItem();
        _context.JSInterop.VerifyFocusAsyncInvoke(2);
        AssertRemoveCalls(0);
    }

    [Test]
    public void Confirm_RemovesChild_WhenPressedTwice()
    {
        // Arrange
        var answer = new TaskCompletionSource<RemoveChildResult>();
        Remove().Returns(answer.Task);
        var app = Open();
        Click(app, "Remove child");
        var confirm = Button(app, "Remove for good");
        confirm.Click();
        var disabled = app.FindAll("main button").Select(button => button.HasAttribute("disabled")).ToList();

        // Act
        app.Find("main button.danger").Click();
        app.InvokeAsync(() => answer.SetResult(new ChildRemoved()));

        // Assert
        disabled.ShouldBe([true, true]);
        _context.FamilyClient.Received(1).RemoveChild(_family.Id, _child.Id, Arg.Any<CancellationToken>());
        _context.AssertReplacedBy("/family");
    }

    [Test]
    public void Confirm_ShowsNoMessage_WhenSessionIsLost()
    {
        // Arrange
        Remove().Returns(new SessionLostError());
        var app = Open();
        Click(app, "Remove child");

        // Act
        Click(app, "Remove for good");

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        _context.Navigation.Uri.ShouldEndWith(_child.Id.ToString());
    }

    [Test]
    public void Confirm_KeepsQuestion_WhenServiceIsUnavailable()
    {
        // Arrange
        Remove().Returns(new ServiceUnavailableError());
        var app = Open();
        Click(app, "Remove child");
        Click(app, "Remove for good");

        // Act
        Click(app, "Try again");

        // Assert
        app.Find("main h1").TextContent.ShouldStartWith("Remove the profile");
        app.FindAll("main [role=alert]").ShouldHaveSingleItem();
        AssertRemoveCalls(2);
    }

    private IRenderedComponent<App> Open() => _context.Open($"/family/children/{_child.Id}", new SignedIn("Anna"));

    private void OpenAdam(IRenderedComponent<App> app) =>
        app.InvokeAsync(() => _context.Navigation.NavigateTo($"/family/children/{_adam.Id}"));

    private Task<RenameChildResult> Rename() =>
        _context.FamilyClient.RenameChild(
            Arg.Any<Guid>(),
            Arg.Any<FamilyChildResponse>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>()
        );

    private void AnswerRename(RenameChildResult answer) => Rename().Returns(answer);

    private Task<RemoveChildResult> Remove() =>
        _context.FamilyClient.RemoveChild(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());

    private void AssertRenameCalls(int count) =>
        _context
            .FamilyClient.Received(count)
            .RenameChild(
                Arg.Any<Guid>(),
                Arg.Any<FamilyChildResponse>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>()
            );

    private void AssertRemoveCalls(int count) =>
        _context
            .FamilyClient.Received(count)
            .RemoveChild(Arg.Any<Guid>(), Arg.Any<Guid>(), Arg.Any<CancellationToken>());

    private static void AssertGone(IRenderedComponent<App> app)
    {
        app.Find("main").TextContent.ShouldContain(Gone);
        app.FindAll("main a[href='/family']").ShouldHaveSingleItem();
        app.FindAll("main form").ShouldBeEmpty();
    }

    private static void Submit(IRenderedComponent<App> app, string name)
    {
        app.Find("input").Input(name);
        app.Find("main form").Submit();
    }

    private static void Click(IRenderedComponent<App> app, string label) => Button(app, label).Click();

    private static AngleSharp.Dom.IElement Button(IRenderedComponent<App> app, string label) =>
        app.FindAll("main button").Single(button => button.TextContent.Trim() == label);
}
