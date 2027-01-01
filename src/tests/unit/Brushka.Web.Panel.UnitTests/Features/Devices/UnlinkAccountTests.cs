using AngleSharp.Dom;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Features.Devices;
using Bunit;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class UnlinkAccountTests : DeviceScreenTest
{
    private const string Question = "Remove \"mia\" from Mia?";
    private const string LimitText = "Mia has no other account here, so the limit for this device is reset.";
    private const string Keep = "Do not remove";

    [Test]
    public void Remove_AsksFirst_WhenPressed()
    {
        // Arrange
        var app = Open();

        // Act
        Press(app, Remove);

        // Assert
        var question = Section(app, "Mia").QuerySelector(".question").ShouldNotBeNull();
        question.QuerySelector("h3")!.TextContent.ShouldBe(Question);
        question.TextContent.ShouldContain("Brushka will stop limiting the time in this account.");
        Button(app, Keep).ClassName.ShouldBe("primary");
        app.Find("main button.danger").TextContent.Trim().ShouldBe("Remove");
        AssertFocused(app.Find("main .question h3"), calls: 1);
        AssertCalls(devices: 1, accounts: 1, writes: 0);
    }

    [Test]
    public void Remove_NamesUnnamedAccount_WhenDeviceReportedNoName()
    {
        // Arrange
        SetAccounts(Listed(NoName with { ChildId = Mia.Id }));
        var app = Open();

        // Act
        Press(app, Remove);

        // Assert
        app.Find("main .question h3").TextContent.ShouldBe("Remove \"Unnamed account\" from Mia?");
    }

    [Test]
    public void Remove_WarnsAboutLimit_WhenItIsTheLastAccount()
    {
        // Arrange
        var app = Open();

        // Act
        Press(app, Remove);

        // Assert
        MainText(app).ShouldContain(LimitText);
    }

    [Test]
    public void Remove_DoesNotMentionLimit_WhenChildHasAnother()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount, NewAccount("mia 2", Mia.Id)));
        var app = Open();

        // Act
        Section(app, "Mia").QuerySelector(".accounts button")!.Click();

        // Assert
        app.Find("main .question h3").TextContent.ShouldBe(Question);
        MainText(app).ShouldNotContain("limit for this device");
        AccountNames(app, "Mia").ShouldBe(["mia 2"]);
    }

    [Test]
    public void Keep_SendsNothing_WhenRemovalIsNotWanted()
    {
        // Arrange
        var app = OpenConfirmation();

        // Act
        Press(app, Keep);

        // Assert
        app.FindAll("main .question").ShouldBeEmpty();
        AccountNames(app, "Mia").ShouldBe(["mia"]);
        AssertFocused(Heading("Mia"), calls: 2);
        AssertCalls(devices: 1, accounts: 1, writes: 0);
    }

    [Test]
    public void Confirm_UnlinksAccount_WhenPressed()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount), Listed(MiaAccount with { ChildId = null }));
        var app = OpenConfirmation();

        // Act
        Confirm(app);

        // Assert
        Context.DeviceClient.Received(1).MapAccount(Den.Id, MiaAccount.Id, null, CancellationToken.None);
        AssertCalls(devices: 1, accounts: 2, writes: 1);
        AccountNames(app, "Mia").ShouldBeEmpty();
        AccountNames(app, NotManaged).ShouldBe(["mia"]);
        AssertFocused(Heading("Mia"), calls: 2);
    }

    [Test]
    public void Confirm_SendsOnce_WhenPressedTwice()
    {
        // Arrange
        Map().Returns(new TaskCompletionSource<MapAccountResult>().Task);
        var app = OpenConfirmation();
        Confirm(app);

        // Act
        Confirm(app);

        // Assert
        app.Find("main button.danger").TextContent.Trim().ShouldBe("Removing");
        app.FindAll("main button").ShouldAllBe(button => button.HasAttribute("disabled"));
        AssertCalls(devices: 1, accounts: 1, writes: 1);
    }

    [Test]
    public void Confirm_KeepsQuestion_WhenServiceIsUnavailable()
    {
        // Arrange
        Map().Returns(new ServiceUnavailableError());
        var app = OpenConfirmation();

        // Act
        Confirm(app);

        // Assert
        app.Find("main .question [role=alert]").TextContent.ShouldContain("Service not available");
        app.Find("main .question h3").TextContent.ShouldBe(Question);
        AssertCalls(devices: 1, accounts: 1, writes: 1);
    }

    [Test]
    public void Confirm_FocusesQuestion_WhenServiceIsUnavailable()
    {
        // Arrange
        Map().Returns(new ServiceUnavailableError());
        var app = Open();
        Press(app, Remove);
        var title = (IElement)app.Find("main .question h3").Clone();

        // Act
        Confirm(app);

        // Assert
        AssertFocused(title, calls: 2);
    }

    [Test]
    public void Retry_SendsSameRequest_WhenUnlinkingFailed()
    {
        // Arrange
        Map().Returns(new ServiceUnavailableError(), new AccountMapped());
        var app = OpenConfirmation();
        Confirm(app);

        // Act
        Press(app, TryAgain);

        // Assert
        Context.DeviceClient.Received(2).MapAccount(Den.Id, MiaAccount.Id, null, CancellationToken.None);
        AssertCalls(devices: 1, accounts: 2, writes: 2);
        app.FindAll("main .question").ShouldBeEmpty();
    }

    [Test]
    public void Keep_ReadsAccountsAgain_WhenRemovalFailed()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount), Listed(MiaAccount with { ChildId = null }));
        Map().Returns(new ServiceUnavailableError());
        var app = OpenConfirmation();
        Confirm(app);

        // Act
        Press(app, Keep);

        // Assert
        AccountNames(app, NotManaged).ShouldBe(["mia"]);
        app.FindAll("main .question").ShouldBeEmpty();
        AssertCalls(devices: 1, accounts: 2, writes: 1);
    }

    private IRenderedComponent<App> OpenConfirmation()
    {
        var app = Open();
        Press(app, Remove);
        return app;
    }

    private static void Confirm(IRenderedComponent<App> app) => app.Find("main button.danger").Click();
}
