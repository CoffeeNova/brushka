using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Rules;
using Bunit;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public sealed class ChildLimitsScreenTests : RulesTest
{
    private static readonly string[] _denWeek =
    [
        "Monday: 1 h",
        "Tuesday: 1 h",
        "Wednesday: 1 h",
        "Thursday: 1 h",
        "Friday: 1 h",
        "Saturday: No limit",
        "Sunday: Not allowed",
    ];

    [TestCase("")]
    [TestCase("?device=11111111-1111-1111-1111-111111111111")]
    [TestCase("?device=nonsense")]
    public void Open_ShowsFirstDevice_WhenAddressNamesNone(string query)
    {
        // Act
        var app = Open(LimitsAddress(Mia.Id) + query);

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Mia");
        ChosenDevice(app).ShouldBe("Laptop");
        var text = MainText(app);
        text.ShouldContain("1 h 10 min left today");
        text.ShouldContain("Used today: 50 min");
        text.ShouldContain("Last contact: today, 14:30");
        text.ShouldContain("Used today on all devices: 1 h 10 min");
    }

    [Test]
    public void Open_ShowsNamedDevice_WhenAddressHasIt()
    {
        // Act
        var app = Open(LimitsAddress(Den));

        // Assert
        ChosenDevice(app).ShouldBe("Den");
        Week(app).ShouldBe(_denWeek);
        string[] days = ["monday", "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday"];
        app.FindAll("main .week a")
            .Select(link => link.GetAttribute("href"))
            .ShouldBe(days.Select(day => FormAddress(Den, day)));
    }

    [Test]
    public void Open_OrdersDevicesAsListed_WhenPolicyHasOtherOrder()
    {
        // Arrange
        SetDevices(Den, Laptop);

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        DeviceNames(app).ShouldBe(["Den", "Laptop"]);
        ChosenDevice(app).ShouldBe("Den");
    }

    [Test]
    public void Switch_ShowsOtherDevice_WhenPressed()
    {
        // Arrange
        var app = Open(LimitsAddress(Mia.Id));

        // Act
        Press(app, "Den");

        // Assert
        Context.AssertReplacedBy(LimitsAddress(Den));
        ChosenDevice(app).ShouldBe("Den");
        Week(app).ShouldBe(_denWeek);
        MainText(app).ShouldContain("40 min left today");
        AssertCalls(policies: 1, devices: 1, statuses: 1);
    }

    [Test]
    public void Open_ShowsNoSwitchAndTotal_WhenChildHasOneDevice()
    {
        // Arrange
        SetPolicy(new PolicyRead(Policy with { Devices = [DenLimits] }, Tag));

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        app.Find("main h2").TextContent.ShouldBe("Den");
        app.FindAll("main button").ShouldBeEmpty();
        MainText(app).ShouldNotContain("on all devices");
    }

    [Test]
    public void Open_MarksDayOfFamily_WhenBrowserHasOtherDate()
    {
        // Arrange
        SetStatus(Status with { LocalDate = new DateOnly(2027, 1, 1) });

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        var today = app.FindAll("main .week [aria-current=date]").ShouldHaveSingleItem();
        today.TextContent.ShouldContain("Friday");
        today.TextContent.ShouldContain("today");
    }

    [TestCase(null, "No limit today")]
    [TestCase(0, "No time left today")]
    public void Open_SaysWhatIsLeft_WhenThereIsNoDuration(int? left, string expected)
    {
        // Arrange
        SetStatus(Status with { Devices = [NewStatus(Laptop.Id, 30, left)] });

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        MainText(app).ShouldContain(expected);
        MainText(app).ShouldContain("Used today: less than a minute");
    }

    [Test]
    public void Open_KeepsLimits_WhenStatusIsUnavailable()
    {
        // Arrange
        SetStatus(new ServiceUnavailableError());

        // Act
        var app = Open(LimitsAddress(Den));

        // Assert
        Week(app).ShouldBe(_denWeek);
        app.FindAll("main [aria-current]").ShouldBeEmpty();
        app.FindAll("main [role=alert]").ShouldHaveSingleItem();
        MainText(app).ShouldContain("Last contact: today, 14:15");
    }

    [Test]
    public void Open_ShowsLimits_WhenStatusIsLoading()
    {
        // Arrange
        var pending = new TaskCompletionSource<GetStatusResult>();
        Context.RulesClient.GetStatus(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(pending.Task);

        // Act
        var app = Open(LimitsAddress(Den));

        // Assert
        Week(app).ShouldBe(_denWeek);
        app.Find("main [role=status]").TextContent.ShouldBe("Loading");
    }

    [Test]
    public void RetryStatus_LoadsOnlyStatus_WhenPressed()
    {
        // Arrange
        SetStatus(new ServiceUnavailableError(), Status);
        var app = Open(LimitsAddress(Mia.Id));

        // Act
        Press(app, TryAgain);

        // Assert
        MainText(app).ShouldContain("1 h 10 min left today");
        AssertCalls(policies: 1, devices: 1, statuses: 2);
    }

    [Test]
    public void Open_SaysTimeIsUnknown_WhenStatusLacksDevice()
    {
        // Arrange
        SetStatus(Status with { Devices = [NewStatus(Laptop.Id, 3000, 4200)] });

        // Act
        var app = Open(LimitsAddress(Den));

        // Assert
        MainText(app).ShouldContain("Today's time is not known.");
        MainText(app).ShouldNotContain("left today");
    }

    [Test]
    public void Open_HidesDevice_WhenListLacksIt()
    {
        // Arrange
        SetDevices(Den);

        // Act
        var app = Open(LimitsAddress(Laptop));

        // Assert
        app.Find("main h2").TextContent.ShouldBe("Den");
        app.FindAll("main button").ShouldBeEmpty();
    }

    [Test]
    public void Open_LinksToDevices_WhenChildHasNone()
    {
        // Arrange
        SetPolicy(new PolicyRead(Policy with { Devices = [] }, Tag));

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        AssertLeadsToDevices(app);
    }

    [Test]
    public void Open_LinksToDevices_WhenListLacksAll()
    {
        // Arrange
        SetDevices();

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        AssertLeadsToDevices(app);
    }

    [Test]
    public void Retry_LoadsEverything_WhenPolicyWasUnavailable()
    {
        // Arrange
        SetPolicy(new ServiceUnavailableError(), new PolicyRead(Policy, Tag));
        var app = Open(LimitsAddress(Den));

        // Act
        Press(app, TryAgain);

        // Assert
        AssertLoadedAgain(app);
    }

    [Test]
    public void Retry_LoadsEverything_WhenListWasUnavailable()
    {
        // Arrange
        SetDevices(new ServiceUnavailableError(), new DevicesListed([Laptop, Den]));
        var app = Open(LimitsAddress(Den));

        // Act
        Press(app, TryAgain);

        // Assert
        AssertLoadedAgain(app);
    }

    [Test]
    public void Open_SaysProfileIsGone_WhenChildIsUnknown()
    {
        // Act
        var app = Open(LimitsAddress(Guid.NewGuid()));

        // Assert
        AssertProfileIsGone(app, reports: 0);
        AssertCalls(policies: 0, devices: 0);
    }

    [Test]
    public void Open_SaysProfileIsGone_WhenApiFindsNoPolicy()
    {
        // Arrange
        SetPolicy(new ChildNotFoundError());
        SetStatus(new ChildNotFoundError());

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        AssertProfileIsGone(app, reports: 1);
    }

    [Test]
    public void Open_SaysProfileIsGone_WhenApiFindsNoStatus()
    {
        // Arrange
        SetStatus(new ChildNotFoundError());

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        AssertProfileIsGone(app, reports: 1);
    }

    [Test]
    public void Open_LinksToChildren_WhenFamilyHasSeveral()
    {
        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        app.Find("main a[href='/rules']").TextContent.ShouldBe("All children");
    }

    [Test]
    public void Open_HidesWayBack_WhenItIsTheOnlyChild()
    {
        // Arrange
        Context.SetFamily(Family with { Children = [Mia] });

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        app.FindAll("main a[href='/rules']").ShouldBeEmpty();
    }

    [Test]
    public void Open_ShowsSavedMessage_WhenLimitWasSaved()
    {
        // Arrange
        SavedLimit.Report(Mia.Id, Den.Id);

        // Act
        var app = Open(LimitsAddress(Den));

        // Assert
        app.Find("main [role=status]").TextContent.ShouldBe(SavedMessage);
    }

    [Test]
    public void Open_ShowsSavedMessage_WhenAddressNamesNoDevice()
    {
        // Arrange
        SavedLimit.Report(Mia.Id, Laptop.Id);

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        MainText(app).ShouldContain(SavedMessage);
    }

    [Test]
    public void Open_ShowsNoMessage_WhenItWasShownBefore()
    {
        // Arrange
        SavedLimit.Report(Mia.Id, Den.Id);
        var app = Open(LimitsAddress(Den));
        Navigate(app, PanelContext.UnknownAddress);

        // Act
        Navigate(app, LimitsAddress(Den));

        // Assert
        Week(app).ShouldBe(_denWeek);
        MainText(app).ShouldNotContain(SavedMessage);
    }

    [Test]
    public void Open_ShowsNoMessage_WhenOtherChildWasSaved()
    {
        // Arrange
        SavedLimit.Report(Adam.Id, Den.Id);

        // Act
        var app = Open(LimitsAddress(Den));

        // Assert
        MainText(app).ShouldNotContain(SavedMessage);
    }

    [Test]
    public void Open_ShowsNoMessage_WhenOtherDeviceWasSaved()
    {
        // Arrange
        SavedLimit.Report(Mia.Id, Den.Id);

        // Act
        var app = Open(LimitsAddress(Laptop));

        // Assert
        MainText(app).ShouldNotContain(SavedMessage);
    }

    [Test]
    public void Switch_ShowsNoMessage_WhenOtherDeviceWasSaved()
    {
        // Arrange
        SavedLimit.Report(Mia.Id, Den.Id);
        var app = Open(LimitsAddress(Laptop));

        // Act
        Press(app, "Den");

        // Assert
        ChosenDevice(app).ShouldBe("Den");
        MainText(app).ShouldNotContain(SavedMessage);
    }

    [Test]
    public void Switch_HidesMessage_WhenPressed()
    {
        // Arrange
        SavedLimit.Report(Mia.Id, Den.Id);
        var app = Open(LimitsAddress(Den));
        Press(app, "Laptop");

        // Act
        Press(app, "Den");

        // Assert
        ChosenDevice(app).ShouldBe("Den");
        MainText(app).ShouldNotContain(SavedMessage);
    }

    [Test]
    public void PressDay_MarksHistoryEntry_WhenFormOpens()
    {
        // Arrange
        var app = Open(LimitsAddress(Den));

        // Act
        app.FindAll("main .week a")[4].Click();

        // Assert
        var newest = Context.Navigation.History.First();
        newest.Uri.ShouldBe(FormAddress(Den, "friday"));
        newest.Options.ReplaceHistoryEntry.ShouldBeFalse();
        newest.Options.HistoryEntryState.ShouldBe(LimitFormEntry.OpenedFromLimits);
    }

    [Test]
    public void Open_ShowsOtherChild_WhenOnlyTheIdChanges()
    {
        // Arrange
        var late = new TaskCompletionSource<GetPolicyResult>();
        Context.RulesClient.GetPolicy(Mia.Id, Arg.Any<CancellationToken>()).Returns(late.Task);
        var app = Open(LimitsAddress(Mia.Id));
        Navigate(app, LimitsAddress(Adam.Id));

        // Act
        app.InvokeAsync(() => late.SetResult(new ChildNotFoundError()));

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Adam");
        ChosenDevice(app).ShouldBe("Laptop");
        Context.ParentFamily.DidNotReceive().ReportChange();
    }

    [Test]
    public void Open_ShowsNothing_WhenSessionIsLost()
    {
        // Arrange
        SetPolicy(new SessionLostError());

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        AssertShowsNothing(app);
    }

    [Test]
    public void Open_OpensFamily_WhenParentHasNoFamily()
    {
        // Arrange
        Context.SetFamily(new NoFamilyYet());

        // Act
        Open(LimitsAddress(Mia.Id));

        // Assert
        Context.AssertReplacedBy("/family");
    }

    [Test]
    public void Open_ShowsText_WhenNamesHoldMarkup()
    {
        // Arrange
        Context.SetFamily(Family with { Children = [Mia with { DisplayName = "<b>Mia</b>" }] });
        SetDevices(Laptop with { Name = "<b>Laptop</b>" }, Den);

        // Act
        var app = Open(LimitsAddress(Mia.Id));

        // Assert
        app.Find("main h1").TextContent.ShouldBe("<b>Mia</b>");
        ChosenDevice(app).ShouldBe("<b>Laptop</b>");
        app.FindAll("main b").ShouldBeEmpty();
    }

    private void AssertLoadedAgain(IRenderedComponent<App> app)
    {
        Week(app).ShouldBe(_denWeek);
        app.FindAll("main [role=alert]").ShouldBeEmpty();
        AssertCalls(policies: 2, devices: 2, statuses: 2);
    }

    private static void AssertLeadsToDevices(IRenderedComponent<App> app)
    {
        MainText(app).ShouldContain("To set a limit, first choose which device the child uses.");
        app.FindAll("main a[href='/devices']").ShouldHaveSingleItem();
        app.FindAll("main .week").ShouldBeEmpty();
    }

    private static string[] DeviceNames(IRenderedComponent<App> app) =>
        [.. app.FindAll("main [role=group] button").Select(button => button.TextContent.Trim())];

    private static string ChosenDevice(IRenderedComponent<App> app) =>
        app.Find("main [role=group] button[aria-pressed=true]").TextContent.Trim();

    private static string[] Week(IRenderedComponent<App> app) =>
        [
            .. app.FindAll("main .week a")
                .Select(link =>
                    $"{link.QuerySelector(".day")!.TextContent.Trim()}: {link.QuerySelector(".limit")!.TextContent.Trim()}"
                ),
        ];
}
