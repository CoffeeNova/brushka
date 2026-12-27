using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.Usage.Application.Intervals;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace Brushka.Usage.UnitTests.Intervals;

public sealed class UsageRecorderTests
{
    private const string Sid = "S-1-5-21-1-2-3-1001";
    private const string TimeZone = "Europe/Berlin";
    private static readonly DateTimeOffset _now = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateOnly _today = new(2027, 1, 4);

    private readonly UsageAccount _account = new(Guid.NewGuid(), Sid, Guid.NewGuid(), MappedSince: null);
    private readonly List<UsageInterval> _addedIntervals = [];
    private readonly List<DailyUsage> _addedDays = [];
    private UsageDevice _device = null!;
    private IReadRepository<UsageInterval> _stored = null!;
    private IRepository<DailyUsage> _days = null!;
    private FakeLogger<UsageRecorder> _logger = null!;
    private UsageRecorder _recorder = null!;

    [SetUp]
    public void SetUp()
    {
        _addedIntervals.Clear();
        _addedDays.Clear();
        _device = new UsageDevice(Guid.NewGuid(), Guid.NewGuid(), [_account]);
        _stored = Substitute.For<IReadRepository<UsageInterval>>();
        StoreIds();
        var intervals = Substitute.For<IRepository<UsageInterval>>();
        intervals
            .When(repository => repository.Add(Arg.Any<UsageInterval>()))
            .Do(call => _addedIntervals.Add(call.Arg<UsageInterval>()));
        _days = Substitute.For<IRepository<DailyUsage>>();
        _days
            .When(repository => repository.Add(Arg.Any<DailyUsage>()))
            .Do(call => _addedDays.Add(call.Arg<DailyUsage>()));
        StoreDays();
        _logger = new FakeLogger<UsageRecorder>();
        _recorder = new UsageRecorder(_stored, intervals, _days, new FakeTimeProvider(_now), _logger);
    }

    [Test]
    public async Task Record_AddsIntervalAndDay_WhenDayIsNew()
    {
        // Arrange
        var reported = Interval(minutesAgo: 60, duration: 1000);

        // Act
        var decision = await Record(reported);

        // Assert
        _addedIntervals.ShouldBe(decision.Accepted);
        _addedIntervals.ShouldHaveSingleItem().IntervalId.ShouldBe(reported.IntervalId);
        var day = _addedDays.ShouldHaveSingleItem();
        day.Date.ShouldBe(_today);
        day.DurationMilliseconds.ShouldBe(1000);
        day.DeviceAccountId.ShouldBe(_account.AccountId);
        day.ChildId.ShouldBe(_account.ChildId);
    }

    [Test]
    public async Task Record_AddsToOneDay_WhenSeveralIntervalsShareIt()
    {
        // Act
        await Record(Interval(minutesAgo: 60, duration: 1000), Interval(minutesAgo: 30, duration: 500));

        // Assert
        _addedDays.ShouldHaveSingleItem().DurationMilliseconds.ShouldBe(1500);
    }

    [Test]
    public async Task Record_ChangesStoredDay_WhenDayExists()
    {
        // Arrange
        var day = Day(_account);
        StoreDays(day);

        // Act
        await Record(Interval(minutesAgo: 60, duration: 1000));

        // Assert
        day.DurationMilliseconds.ShouldBe(1100);
        _addedDays.ShouldBeEmpty();
    }

    [Test]
    public async Task Record_AddsOwnDay_WhenStoredDayIsOfEarlierChild()
    {
        // Arrange
        var earlier = Day(_account with { ChildId = Guid.NewGuid() });
        StoreDays(earlier);

        // Act
        await Record(Interval(minutesAgo: 60, duration: 1000));

        // Assert
        earlier.DurationMilliseconds.ShouldBe(100);
        _addedDays.ShouldHaveSingleItem().ChildId.ShouldBe(_account.ChildId);
    }

    [Test]
    public async Task Record_AddsNothing_WhenIntervalIsStored()
    {
        // Arrange
        var reported = Interval(minutesAgo: 60, duration: 1000);
        StoreIds(reported.IntervalId);

        // Act
        var decision = await Record(reported);

        // Assert
        decision.RepeatedCount.ShouldBe(1);
        _addedIntervals.ShouldBeEmpty();
        _addedDays.ShouldBeEmpty();
    }

    [Test]
    public async Task Record_StoresIntervalWithoutDay_WhenTimeZoneIsUnknown()
    {
        // Arrange
        var reported = Interval(minutesAgo: 60, duration: 1000);

        // Act
        await _recorder.Record(_device, [reported], "Mars/Olympus", Cancellation);

        // Assert
        _addedIntervals.ShouldHaveSingleItem();
        _addedDays.ShouldBeEmpty();
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Error);
        record.Message.ShouldContain(_device.FamilyId.ToString());
        record.Message.ShouldNotContain(Sid);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static ReportedInterval Interval(int minutesAgo, long duration) =>
        new(Guid.NewGuid(), Sid, _now.AddMinutes(-minutesAgo), duration);

    private Task<UsageDecision> Record(params ReportedInterval[] reported) =>
        _recorder.Record(_device, reported, TimeZone, Cancellation);

    private DailyUsage Day(UsageAccount account)
    {
        var interval = UsageInterval.Create(_device, account, Interval(minutesAgo: 90, duration: 100));
        var day = DailyUsage.Create(interval, _today);
        day.Add(100);
        return day;
    }

    private void StoreIds(params Guid[] ids) =>
        _stored.List(Arg.Any<ISpecification<UsageInterval, Guid>>(), Cancellation).Returns(ids);

    private void StoreDays(params DailyUsage[] days) =>
        _days.List(Arg.Any<ISpecification<DailyUsage>>(), Cancellation).Returns(days);
}
