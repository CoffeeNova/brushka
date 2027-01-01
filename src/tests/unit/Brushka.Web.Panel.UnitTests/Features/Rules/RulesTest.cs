using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Families;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Contracts.Usage;
using Brushka.Web.Panel.Features.Rules;
using Brushka.Web.Panel.Session;
using Bunit;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

[SetUICulture("en")]
[SetCulture("en-GB")]
public abstract class RulesTest
{
    private protected const string Tag = "\"3.abc\"";
    private protected const string TryAgain = "Try again";
    private protected const string ProfileGone = "This profile no longer exists.";
    private protected const string SavedMessage = "Saved. The device applies the limit when it is in contact.";

    private protected static readonly FamilyChildResponse Mia = new(Guid.NewGuid(), "Mia");
    private protected static readonly FamilyChildResponse Adam = new(Guid.NewGuid(), "Adam");
    private protected static readonly FamilyResponse Family = new(
        Guid.NewGuid(),
        "Smith",
        "Europe/Berlin",
        [],
        [Mia, Adam]
    );

    private protected static readonly DeviceResponse Laptop = NewDevice("Laptop", 5);
    private protected static readonly DeviceResponse Den = NewDevice("Den", 20);

    private protected static readonly DeviceLimitsResponse LaptopLimits = new(
        Laptop.Id,
        new WeekdayLimits(120, 120, 120, 120, 120, 120, 120)
    );
    private protected static readonly DeviceLimitsResponse DenLimits = new(
        Den.Id,
        new WeekdayLimits(60, 60, 60, 60, 60, null, 0)
    );
    private protected static readonly ChildPolicyResponse Policy = new(
        new WeekdayLimits(300, 300, 300, 300, 300, 300, 300),
        [LaptopLimits, DenLimits]
    );

    private protected static readonly ChildStatusResponse Status = new(
        new DateOnly(2026, 12, 31),
        4200,
        [NewStatus(Laptop.Id, 3000, 4200), NewStatus(Den.Id, 1200, 2400)]
    );

    private protected PanelContext Context { get; private set; }

    private protected ISavedLimit SavedLimit => Context.Services.GetRequiredService<ISavedLimit>();

    [SetUp]
    public void CreateContext()
    {
        Context = new PanelContext();
        Context.SetFamily(Family);
        SetPolicy(new PolicyRead(Policy, Tag));
        SetStatus(Status);
        SetDevices(Laptop, Den);
        Save().Returns(new PolicySaved());
    }

    [TearDown]
    public async Task DisposeContext() => await Context.DisposeAsync();

    private protected static string LimitsAddress(Guid childId) => $"/rules/children/{childId}";

    private protected static string LimitsAddress(DeviceResponse device) =>
        $"/rules/children/{Mia.Id}?device={device.Id}";

    private protected static string FormAddress(DeviceResponse device, string day) =>
        $"/rules/children/{Mia.Id}/devices/{device.Id}?day={day}";

    private protected IRenderedComponent<App> Open(string address) => Context.Open(address, new SignedIn("Anna"));

    private protected void Navigate(IRenderedComponent<App> app, string address, string? historyState = null) =>
        app.InvokeAsync(() =>
            Context.Navigation.NavigateTo(address, new NavigationOptions { HistoryEntryState = historyState })
        );

    // Each read gets the next result; the last one repeats.
    private protected void SetPolicy(GetPolicyResult first, params GetPolicyResult[] next) =>
        Context.RulesClient.GetPolicy(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(first, next);

    private protected void SetStatus(GetStatusResult first, params GetStatusResult[] next) =>
        Context.RulesClient.GetStatus(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(first, next);

    private protected void SetDevices(params DeviceResponse[] devices) => SetDevices(new DevicesListed(devices));

    private protected void SetDevices(ListDevicesResult first, params ListDevicesResult[] next) =>
        Context.RulesClient.ListDevices(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(first, next);

    private protected Task<SavePolicyResult> Save() =>
        Context.RulesClient.SavePolicy(
            Arg.Any<Guid>(),
            Arg.Any<ChildPolicyRequest>(),
            Arg.Any<string>(),
            Arg.Any<CancellationToken>()
        );

    private protected void AssertCalls(int policies, int devices, int statuses = 0, int saves = 0)
    {
        var calls = Context.RulesClient.ReceivedCalls().Select(call => call.GetMethodInfo().Name).ToList();
        calls.Count(name => name == nameof(IRulesClient.GetPolicy)).ShouldBe(policies);
        calls.Count(name => name == nameof(IRulesClient.ListDevices)).ShouldBe(devices);
        calls.Count(name => name == nameof(IRulesClient.GetStatus)).ShouldBe(statuses);
        calls.Count(name => name == nameof(IRulesClient.SavePolicy)).ShouldBe(saves);
    }

    private protected void AssertProfileIsGone(IRenderedComponent<App> app, int reports)
    {
        app.Find("main h1").TextContent.ShouldBe(ProfileGone);
        app.FindAll("main a[href='/rules']").ShouldHaveSingleItem();
        Context.ParentFamily.Received(reports).ReportChange();
    }

    private protected static void AssertShowsNothing(IRenderedComponent<App> app) =>
        RenderedPage.MainText(app).Trim().ShouldBeEmpty();

    private protected static DeviceResponse NewDevice(string name, int minutesSinceSync) =>
        new(
            Guid.NewGuid(),
            name,
            "windows",
            "Windows 11",
            "0.1.0",
            DateTimeOffset.UnixEpoch,
            new DateTimeOffset(2026, 12, 31, 13, 35, 0, TimeSpan.Zero).AddMinutes(-minutesSinceSync)
        );

    private protected static DeviceStatusResponse NewStatus(Guid deviceId, long used, long? left) =>
        new(deviceId, used, left is null, left, true, DateTimeOffset.UnixEpoch);
}
