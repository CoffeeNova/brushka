using Brushka.Shared.Contracts.Policies;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Rules;
using Bunit;
using Microsoft.JSInterop;
using static Brushka.Web.Panel.UnitTests.RenderedPage;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public sealed class LimitFormTests : LimitFormTest
{
    private const string Cancel = "Cancel";
    private const string ZeroHint = "The device cannot be used on this day.";

    private static readonly string[] _everyDay =
    [
        "Monday",
        "Tuesday",
        "Wednesday",
        "Thursday",
        "Friday",
        "Saturday",
        "Sunday",
    ];

    [TestCase("?day=friday", "Friday", "1", "0")]
    [TestCase("?day=saturday", "Saturday", "", "")]
    [TestCase("?day=sunday", "Sunday", "0", "0")]
    [TestCase("", "Monday", "1", "0")]
    [TestCase("?day=someday", "Monday", "1", "0")]
    public void Open_ShowsLimitOfDay_WhenOpened(string query, string day, string hours, string minutes)
    {
        // Act
        var app = Open($"/rules/children/{Mia.Id}/devices/{Den.Id}{query}");

        // Assert
        app.Find("main h1").TextContent.ShouldBe("Den: limit");
        MainText(app).ShouldContain("Mia");
        ChosenDays(app).ShouldBe([day]);
        AssertTime(app, hours, minutes);
        AssertCalls(policies: 1, devices: 1);
    }

    [TestCase("friday", false)]
    [TestCase("saturday", true)]
    public void Open_DisablesTime_WhenDayIsUnlimited(string day, bool isUnlimited)
    {
        // Act
        var app = OpenForm(day);

        // Assert
        Field(app, NoLimit).HasAttribute("checked").ShouldBe(isUnlimited);
        Field(app, "Hours").HasAttribute("disabled").ShouldBe(isUnlimited);
        Field(app, "Minutes").HasAttribute("disabled").ShouldBe(isUnlimited);
    }

    [TestCase("friday", false)]
    [TestCase("saturday", false)]
    [TestCase("sunday", true)]
    public void Open_ShowsHint_WhenTimeIsZero(string day, bool isShown)
    {
        // Act
        var app = OpenForm(day);

        // Assert
        MainText(app).Contains(ZeroHint, StringComparison.Ordinal).ShouldBe(isShown);
    }

    [Test]
    public void SelectAll_TurnsOnEveryDay_WhenPressed()
    {
        // Arrange
        var app = OpenForm("monday");

        // Act
        Press(app, "Select all days");

        // Assert
        ChosenDays(app).ShouldBe(_everyDay);
    }

    [Test]
    public void ToggleDay_KeepsTime_WhenOtherDayIsAdded()
    {
        // Arrange
        var app = OpenForm("monday");
        TypeTime(app, "1", "15");

        // Act
        ToggleDay(app, "Saturday");

        // Assert
        ChosenDays(app).ShouldBe(["Monday", "Saturday"]);
        AssertTime(app, "1", "15");
    }

    [Test]
    public void NoLimit_KeepsInput_WhenTurnedOnAndOff()
    {
        // Arrange
        var app = OpenForm("monday");
        TypeTime(app, "1", "15");
        Field(app, NoLimit).Change(true);

        // Act
        Field(app, NoLimit).Change(false);

        // Assert
        AssertTime(app, "1", "15");
        Field(app, "Hours").HasAttribute("disabled").ShouldBeFalse();
    }

    [TestCase("", "", "Enter the time or choose \"No limit\".")]
    [TestCase("1.5", "0", "Use whole numbers: hours from 0 to 24, minutes from 0 to 59.")]
    [TestCase("24", "1", "A day has at most 24 hours.")]
    public void Submit_SendsNothing_WhenTimeIsRefused(string hours, string minutes, string expected)
    {
        // Arrange
        var app = OpenForm("monday");
        TypeTime(app, hours, minutes);

        // Act
        Submit(app);

        // Assert
        AlertText(app).ShouldBe(expected);
        AssertCalls(policies: 1, devices: 1, saves: 0);
    }

    [Test]
    public void Submit_SendsNothing_WhenNoDayIsChosen()
    {
        // Arrange
        var app = OpenForm("monday");
        ToggleDay(app, "Monday");

        // Act
        Submit(app);

        // Assert
        AlertText(app).ShouldBe("Choose at least one day.");
        AssertCalls(policies: 1, devices: 1, saves: 0);
    }

    [Test]
    public void Submit_SendsWholePolicy_WhenDaysAreChosen()
    {
        // Arrange
        var app = OpenForm("monday");
        ToggleDay(app, "Tuesday");
        TypeTime(app, "1", "15");

        // Act
        Submit(app);

        // Assert
        var (policy, tag) = SentPolicies().ShouldHaveSingleItem();
        tag.ShouldBe(Tag);
        policy.Shared.ShouldBe(Policy.Shared);
        policy.Devices.ShouldBe([
            new DeviceLimitsRequest(Laptop.Id, LaptopLimits.Limits),
            new DeviceLimitsRequest(Den.Id, new WeekdayLimits(75, 75, 60, 60, 60, null, 0)),
        ]);
    }

    [Test]
    public void Submit_LiftsLimit_WhenNoLimitIsChosen()
    {
        // Arrange
        var app = OpenForm("monday");
        Field(app, NoLimit).Change(true);

        // Act
        Submit(app);

        // Assert
        SentPolicies().Single().Policy.Devices[1].Limits.ShouldBe(new WeekdayLimits(null, 60, 60, 60, 60, null, 0));
    }

    [Test]
    public void Submit_GoesBack_WhenOpenedFromDay()
    {
        // Arrange
        var app = OpenFormFromLimits("monday");
        var visited = Context.Navigation.History.Count;

        // Act
        Submit(app);

        // Assert
        Context.JSInterop.VerifyInvoke(BackCall);
        Context.Navigation.History.Count.ShouldBe(visited);
        SavedLimit.Take(Mia.Id).ShouldBe(Den.Id);
    }

    [Test]
    public void Submit_OpensLimitsWithMessage_WhenOpenedDirectly()
    {
        // Arrange
        var app = OpenForm("monday");

        // Act
        Submit(app);

        // Assert
        Context.AssertReplacedBy(LimitsAddress(Den));
        Context.JSInterop.VerifyNotInvoke(BackCall);
        MainText(app).ShouldContain(SavedMessage);
    }

    [Test]
    public void Cancel_GoesBack_WhenOpenedFromDay()
    {
        // Arrange
        var app = OpenFormFromLimits("monday");

        // Act
        Press(app, Cancel);

        // Assert
        Context.JSInterop.VerifyInvoke(BackCall);
        SavedLimit.Take(Mia.Id).ShouldBeNull();
        SentPolicies().ShouldBeEmpty();
    }

    [Test]
    public void Cancel_OpensLimits_WhenOpenedDirectly()
    {
        // Arrange
        var app = OpenForm("monday");

        // Act
        Press(app, Cancel);

        // Assert
        Context.AssertReplacedBy(LimitsAddress(Den));
        MainText(app).ShouldNotContain(SavedMessage);
        SentPolicies().ShouldBeEmpty();
    }

    [Test]
    public void Cancel_GoesBackOnce_WhenPressedTwice()
    {
        // Arrange
        var app = OpenFormFromLimits("monday");
        var cancel = Button(app, Cancel);
        cancel.Click();

        // Act
        cancel.Click();

        // Assert
        Context.JSInterop.VerifyInvoke(BackCall, calledTimes: 1);
    }

    [Test]
    public void Cancel_OpensLimits_WhenBrowserRefusesToGoBack()
    {
        // Arrange
        Context.JSInterop.SetupVoid(BackCall).SetException(new JSException("No."));
        var app = OpenFormFromLimits("monday");

        // Act
        Press(app, Cancel);

        // Assert
        Context.AssertReplacedBy(LimitsAddress(Den));
    }

    [Test]
    public void Submit_SendsOnce_WhenPressedTwice()
    {
        // Arrange
        Save().Returns(new TaskCompletionSource<SavePolicyResult>().Task);
        var app = OpenForm("monday");
        Submit(app);

        // Act
        Submit(app);

        // Assert
        SentPolicies().ShouldHaveSingleItem();
        app.FindAll("main form > fieldset[disabled]").ShouldHaveSingleItem();
        app.FindAll("main form > :not(fieldset)").ShouldBeEmpty();
        Button(app, "Saving").ShouldNotBeNull();
    }

    [Test]
    public void Submit_KeepsLimitsOfDevice_WhenDeviceIsNotListed()
    {
        // Arrange
        SetDevices(Den);
        var app = OpenForm("monday");
        TypeTime(app, "1", "15");

        // Act
        Submit(app);

        // Assert
        var policy = SentPolicies().ShouldHaveSingleItem().Policy;
        policy.Devices.Count.ShouldBe(2);
        policy.Devices[0].ShouldBe(new DeviceLimitsRequest(Laptop.Id, LaptopLimits.Limits));
    }

    [Test]
    public void Cancel_ShowsNoSaving_WhenFormCloses()
    {
        // Arrange
        Context.JSInterop.SetupVoid(BackCall);
        var app = OpenFormFromLimits("monday");

        // Act
        Press(app, "Cancel");

        // Assert
        app.Find("main button[type=submit]").TextContent.ShouldBe(SaveLabel);
    }

    [Test]
    public void Open_FocusesTitle_WhenLimitsAreLoaded()
    {
        // Act
        var app = OpenForm("monday");

        // Assert
        app.Find("main h1").GetAttribute("tabindex").ShouldBe("-1");
        Context.JSInterop.VerifyFocusAsyncInvoke();
    }

    [Test]
    public void Submit_ChangesNothing_WhenParentLeft()
    {
        // Arrange
        var answer = new TaskCompletionSource<SavePolicyResult>();
        Save().Returns(answer.Task);
        var app = OpenFormFromLimits("monday");
        Submit(app);
        Navigate(app, PanelContext.UnknownAddress);

        // Act
        app.InvokeAsync(() => answer.SetResult(new PolicySaved()));

        // Assert
        Context.Navigation.Uri.ShouldEndWith(PanelContext.UnknownAddress);
        Context.JSInterop.VerifyNotInvoke(BackCall);
        SavedLimit.Take(Mia.Id).ShouldBeNull();
    }

    [Test]
    public void Submit_IsNotCancelled_WhenParentLeft()
    {
        // Arrange
        Save().Returns(new TaskCompletionSource<SavePolicyResult>().Task);
        var app = OpenForm("monday");
        Submit(app);

        // Act
        Navigate(app, PanelContext.UnknownAddress);

        // Assert
        Context.RulesClient.Received(1).SavePolicy(Mia.Id, Arg.Any<ChildPolicyRequest>(), Tag, CancellationToken.None);
    }

    [Test]
    public void Open_SaysDeviceIsNotUsed_WhenPolicyLacksIt()
    {
        // Arrange
        SetPolicy(new PolicyRead(Policy with { Devices = [LaptopLimits] }, Tag));

        // Act
        var app = OpenForm("monday");

        // Assert
        AssertDeviceIsNotUsed(app);
    }

    [Test]
    public void Open_SaysDeviceIsNotUsed_WhenListLacksIt()
    {
        // Arrange
        SetDevices(Laptop);

        // Act
        var app = OpenForm("monday");

        // Assert
        AssertDeviceIsNotUsed(app);
    }

    [Test]
    public void Open_SaysProfileIsGone_WhenApiDoesNotFindIt()
    {
        // Arrange
        SetPolicy(new ChildNotFoundError());

        // Act
        var app = OpenForm("monday");

        // Assert
        AssertProfileIsGone(app, reports: 1);
    }

    [Test]
    public void Open_SaysProfileIsGone_WhenChildIsUnknown()
    {
        // Act
        var app = Open($"/rules/children/{Guid.NewGuid()}/devices/{Den.Id}");

        // Assert
        AssertProfileIsGone(app, reports: 0);
        AssertCalls(policies: 0, devices: 0);
    }

    [Test]
    public void Retry_LoadsForm_WhenPolicyWasUnavailable()
    {
        // Arrange
        SetPolicy(new ServiceUnavailableError(), new PolicyRead(Policy, Tag));
        var app = OpenForm("friday");

        // Act
        Press(app, TryAgain);

        // Assert
        AssertLoadedAgain(app);
    }

    [Test]
    public void Retry_LoadsForm_WhenListWasUnavailable()
    {
        // Arrange
        SetDevices(new ServiceUnavailableError(), new DevicesListed([Laptop, Den]));
        var app = OpenForm("friday");

        // Act
        Press(app, TryAgain);

        // Assert
        AssertLoadedAgain(app);
    }

    [Test]
    public void Open_ShowsNothing_WhenSessionIsLost()
    {
        // Arrange
        SetPolicy(new SessionLostError());

        // Act
        var app = OpenForm("monday");

        // Assert
        AssertShowsNothing(app);
    }

    [Test]
    public void Open_OpensFamily_WhenParentHasNoFamily()
    {
        // Arrange
        Context.SetFamily(new NoFamilyYet());

        // Act
        OpenForm("monday");

        // Assert
        Context.AssertReplacedBy("/family");
    }

    [Test]
    public void Open_ShowsText_WhenNamesHoldMarkup()
    {
        // Arrange
        Context.SetFamily(Family with { Children = [Mia with { DisplayName = "<b>Mia</b>" }] });
        SetDevices(Den with { Name = "<b>Den</b>" });

        // Act
        var app = OpenForm("monday");

        // Assert
        app.Find("main h1").TextContent.ShouldBe("<b>Den</b>: limit");
        MainText(app).ShouldContain("<b>Mia</b>");
        app.FindAll("main b").ShouldBeEmpty();
    }

    private static void AssertDeviceIsNotUsed(IRenderedComponent<App> app)
    {
        app.Find("main h1").TextContent.ShouldBe("The child no longer uses this device.");
        app.FindAll($"main a[href='{LimitsAddress(Mia.Id)}']").ShouldHaveSingleItem();
        app.FindAll("main form").ShouldBeEmpty();
    }

    private void AssertLoadedAgain(IRenderedComponent<App> app)
    {
        ChosenDays(app).ShouldBe(["Friday"]);
        AssertTime(app, "1", "0");
        AssertCalls(policies: 2, devices: 2);
    }
}
