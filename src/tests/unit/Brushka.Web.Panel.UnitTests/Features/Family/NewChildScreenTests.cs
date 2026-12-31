using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Family;
using Brushka.Web.Panel.Session;
using Bunit;

namespace Brushka.Web.Panel.UnitTests.Features.Family;

[SetUICulture("en")]
public sealed class NewChildScreenTests
{
    private const string Address = "/family/children/new";

    private static readonly FamilyResponse _family = new(Guid.NewGuid(), "Smith", "Europe/Berlin", [], []);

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
    public void Open_ShowsForm_WhenParentHasAFamily()
    {
        // Act
        var app = Open();

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Add a child");
        app.Find("main").TextContent.ShouldContain("A first name or a nickname is enough.");
        app.FindAll("main a[href='/family']").ShouldHaveSingleItem();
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
        app.FindAll("main form").ShouldHaveSingleItem();
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Submit_AddsChild_WhenNameIsValid()
    {
        // Arrange
        AnswerAdd(new ChildProfileResponse(Guid.NewGuid(), "Mia", null));
        var app = Open();

        // Act
        Submit(app, " Mia ");

        // Assert
        _context.FamilyClient.Received(1).AddChild(_family.Id, "Mia", Arg.Any<CancellationToken>());
        _context.AssertReplacedBy("/family");
    }

    [TestCase("", "Enter a name.")]
    [TestCase("aaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaaa", "Use at most 40 characters.", Description = "41 letters")]
    public void Submit_SendsNothing_WhenNameIsRefused(string name, string message)
    {
        // Arrange
        var app = Open();

        // Act
        Submit(app, name);

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldBe(message);
        AssertAddCalls(0);
    }

    [Test]
    public void Submit_WarnsAboutDuplicate_WhenServiceIsUnavailable()
    {
        // Arrange
        AnswerAdd(new ServiceUnavailableError());
        var app = Open();

        // Act
        Submit(app, "Mia");

        // Assert
        app.Find("main [role=alert]").TextContent.ShouldContain("Service not available");
        app.Find("main form").TextContent.ShouldContain("The child may already be in the list.");
        app.FindAll("main form a[href='/family']").ShouldHaveSingleItem();
        AssertInput(app, "Mia");
    }

    [Test]
    public void Submit_ShowsMessages_WhenApiRefusesInput()
    {
        // Arrange
        AnswerAdd(new InvalidInputError(["Bad name."]));
        var app = Open();

        // Act
        Submit(app, "Mia");

        // Assert
        app.Find("main [role=alert]").TextContent.Trim().ShouldBe("Bad name.");
        AssertInput(app, "Mia");
    }

    [Test]
    public void Submit_SendsOnce_WhenPressedTwice()
    {
        // Arrange
        Add().Returns(new TaskCompletionSource<AddChildResult>().Task);
        var app = Open();
        Submit(app, "Mia");

        // Act
        app.Find("main form").Submit();

        // Assert
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeTrue();
        AssertAddCalls(1);
    }

    [Test]
    public void Submit_ShowsNoMessage_WhenSessionIsLost()
    {
        // Arrange
        AnswerAdd(new SessionLostError());
        var app = Open();

        // Act
        Submit(app, "Mia");

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        _context.Navigation.Uri.ShouldEndWith(Address);
    }

    [Test]
    public void Submit_OpensFamily_WhenFamilyIsGone()
    {
        // Arrange
        AnswerAdd(new FamilyNotFoundError());
        var app = Open();

        // Act
        Submit(app, "Mia");

        // Assert
        _context.AssertReplacedBy("/family");
    }

    [Test]
    public void Submit_StaysOnOtherPage_WhenParentLeftDuringSave()
    {
        // Arrange
        var answer = new TaskCompletionSource<AddChildResult>();
        var token = CancellationToken.None;
        _context
            .FamilyClient.AddChild(_family.Id, "Mia", Arg.Do<CancellationToken>(sent => token = sent))
            .Returns(answer.Task);
        var app = Open();
        Submit(app, "Mia");
        app.InvokeAsync(() => _context.Navigation.NavigateTo("/devices"));

        // Act
        app.InvokeAsync(() => answer.SetResult(new ChildProfileResponse(Guid.NewGuid(), "Mia", null)));

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Devices");
        _context.Navigation.Uri.ShouldEndWith("/devices");
        token.IsCancellationRequested.ShouldBeFalse();
        AssertAddCalls(1);
    }

    [Test]
    public void Retry_SendsCurrentInput_WhenNameWasEdited()
    {
        // Arrange
        AnswerAdd(new ServiceUnavailableError());
        var app = Open();
        Submit(app, "Mia");
        app.Find("input").Input("Max");

        // Act
        app.Find("main [role=alert] button").Click();

        // Assert
        _context.FamilyClient.Received(1).AddChild(_family.Id, "Max", Arg.Any<CancellationToken>());
        AssertAddCalls(2);
    }

    private IRenderedComponent<App> Open() => _context.Open(Address, new SignedIn("Anna"));

    private Task<AddChildResult> Add() =>
        _context.FamilyClient.AddChild(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>());

    private void AnswerAdd(AddChildResult answer) => Add().Returns(answer);

    private void AssertAddCalls(int count) =>
        _context
            .FamilyClient.Received(count)
            .AddChild(Arg.Any<Guid>(), Arg.Any<string>(), Arg.Any<CancellationToken>());

    private static void Submit(IRenderedComponent<App> app, string name)
    {
        app.Find("input").Input(name);
        app.Find("main form").Submit();
    }

    private static void AssertInput(IRenderedComponent<App> app, string name)
    {
        app.Find("input").GetAttribute("value").ShouldBe(name);
        app.Find("main button[type=submit]").HasAttribute("disabled").ShouldBeFalse();
    }
}
