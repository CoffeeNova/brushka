using AngleSharp.Dom;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Features.Devices;
using Bunit;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class LinkAccountTests : DeviceScreenTest
{
    private const string Question = "Which account does Adam use?";
    private const string Cancel = "Cancel";

    private static readonly AccountsListed _linked = Listed(MiaAccount, Dad with { ChildId = Adam.Id }, NoName);

    [Test]
    public void Add_OffersOnlyFreeAccounts_WhenPressed()
    {
        // Arrange
        var app = Open();

        // Act
        PressAdd(app, "Adam");

        // Assert
        var choice = app.Find("main .question");
        choice.QuerySelector("h3")!.TextContent.ShouldBe(Question);
        choice.QuerySelectorAll(".name").Select(name => name.TextContent).ShouldBe(["Dad", Unnamed]);
        choice.QuerySelectorAll(".badge").Length.ShouldBe(1);
        Section(app, "Adam").QuerySelector(".question").ShouldNotBeNull();
        AssertFocused(app.Find("main .question h3"), calls: 1);
        AssertCalls(devices: 1, accounts: 1, writes: 0);
    }

    [Test]
    public void Choose_LinksAccount_WhenPressed()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount, Dad, NoName), _linked);
        var app = OpenChoice();

        // Act
        Choose(app, "Dad");

        // Assert
        Context.DeviceClient.Received(1).MapAccount(Den.Id, Dad.Id, Adam.Id, CancellationToken.None);
        AssertCalls(devices: 1, accounts: 2, writes: 1);
        AccountNames(app, "Adam").ShouldBe(["Dad"]);
        AccountNames(app, NotManaged).ShouldBe([Unnamed]);
        app.FindAll("main .question").ShouldBeEmpty();
        AssertFocused(Heading("Adam"), calls: 2);
    }

    [Test]
    public void Choose_SendsOnce_WhenPressedTwice()
    {
        // Arrange
        Map().Returns(new TaskCompletionSource<MapAccountResult>().Task);
        var app = OpenChoice();
        Choose(app, "Dad");

        // Act
        Choose(app, "Dad");

        // Assert
        app.FindAll("main button").ShouldAllBe(button => button.HasAttribute("disabled"));
        AssertCalls(devices: 1, accounts: 1, writes: 1);
    }

    [Test]
    public void Cancel_SendsNothing_WhenChoiceIsOpen()
    {
        // Arrange
        var app = OpenChoice();

        // Act
        Press(app, Cancel);

        // Assert
        app.FindAll("main .question").ShouldBeEmpty();
        AssertFocused(Heading("Adam"), calls: 2);
        AssertCalls(devices: 1, accounts: 1, writes: 0);
    }

    [Test]
    public void Add_ClosesOtherChoice_WhenChoiceIsOpen()
    {
        // Arrange
        var app = Open();
        PressAdd(app, "Mia");

        // Act
        PressAdd(app, "Adam");

        // Assert
        AssertOnlyChoice(app);
    }

    [Test]
    public void Add_ClosesConfirmation_WhenRemovalIsAsked()
    {
        // Arrange
        var app = Open();
        Press(app, Remove);

        // Act
        PressAdd(app, "Adam");

        // Assert
        AssertOnlyChoice(app);
    }

    [Test]
    public void Choose_KeepsChoice_WhenServiceIsUnavailable()
    {
        // Arrange
        Map().Returns(new ServiceUnavailableError());
        var app = OpenChoice();

        // Act
        Choose(app, "Dad");

        // Assert
        app.Find("main .question [role=alert]").TextContent.ShouldContain("Service not available");
        app.Find("main .question h3").TextContent.ShouldBe(Question);
        app.FindAll("main button").ShouldAllBe(button => !button.HasAttribute("disabled"));
        AssertCalls(devices: 1, accounts: 1, writes: 1);
    }

    [Test]
    public void Choose_FocusesQuestion_WhenServiceIsUnavailable()
    {
        // Arrange
        Map().Returns(new ServiceUnavailableError());
        var app = OpenChoice();
        var title = (IElement)app.Find("main .question h3").Clone();

        // Act
        Choose(app, "Dad");

        // Assert
        AssertFocused(title, calls: 2);
    }

    [Test]
    public void Retry_FocusesQuestion_WhenItFailsAgain()
    {
        // Arrange
        var answer = new TaskCompletionSource<MapAccountResult>();
        Map().Returns(Task.FromResult<MapAccountResult>(new ServiceUnavailableError()), answer.Task);
        var app = OpenChoice();
        var title = (IElement)app.Find("main .question h3").Clone();
        Choose(app, "Dad");
        Press(app, TryAgain);

        // Act
        app.InvokeAsync(() => answer.SetResult(new ServiceUnavailableError()));

        // Assert
        AssertFocused(title, calls: 3);
    }

    [Test]
    public void Retry_SendsSameRequest_WhenLinkingFailed()
    {
        // Arrange
        Map().Returns(new ServiceUnavailableError(), new AccountMapped());
        var app = OpenChoice();
        Choose(app, "Dad");

        // Act
        Press(app, TryAgain);

        // Assert
        Context.DeviceClient.Received(2).MapAccount(Den.Id, Dad.Id, Adam.Id, CancellationToken.None);
        AssertCalls(devices: 1, accounts: 2, writes: 2);
        app.FindAll("main .question").ShouldBeEmpty();
    }

    [Test]
    public void Cancel_ReadsAccountsAgain_WhenSaveFailed()
    {
        // Arrange
        var app = OpenFailedChoice();

        // Act
        Press(app, Cancel);

        // Assert
        AssertReadAgain(app);
        app.FindAll("main .question").ShouldBeEmpty();
    }

    [Test]
    public void Add_ReadsAccountsAgain_WhenSaveFailed()
    {
        // Arrange
        var app = OpenFailedChoice();

        // Act
        PressAdd(app, "Mia");

        // Assert
        AssertReadAgain(app);
        app.FindAll("main .question").ShouldHaveSingleItem();
    }

    [Test]
    public void Close_DisablesButtons_WhenAccountsAreReadAgain()
    {
        // Arrange
        SetAccountsThenPending(Listed(MiaAccount, Dad));
        Map().Returns(new ServiceUnavailableError());
        var app = OpenChoice();
        Choose(app, "Dad");

        // Act
        Press(app, Cancel);

        // Assert
        app.FindAll("main button").ShouldAllBe(button => button.HasAttribute("disabled"));
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Add_OpensNothing_WhenNoAccountIsFreeAnymore()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount, Dad), Listed(MiaAccount, Dad with { ChildId = Adam.Id }));
        Map().Returns(new ServiceUnavailableError());
        var app = OpenChoice();
        Choose(app, "Dad");

        // Act
        PressAdd(app, "Mia");

        // Assert
        app.FindAll("main .question").ShouldBeEmpty();
        AccountNames(app, "Adam").ShouldBe(["Dad"]);
    }

    [Test]
    public void Choose_ShowsDataChanged_WhenApiDoesNotFindIt()
    {
        // Arrange
        Map().Returns(new MappingNotFoundError());
        SetAccounts(Listed(MiaAccount, Dad, NoName), Listed(MiaAccount, NoName));
        var app = OpenChoice();

        // Act
        Choose(app, "Dad");

        // Assert
        app.Find("main [role=alert]").TextContent.Trim().ShouldBe("The data has changed. Check it and try again.");
        AccountNames(app, NotManaged).ShouldBe([Unnamed]);
        app.FindAll("main .question").ShouldBeEmpty();
        Context.ParentFamily.Received(1).ReportChange();
        AssertCalls(devices: 2, accounts: 2, writes: 1);
    }

    [Test]
    public void Add_HidesDataChanged_WhenParentContinues()
    {
        // Arrange
        Map().Returns(new MappingNotFoundError());
        var app = OpenChoice();
        Choose(app, "Dad");

        // Act
        PressAdd(app, "Adam");

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Choose_SaysDeviceIsGone_WhenDeviceIsGoneToo()
    {
        // Arrange
        Map().Returns(new MappingNotFoundError());
        Device().Returns(Den, new DeviceNotFoundError());
        var app = OpenChoice();

        // Act
        Choose(app, "Dad");

        // Assert
        var heading = app.Find("main h1");
        heading.TextContent.ShouldBe("This device is no longer in your family.");
        AssertFocused(heading, calls: 2);
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    [Test]
    public void Choose_ShowsNoOldAccounts_WhenReadingAgainFails()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount, Dad, NoName), new ServiceUnavailableError());
        var app = OpenChoice();

        // Act
        Choose(app, "Dad");

        // Assert
        MainText(app).ShouldContain("Service not available");
        MainText(app).ShouldNotContain("mia");
        MainText(app).ShouldNotContain("Dad");
    }

    [Test]
    public void Retry_OnlyReads_WhenReadingAgainFailed()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount, Dad, NoName), new ServiceUnavailableError(), _linked);
        var app = OpenChoice();
        Choose(app, "Dad");

        // Act
        Press(app, TryAgain);

        // Assert
        AccountNames(app, "Adam").ShouldBe(["Dad"]);
        app.FindAll("main .question").ShouldBeEmpty();
        AssertCalls(devices: 2, accounts: 3, writes: 1);
    }

    [Test]
    public void Choose_ShowsNothing_WhenSessionIsLost()
    {
        // Arrange
        Map().Returns(new SessionLostError());
        var app = OpenChoice();

        // Act
        Choose(app, "Dad");

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        AssertCalls(devices: 1, accounts: 1, writes: 1);
    }

    [TestCase(true)]
    [TestCase(false)]
    public void Choose_ChangesNothing_WhenParentOpenedOtherDevice(bool isSaved)
    {
        // Arrange
        var answer = new TaskCompletionSource<MapAccountResult>();
        Map().Returns(answer.Task);
        var app = OpenChoice();
        Choose(app, "Dad");
        var other = Guid.NewGuid();
        app.InvokeAsync(() => Context.Navigation.NavigateTo($"/devices/{other}"));

        // Act
        app.InvokeAsync(() => answer.SetResult(isSaved ? new AccountMapped() : new MappingNotFoundError()));

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        Context.DeviceClient.Received(1).ListAccounts(Den.Id, Arg.Any<CancellationToken>());
        Context.DeviceClient.Received(1).ListAccounts(other, Arg.Any<CancellationToken>());
        Context.ParentFamily.DidNotReceive().ReportChange();
    }

    private IRenderedComponent<App> OpenChoice()
    {
        var app = Open();
        PressAdd(app, "Adam");
        return app;
    }

    // Linking "Dad" to Adam got no answer, but the next read shows that it was saved.
    private IRenderedComponent<App> OpenFailedChoice()
    {
        SetAccounts(Listed(MiaAccount, Dad, NoName), _linked);
        Map().Returns(new ServiceUnavailableError());
        var app = OpenChoice();
        Choose(app, "Dad");
        return app;
    }

    private void AssertReadAgain(IRenderedComponent<App> app)
    {
        AssertCalls(devices: 1, accounts: 2, writes: 1);
        AccountNames(app, "Adam").ShouldBe(["Dad"]);
        app.FindAll("main [role=alert]").ShouldBeEmpty();
    }

    private void AssertOnlyChoice(IRenderedComponent<App> app)
    {
        app.FindAll("main .question h3").ShouldHaveSingleItem().TextContent.ShouldBe(Question);
        AssertCalls(devices: 1, accounts: 1, writes: 0);
    }

    private static void Choose(IRenderedComponent<App> app, string account) =>
        app.FindAll("main .question li button")
            .Single(button => button.QuerySelector(".name")!.TextContent == account)
            .Click();
}
