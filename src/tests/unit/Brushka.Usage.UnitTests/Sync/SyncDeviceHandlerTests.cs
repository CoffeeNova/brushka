using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Devices.Contracts.Devices;
using Brushka.Families.Contracts.Children;
using Brushka.Families.Contracts.Families;
using Brushka.Policies.Contracts.Limits;
using Brushka.Shared.Contracts.Policies;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Application.Sync.Models;
using Brushka.Usage.Application.Sync.SyncDevice;
using Brushka.Usage.Domain.Intervals;
using Brushka.Usage.UnitTests.Intervals;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;
using NSubstitute.ExceptionExtensions;

namespace Brushka.Usage.UnitTests.Sync;

public sealed class SyncDeviceHandlerTests
{
    private const string Sid = TestIntervals.Sid;
    private const string TimeZone = "Europe/Berlin";
    private static readonly DateTimeOffset _now = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly WeekdayLimits _hour = new(60, 60, 60, 60, 60, 60, 60);
    private static readonly WeekdayLimits _unlimited = new(null, null, null, null, null, null, null);

    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _deviceId = Guid.NewGuid();
    private readonly MappedAccount _account = new(Guid.NewGuid(), Sid, Guid.NewGuid(), _now.AddDays(-1));
    private IMappedAccounts _accounts = null!;
    private IFamilyTimeZones _timeZones = null!;
    private IChildProfiles _children = null!;
    private IChildLimits _limits = null!;
    private IUsageLock _lock = null!;
    private IUsageRecorder _recorder = null!;
    private IDeviceSyncTimes _syncTimes = null!;
    private IUnitOfWork _unitOfWork = null!;
    private FakeLogger<SyncDeviceHandler> _logger = null!;
    private SyncDeviceHandler _handler = null!;

    [SetUp]
    public void SetUp()
    {
        _accounts = Substitute.For<IMappedAccounts>();
        _timeZones = Substitute.For<IFamilyTimeZones>();
        _children = Substitute.For<IChildProfiles>();
        _limits = Substitute.For<IChildLimits>();
        _lock = Substitute.For<IUsageLock>();
        _recorder = Substitute.For<IUsageRecorder>();
        _syncTimes = Substitute.For<IDeviceSyncTimes>();
        _unitOfWork = Substitute.For<IUnitOfWork>();
        _logger = new FakeLogger<SyncDeviceHandler>();
        ScriptSuccessfulSync();
        _handler = CreateHandler();
    }

    [Test]
    public async Task Handle_ReturnsFullState_WhenAccountIsMapped()
    {
        // Act
        var result = await Sync();

        // Assert
        var model = result.Value.ShouldBeOfType<SyncDeviceModel>();
        model.ServerTime.ShouldBe(_now);
        model.TimeZone.ShouldBe(TimeZone);
        model.Accounts.ShouldBe([new UsageAccount(_account.AccountId, Sid, _account.ChildId, _account.MappedSince)]);
        model.Children.ShouldBe([new ChildLimitsModel(_account.ChildId, 3, _hour, _unlimited)]);
        model.Rejected.ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_ReturnsNotFound_WhenDeviceIsMissing()
    {
        // Arrange
        _accounts.Find(_deviceId, Cancellation).Returns(new NotFoundError());

        // Act
        var result = await Sync(Interval());

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        _lock.ReceivedCalls().ShouldBeEmpty();
        _syncTimes.ReceivedCalls().ShouldBeEmpty();
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_ReturnsNotFound_WhenTimeZoneIsMissing()
    {
        // Arrange
        _timeZones.Find(_familyId, Cancellation).Returns((string?)null);

        // Act
        var result = await Sync(Interval());

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
        _lock.ReceivedCalls().ShouldBeEmpty();
        _syncTimes.ReceivedCalls().ShouldBeEmpty();
        _unitOfWork.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_TakesNoLock_WhenNothingIsUploaded()
    {
        // Act
        await Sync();

        // Assert
        _lock.ReceivedCalls().ShouldBeEmpty();
        _recorder.ReceivedCalls().ShouldBeEmpty();
    }

    [Test]
    public async Task Handle_TakesLockBeforeCheckingChildren_WhenIntervalsAreUploaded()
    {
        // Act
        await Sync(Interval());

        // Assert
        Received.InOrder(() =>
        {
            _lock.Acquire(_familyId, Cancellation);
            _children.ListExisting(_familyId, Arg.Any<IReadOnlyList<Guid>>(), Cancellation);
            _recorder.Record(
                Arg.Any<UsageDevice>(),
                Arg.Any<IReadOnlyList<ReportedInterval>>(),
                TimeZone,
                Cancellation
            );
        });
    }

    [Test]
    public async Task Handle_LeavesOutAccount_WhenChildNoLongerExists()
    {
        // Arrange
        var removed = new MappedAccount(Guid.NewGuid(), "S-1-5-21-1-2-3-1002", Guid.NewGuid(), _now);
        Map(_account, removed);
        _children.ListExisting(_familyId, Arg.Any<IReadOnlyList<Guid>>(), Cancellation).Returns([_account.ChildId]);

        // Act
        var result = await Sync(Interval());

        // Assert
        var model = result.Value.ShouldBeOfType<SyncDeviceModel>();
        model.Accounts.ShouldHaveSingleItem().AccountId.ShouldBe(_account.AccountId);
        model.Children.ShouldHaveSingleItem().ChildId.ShouldBe(_account.ChildId);
        await _recorder
            .Received(1)
            .Record(
                Arg.Is<UsageDevice>(device => device.Accounts.Single().AccountId == _account.AccountId),
                Arg.Any<IReadOnlyList<ReportedInterval>>(),
                TimeZone,
                Cancellation
            );
    }

    [Test]
    public async Task Handle_ListsChildOnce_WhenItHasTwoAccounts()
    {
        // Arrange
        Map(_account, _account with { AccountId = Guid.NewGuid(), Sid = "S-1-5-21-1-2-3-1002" });

        // Act
        var result = await Sync();

        // Assert
        var model = result.Value.ShouldBeOfType<SyncDeviceModel>();
        model.Accounts.Count.ShouldBe(2);
        model.Children.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Handle_LogsCountsOnly_WhenIntervalsAreDecided()
    {
        // Arrange
        RejectedInterval[] rejected =
        [
            new(Guid.NewGuid(), RejectionReason.NotMapped),
            new(Guid.NewGuid(), RejectionReason.NotMapped),
            new(Guid.NewGuid(), RejectionReason.TooOld),
        ];
        Decide(new UsageDecision([], 4, rejected));

        // Act
        await Sync(Interval());

        // Assert
        var messages = _logger.Collector.GetSnapshot().Select(record => record.Message).ToList();
        messages.ShouldBe([
            $"Device {_deviceId} sent usage: 0 intervals accepted, 4 repeated, 3 rejected.",
            $"Device {_deviceId} sent usage: 2 intervals rejected as NotMapped.",
            $"Device {_deviceId} sent usage: 1 intervals rejected as TooOld.",
        ]);
    }

    [Test]
    public async Task Handle_RecordsServerTime_WhenNothingIsUploaded()
    {
        // Act
        var result = await Sync();

        // Assert
        result.Value.ShouldBeOfType<SyncDeviceModel>().ServerTime.ShouldBe(_now);
        await _syncTimes.Received(1).Record(_deviceId, _now, Cancellation);
    }

    [Test]
    public async Task Handle_CommitsUsageBeforeSyncTime_WhenIntervalsAreUploaded()
    {
        // Act
        await Sync(Interval());

        // Assert
        Received.InOrder(() =>
        {
            _recorder.Record(
                Arg.Any<UsageDevice>(),
                Arg.Any<IReadOnlyList<ReportedInterval>>(),
                TimeZone,
                Cancellation
            );
            _unitOfWork.SaveChanges(Cancellation);
            _syncTimes.Record(_deviceId, _now, Cancellation);
        });
    }

    [Test]
    public async Task Handle_Throws_WhenSyncTimeCannotBeStored()
    {
        // Arrange
        _syncTimes.Record(_deviceId, _now, Cancellation).ThrowsAsync(new TimeoutException());

        // Act and Assert
        await Should.ThrowAsync<TimeoutException>(async () => await Sync(Interval()));
        await _unitOfWork.Received(1).SaveChanges(Cancellation);
    }

    [Test]
    public async Task Handle_ReturnsNotFound_WhenDeviceDisappearsDuringSync()
    {
        // Arrange
        _syncTimes.Record(_deviceId, _now, Cancellation).Returns(new NotFoundError());

        // Act
        var result = await Sync();

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static ReportedInterval Interval() => TestIntervals.Reported(_now.AddHours(-1), 1000);

    private SyncDeviceHandler CreateHandler()
    {
        var caller = Substitute.For<ICallerContext>();
        caller.Caller.Returns(new DeviceCaller(_deviceId));
        var clock = new FakeTimeProvider(_now);
        return new SyncDeviceHandler(
            caller,
            _accounts,
            _timeZones,
            _children,
            _limits,
            _lock,
            _recorder,
            _syncTimes,
            _unitOfWork,
            clock,
            _logger
        );
    }

    private void ScriptSuccessfulSync()
    {
        Map(_account);
        _timeZones.Find(_familyId, Cancellation).Returns(TimeZone);
        _children
            .ListExisting(_familyId, Arg.Any<IReadOnlyList<Guid>>(), Cancellation)
            .Returns(call => [.. call.Arg<IReadOnlyList<Guid>>()]);
        _limits
            .List(_familyId, _deviceId, Arg.Any<IReadOnlyList<Guid>>(), Cancellation)
            .Returns(call =>
                [.. call.Arg<IReadOnlyList<Guid>>().Select(id => new ChildLimits(id, 3, _hour, _unlimited))]
            );
        Decide(new UsageDecision([], 0, []));
        _syncTimes.Record(_deviceId, _now, Cancellation).Returns(new SyncTimeRecorded());
    }

    private void Map(params MappedAccount[] accounts) =>
        _accounts.Find(_deviceId, Cancellation).Returns(new MappedAccountsModel(_familyId, accounts));

    private void Decide(UsageDecision decision) =>
        _recorder
            .Record(Arg.Any<UsageDevice>(), Arg.Any<IReadOnlyList<ReportedInterval>>(), TimeZone, Cancellation)
            .Returns(decision);

    private ValueTask<SyncDeviceResult> Sync(params ReportedInterval[] intervals) =>
        _handler.Handle(new SyncDeviceCommand(intervals), Cancellation);
}
