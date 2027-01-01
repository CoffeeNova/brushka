using AngleSharp.Dom;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Devices;
using Bunit;
using static Brushka.Web.Panel.UnitTests.Features.Devices.DevicePages;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class DeviceScreenTests : DeviceScreenTest
{
    private const string Gone = "This device is no longer in your family.";

    [Test]
    public void Open_ShowsLastContactAndWayBack_WhenDeviceIsFound()
    {
        // Arrange
        Device().Returns(Den with { LastSyncAt = Context.Clock.GetUtcNow() });

        // Act
        var app = Open();

        // Assert
        MainText(app).ShouldContain("Last contact: today, 14:35");
        app.FindAll("main a[href='/devices']").ShouldHaveSingleItem();
    }

    [Test]
    public void Open_GroupsAccountsByChild_WhenDeviceReportedThem()
    {
        // Act
        var app = Open();

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Den");
        SectionNames(app).ShouldBe(["Mia", "Adam", NotManaged]);
        AccountNames(app, "Mia").ShouldBe(["mia"]);
        ButtonsOf(app, "Mia").ShouldBe([Remove, Add]);
        AccountNames(app, "Adam").ShouldBeEmpty();
        Section(app, "Adam").TextContent.ShouldContain("Does not use this device.");
        ButtonsOf(app, "Adam").ShouldBe([Add]);
        AccountNames(app, NotManaged).ShouldBe(["Dad", Unnamed]);
        Section(app, NotManaged).TextContent.ShouldContain("Brushka does not limit the time in these accounts.");
        Context.DeviceClient.Received(1).GetDevice(Den.Id, Arg.Any<CancellationToken>());
        Context.DeviceClient.Received(1).ListAccounts(Den.Id, Arg.Any<CancellationToken>());
    }

    [Test]
    public void Open_ListsEveryAccount_WhenChildHasSeveral()
    {
        // Arrange
        string[] free = [.. Enumerable.Range(1, 8).Select(number => $"free {number}")];
        SetAccounts(Listed([MiaAccount, NewAccount("mia 2", Mia.Id), .. free.Select(name => NewAccount(name))]));

        // Act
        var app = Open();

        // Assert
        AccountNames(app, "Mia").ShouldBe(["mia", "mia 2"]);
        AccountNames(app, "Adam").ShouldBeEmpty();
        AccountNames(app, NotManaged).ShouldBe(free);
    }

    [Test]
    public void Open_MarksAdmins_WhenChildAndFreeAccountsHaveRights()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount with { IsAdmin = true }, NewAccount("mia 2", Mia.Id), Dad, NoName));

        // Act
        var app = Open();

        // Assert
        AdminNames(app, "Mia").ShouldBe(["mia"]);
        AdminNames(app, NotManaged).ShouldBe(["Dad"]);
        app.FindAll("main .badge").Select(badge => badge.TextContent).ShouldBe(["Admin", "Admin"]);
    }

    [Test]
    public void Open_HidesAdd_WhenNoAccountIsFree()
    {
        // Arrange
        SetAccounts(Listed(MiaAccount));

        // Act
        var app = Open();

        // Assert
        SectionNames(app).ShouldBe(["Mia", "Adam"]);
        MainText(app).ShouldNotContain(Add);
    }

    [Test]
    public void Open_OffersCheckAgain_WhenNoAccountIsReported()
    {
        // Arrange
        SetAccounts(Listed());

        // Act
        var app = Open();

        // Assert
        MainText(app).ShouldContain("The device has not reported its accounts yet.");
        MainText(app).ShouldContain("Check that it is turned on and connected to the internet.");
        Button(app, CheckAgain).ShouldNotBeNull();
        SectionNames(app).ShouldBeEmpty();
    }

    [Test]
    public void CheckAgain_ShowsAccounts_WhenDeviceReportedThem()
    {
        // Arrange
        SetAccounts(Listed(), Listed(MiaAccount));
        var app = Open();

        // Act
        Press(app, CheckAgain);

        // Assert
        AccountNames(app, "Mia").ShouldBe(["mia"]);
        AssertCalls(devices: 2, accounts: 2, writes: 0);
    }

    [Test]
    public void CheckAgain_KeepsButton_WhenAnswerIsPending()
    {
        // Arrange
        Accounts()
            .Returns(
                Task.FromResult<ListAccountsResult>(Listed()),
                new TaskCompletionSource<ListAccountsResult>().Task
            );
        var app = Open();

        // Act
        Press(app, CheckAgain);

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Den");
        Button(app, CheckAgain).GetAttribute("aria-disabled").ShouldBe("true");
        app.FindAll("main [role=status]").ShouldBeEmpty();
    }

    [Test]
    public void CheckAgain_ReadsOnce_WhenPressedTwice()
    {
        // Arrange
        Accounts()
            .Returns(
                Task.FromResult<ListAccountsResult>(Listed()),
                new TaskCompletionSource<ListAccountsResult>().Task
            );
        var app = Open();
        Press(app, CheckAgain);

        // Act
        Press(app, CheckAgain);

        // Assert
        AssertCalls(devices: 2, accounts: 2, writes: 0);
    }

    [Test]
    public void CheckAgain_FocusesDeviceName_WhenAccountsAppear()
    {
        // Arrange
        SetAccounts(Listed(), Listed(MiaAccount));
        var app = Open();
        var name = (IElement)app.Find("main h1").Clone();

        // Act
        Press(app, CheckAgain);

        // Assert
        AssertFocused(name, calls: 1);
    }

    [Test]
    public void Open_LinksToFamily_WhenThereAreNoChildren()
    {
        // Arrange
        Context.SetFamily(Family with { Children = [] });
        SetAccounts(Listed(Dad));

        // Act
        var app = Open();

        // Assert
        MainText(app).ShouldContain("Add a child first to choose which account they use.");
        app.FindAll("main a[href='/family']").ShouldHaveSingleItem();
        SectionNames(app).ShouldBe([NotManaged]);
        AccountNames(app, NotManaged).ShouldBe(["Dad"]);
    }

    [Test]
    public void Open_SaysDeviceIsGone_WhenDeviceIsNotFound()
    {
        // Arrange
        Device().Returns(new DeviceNotFoundError());

        // Act
        var app = Open();

        // Assert
        AssertGone(app);
    }

    [Test]
    public void Open_SaysDeviceIsGone_WhenAccountsAreNotFound()
    {
        // Arrange
        SetAccounts(new DeviceNotFoundError());

        // Act
        var app = Open();

        // Assert
        AssertGone(app);
    }

    [Test]
    public void Retry_LoadsBoth_WhenDeviceReadWasUnavailable()
    {
        // Arrange
        Device().Returns(new ServiceUnavailableError(), Den);
        var app = Open();

        // Act
        Press(app, TryAgain);

        // Assert
        AssertLoadedAgain(app);
    }

    [Test]
    public void Retry_LoadsBoth_WhenAccountsReadWasUnavailable()
    {
        // Arrange
        SetAccounts(new ServiceUnavailableError(), Listed(MiaAccount));
        var app = Open();

        // Act
        Press(app, TryAgain);

        // Assert
        AssertLoadedAgain(app);
    }

    [Test]
    public void Open_LoadsFamilyOnce_WhenAccountNamesUnknownChild()
    {
        // Arrange
        var max = new FamilyChildResponse(Guid.NewGuid(), "Max");
        Context.SetFamily(Family, Family with { Children = [Mia, Adam, max] });
        SetAccounts(Listed(MiaAccount, NewAccount("max", max.Id)));

        // Act
        var app = Open();

        // Assert
        Context.ParentFamily.Received(1).ReportChange();
        SectionNames(app).ShouldBe(["Mia", "Adam", "Max"]);
        AccountNames(app, "Max").ShouldBe(["max"]);
    }

    [Test]
    public void Open_ShowsNoAccounts_WhenFamilyIsLoadedAgain()
    {
        // Arrange
        Context
            .ParentFamily.Get(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ParentFamilyResult>(Family), new TaskCompletionSource<ParentFamilyResult>().Task);
        SetAccounts(Listed(NewAccount("max", Guid.NewGuid())));

        // Act
        var app = Open();

        // Assert
        app.Find("main [role=status]").TextContent.ShouldBe("Loading");
        MainText(app).ShouldNotContain("max");
    }

    [Test]
    public void Open_ShowsAccountAsNotManaged_WhenChildStaysUnknown()
    {
        // Arrange
        SetAccounts(Listed(NewAccount("max", Guid.NewGuid())));

        // Act
        var app = Open();

        // Assert
        AccountNames(app, NotManaged).ShouldBe(["max"]);
        Context.ParentFamily.Received(1).ReportChange();
        AssertCalls(devices: 1, accounts: 1, writes: 0);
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
        Device().Returns(new SessionLostError());

        // Act
        var app = Open();

        // Assert
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        app.FindAll("main [role=status]").ShouldBeEmpty();
        SectionNames(app).ShouldBeEmpty();
    }

    [Test]
    public void Open_ShowsText_WhenNamesHoldMarkup()
    {
        // Arrange
        var child = Mia with { DisplayName = "<b>Mia</b>" };
        Context.SetFamily(Family with { Children = [child] });
        Device().Returns(NewDevice("<b>Den</b>"));
        SetAccounts(Listed(NewAccount("<b>mia</b>", child.Id)));

        // Act
        var app = Open();

        // Assert
        app.Find("main h1").TextContent.ShouldBe("<b>Den</b>");
        AccountNames(app, "<b>Mia</b>").ShouldBe(["<b>mia</b>"]);
        app.FindAll("main b").ShouldBeEmpty();
    }

    private static void AssertGone(IRenderedComponent<App> app)
    {
        app.Find("main h1").TextContent.ShouldBe(Gone);
        app.FindAll("main a[href='/devices']").ShouldHaveSingleItem();
        SectionNames(app).ShouldBeEmpty();
    }

    private void AssertLoadedAgain(IRenderedComponent<App> app)
    {
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        AccountNames(app, "Mia").ShouldBe(["mia"]);
        AssertCalls(devices: 2, accounts: 2, writes: 0);
    }

    private static string[] ButtonsOf(IRenderedComponent<App> app, string heading) =>
        [.. Section(app, heading).QuerySelectorAll("button").Select(button => button.TextContent.Trim())];

    private static string[] AdminNames(IRenderedComponent<App> app, string heading) =>
        [
            .. Section(app, heading)
                .QuerySelectorAll(".accounts li")
                .Where(account => account.QuerySelector(".badge") is not null)
                .Select(account => account.QuerySelector(".name")!.TextContent),
        ];
}
