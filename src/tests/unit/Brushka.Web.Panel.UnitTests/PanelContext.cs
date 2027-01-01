using AngleSharp.Dom;
using Brushka.Shared.Contracts.Policies;
using Brushka.Web.Panel.Bootstrap;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Devices;
using Brushka.Web.Panel.Features.Family;
using Brushka.Web.Panel.Session;
using Bunit;
using Bunit.TestDoubles;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Time.Testing;
using Rules = Brushka.Web.Panel.Features.Rules;

namespace Brushka.Web.Panel.UnitTests;

internal sealed class PanelContext : BunitContext
{
    // Every section loads the family.
    public const string UnknownAddress = "/no-such-page";

    public PanelContext()
    {
        Services.AddPanel("https://panel.test/");
        Services.AddSingleton(Starter);
        Services.AddSingleton(SignInPages);
        Services.AddSingleton(ParentFamily);
        Services.AddSingleton(FamilyClient);
        Services.AddSingleton(TimeZones);
        Services.AddSingleton(DeviceClient);
        Services.AddSingleton(RulesClient);
        Services.AddSingleton<TimeProvider>(Clock);
        Clock.SetLocalTimeZone(TimeZoneInfo.FindSystemTimeZoneById("Europe/Berlin"));
        JSInterop.Mode = JSRuntimeMode.Loose;
        SetDefaultAnswers();
    }

    public static DateTimeOffset Now { get; } = new(2026, 12, 31, 13, 35, 0, TimeSpan.Zero);

    public ISessionStarter Starter { get; } = Substitute.For<ISessionStarter>();

    public ISignInPages SignInPages { get; } = Substitute.For<ISignInPages>();

    public IParentFamily ParentFamily { get; } = Substitute.For<IParentFamily>();

    public IFamilyClient FamilyClient { get; } = Substitute.For<IFamilyClient>();

    public ITimeZones TimeZones { get; } = Substitute.For<ITimeZones>();

    public IDeviceClient DeviceClient { get; } = Substitute.For<IDeviceClient>();

    public Rules.IRulesClient RulesClient { get; } = Substitute.For<Rules.IRulesClient>();

    public FakeTimeProvider Clock { get; } = new(Now);

    public ISessionStatusWriter SessionWriter => Services.GetRequiredService<ISessionStatusWriter>();

    public BunitNavigationManager Navigation => Services.GetRequiredService<BunitNavigationManager>();

    public IRenderedComponent<App> Open(string address, SessionStatus status)
    {
        Navigation.NavigateTo(address);
        SessionWriter.Set(status);
        return Render<App>();
    }

    public void AssertReplacedBy(string address)
    {
        var newest = Navigation.History.First();
        newest.Uri.ShouldBe(address);
        newest.Options.ReplaceHistoryEntry.ShouldBeTrue();
    }

    // The last focus call went to this element; `calls` counts all of them since the page was opened.
    public void AssertFocused(IElement element, int calls)
    {
        var focus = JSInterop.VerifyFocusAsyncInvoke(calls);
        focus[^1].Arguments[0].ShouldBeElementReferenceTo(element);
    }

    // Each load gets the next result; the last one repeats.
    public void SetFamily(ParentFamilyResult first, params ParentFamilyResult[] next) =>
        ParentFamily.Get(Arg.Any<CancellationToken>()).Returns(first, next);

    private void SetDefaultAnswers()
    {
        SetFamily(new NoFamilyYet());
        FamilyClient.FindDevices(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(new NoDevicesYet());
        DeviceClient.ListDevices(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(new DevicesListed([]));
        RulesClient
            .GetPolicy(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(
                new Rules.PolicyRead(
                    new ChildPolicyResponse(new WeekdayLimits(null, null, null, null, null, null, null), []),
                    "\"0\""
                )
            );
        RulesClient.ListDevices(Arg.Any<Guid>(), Arg.Any<CancellationToken>()).Returns(new Rules.DevicesListed([]));
        TimeZones.LocalId.Returns("Europe/Berlin");
        TimeZones.List().Returns([new("Asia/Tokyo", "Tokyo (+9)"), new("Europe/Berlin", "Berlin (+1)")]);
    }
}
