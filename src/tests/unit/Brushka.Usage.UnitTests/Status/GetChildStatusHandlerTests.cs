using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Families.Contracts.Children;
using Brushka.Families.Contracts.Families;
using Brushka.Policies.Contracts.Limits;
using Brushka.Usage.Application.Status.GetChildStatus;
using Brushka.Usage.Application.Status.Models;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using PoliciesTimeZoneError = Brushka.Policies.Contracts.Limits.UnknownFamilyTimeZoneError;
using UsageTimeZoneError = Brushka.Usage.Application.Status.GetChildStatus.UnknownFamilyTimeZoneError;

namespace Brushka.Usage.UnitTests.Status;

public sealed class GetChildStatusHandlerTests
{
    private const string TimeZone = "Europe/Berlin";
    private static readonly DateTimeOffset _now = new(2027, 1, 4, 11, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _nextDay = new(2027, 1, 4, 23, 0, 0, TimeSpan.Zero);
    private static readonly Guid _laptop = new("00000000-0000-0000-0000-000000000001");
    private static readonly Guid _desktop = new("00000000-0000-0000-0000-000000000002");
    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _childId = Guid.NewGuid();
    private readonly ChildAccount _laptopAccount = new(Guid.NewGuid(), _laptop, null);
    private readonly ChildAccount _desktopAccount = new(Guid.NewGuid(), _desktop, null);
    private IChildProfiles _children = null!;
    private IFamilyTimeZones _timeZones = null!;
    private IMappedAccounts _accounts = null!;
    private IReadRepository<UsageInterval> _intervals = null!;
    private IChildTimeLeft _timeLeft = null!;
    private FakeLogger<GetChildStatusHandler> _logger = null!;
    private GetChildStatusHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _children = Substitute.For<IChildProfiles>();
        _timeZones = Substitute.For<IFamilyTimeZones>();
        _accounts = Substitute.For<IMappedAccounts>();
        _intervals = Substitute.For<IReadRepository<UsageInterval>>();
        _timeLeft = Substitute.For<IChildTimeLeft>();
        _logger = new FakeLogger<GetChildStatusHandler>();
        _children.FindFamily(_childId, Cancellation).Returns(_familyId);
        _timeZones.Find(_familyId, Cancellation).Returns(TimeZone);
        Map(_laptopAccount, _desktopAccount);
        Store();
        Leave(null);
        _handler = CreateHandler();
    }

    [Test]
    public async Task Handle_ReturnsStatus_WhenChildHasTwoPcs()
    {
        // Arrange
        Store(LaptopSpan(1, 2700), LaptopSpan(2, 2700));
        Leave(1800);

        // Act
        var result = await Handle();

        // Assert
        var status = result.Value.ShouldBeOfType<ChildStatusModel>();
        status.LocalDate.ShouldBe(new DateOnly(2027, 1, 4));
        status.UsedSeconds.ShouldBe(5400);
        status.Devices.ShouldBe([
            new DeviceStatusModel(_laptop, 5400, 1800, true, _nextDay),
            new DeviceStatusModel(_desktop, 0, 1800, true, _nextDay),
        ]);
        status.Devices.ShouldAllBe(device => !device.IsUnlimited);
    }

    [Test]
    public async Task Handle_KeepsUsageWithItsPc_WhenTimeLeftComesInOtherOrder()
    {
        // Arrange
        Store(LaptopSpan(1, 600));
        _timeLeft
            .Evaluate(Arg.Any<ChildUsage>(), Cancellation)
            .Returns(new ChildTimeLeft([Unlimited(_desktop), Unlimited(_laptop)]));

        // Act
        var result = await Handle();

        // Assert
        var status = result.Value.ShouldBeOfType<ChildStatusModel>();
        var used = status.Devices.Select(device => (device.DeviceId, device.UsedSeconds));
        used.ShouldBe([(_laptop, 600L), (_desktop, 0L)]);
    }

    [Test]
    public async Task Handle_PassesNowAndUsageOfAllPcs_WhenStatusIsEvaluated()
    {
        // Arrange
        Store(LaptopSpan(1, 600));

        // Act
        await Handle();

        // Assert
        var call = _timeLeft.ReceivedCalls().ShouldHaveSingleItem();
        var usage = call.GetArguments()[0].ShouldBeOfType<ChildUsage>();
        (usage.FamilyId, usage.ChildId, usage.Now, usage.TimeZoneId).ShouldBe((_familyId, _childId, _now, TimeZone));
        usage.Devices.ShouldBe([new DeviceUsedSeconds(_laptop, 600), new DeviceUsedSeconds(_desktop, 0)]);
    }

    [Test]
    public async Task Handle_ReturnsUnlimited_WhenNoLimitApplies()
    {
        // Act
        var result = await Handle();

        // Assert
        var status = result.Value.ShouldBeOfType<ChildStatusModel>();
        status.Devices.Count.ShouldBe(2);
        status.Devices.ShouldAllBe(device => device.IsUnlimited && device.SecondsLeft == null);
    }

    [Test]
    public async Task Handle_ReturnsLimited_WhenTimeIsUsedUp()
    {
        // Arrange
        Map(_laptopAccount);
        Leave(0);

        // Act
        var result = await Handle();

        // Assert
        var device = result.Value.ShouldBeOfType<ChildStatusModel>().Devices.ShouldHaveSingleItem();
        device.IsUnlimited.ShouldBeFalse();
        device.AllowedNow.ShouldBeFalse();
    }

    [Test]
    public async Task Handle_ReturnsNoDevices_WhenChildHasNoPc()
    {
        // Arrange
        Map();

        // Act
        var result = await Handle();

        // Assert
        var status = result.Value.ShouldBeOfType<ChildStatusModel>();
        status.Devices.ShouldBeEmpty();
        status.UsedSeconds.ShouldBe(0);
    }

    [Test]
    public async Task Handle_ReturnsNotFound_WhenChildIsUnknown()
    {
        // Arrange
        _children.FindFamily(_childId, Cancellation).Returns((Guid?)null);

        // Act
        var result = await Handle();

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
    }

    [Test]
    public async Task Handle_ReturnsNotFound_WhenTimeZoneIsMissing()
    {
        // Arrange
        _timeZones.Find(_familyId, Cancellation).Returns((string?)null);

        // Act
        var result = await Handle();

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
    }

    [Test]
    public async Task Handle_ReturnsErrorAndLogsFamily_WhenTimeZoneIsUnknown()
    {
        // Arrange
        _timeZones.Find(_familyId, Cancellation).Returns("Mars/Base");

        // Act
        var result = await Handle();

        // Assert
        AssertUnknownTimeZone(result);
    }

    [Test]
    public async Task Handle_ReturnsErrorAndLogsFamily_WhenPoliciesDoesNotKnowTimeZone()
    {
        // Arrange
        _timeLeft.Evaluate(Arg.Any<ChildUsage>(), Cancellation).Returns(new PoliciesTimeZoneError());

        // Act
        var result = await Handle();

        // Assert
        AssertUnknownTimeZone(result);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static DeviceTimeLeft Unlimited(Guid deviceId) => new(deviceId, null, true, _nextDay);

    private GetChildStatusHandler CreateHandler() =>
        new(_children, _timeZones, _accounts, _intervals, _timeLeft, new FakeTimeProvider(_now), _logger);

    private void AssertUnknownTimeZone(GetChildStatusResult result)
    {
        result.Value.ShouldBeOfType<UsageTimeZoneError>();
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Error);
        record.Message.ShouldContain(_familyId.ToString());
    }

    private UsageSpan LaptopSpan(int hoursAgo, int seconds) =>
        new(_laptopAccount.AccountId, _now.AddHours(-hoursAgo), seconds * 1000L);

    private void Map(params ChildAccount[] accounts) =>
        _accounts.ListOfChild(_familyId, _childId, Cancellation).Returns(accounts);

    private void Store(params UsageSpan[] spans) =>
        _intervals.List(Arg.Any<ISpecification<UsageInterval, UsageSpan>>(), Cancellation).Returns(spans);

    private void Leave(long? seconds) =>
        _timeLeft
            .Evaluate(Arg.Any<ChildUsage>(), Cancellation)
            .Returns(call => new ChildTimeLeft([
                .. call.Arg<ChildUsage>()
                    .Devices.Select(device => new DeviceTimeLeft(
                        device.DeviceId,
                        seconds,
                        seconds is null or > 0,
                        _nextDay
                    )),
            ]));

    private ValueTask<GetChildStatusResult> Handle() =>
        _handler.Handle(new GetChildStatusQuery(_childId), Cancellation);
}
