using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.UnitTests.Intervals;

public sealed class UsageIntakeTests
{
    private const string Sid = "S-1-5-21-1-2-3-1001";
    private const long FiveMinutes = 300_000;
    private static readonly DateTimeOffset _now = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _mappedSince = new(2027, 1, 1, 0, 0, 0, TimeSpan.Zero);
    private static readonly DateTimeOffset _start = _now.AddHours(-1);
    private readonly UsageAccount _account = new(Guid.NewGuid(), Sid, Guid.NewGuid(), _mappedSince);
    private readonly Guid _familyId = Guid.NewGuid();
    private readonly Guid _deviceId = Guid.NewGuid();

    [Test]
    public void Decide_AcceptsInterval_WhenItIsValid()
    {
        // Arrange
        var reported = Interval();

        // Act
        var decision = Decide(reported);

        // Assert
        decision.Rejected.ShouldBeEmpty();
        decision.RepeatedCount.ShouldBe(0);
        var accepted = decision.Accepted.ShouldHaveSingleItem();
        accepted.FamilyId.ShouldBe(_familyId);
        accepted.DeviceId.ShouldBe(_deviceId);
        accepted.DeviceAccountId.ShouldBe(_account.AccountId);
        accepted.ChildId.ShouldBe(_account.ChildId);
        accepted.IntervalId.ShouldBe(reported.IntervalId);
        accepted.StartedAt.ShouldBe(_start);
        accepted.DurationMilliseconds.ShouldBe(FiveMinutes);
    }

    [Test]
    public void Decide_StoresUtcMilliseconds_WhenStartHasOffsetAndTicks()
    {
        // Arrange
        var start = new DateTimeOffset(2027, 1, 4, 10, 0, 0, TimeSpan.FromHours(2)).AddTicks(1_234_567);

        // Act
        var decision = Decide(Interval(startedAt: start));

        // Assert
        var stored = decision.Accepted.ShouldHaveSingleItem().StartedAt;
        stored.ShouldBe(new DateTimeOffset(2027, 1, 4, 8, 0, 0, 123, TimeSpan.Zero));
        stored.Offset.ShouldBe(TimeSpan.Zero);
    }

    [TestCase(0)]
    [TestCase(-1)]
    [TestCase(900_001)]
    [TestCase(long.MaxValue)]
    public void Decide_RejectsInvalid_WhenDurationIsOutOfRange(long duration)
    {
        // Act
        var decision = Decide(Interval(duration: duration));

        // Assert
        AssertRejected(decision, RejectionReason.Invalid);
    }

    [Test]
    public void Decide_RejectsInvalid_WhenIdIsEmpty()
    {
        // Act
        var decision = Decide(Interval() with { IntervalId = Guid.Empty });

        // Assert
        AssertRejected(decision, RejectionReason.Invalid);
    }

    [TestCase(1)]
    [TestCase(900_000)]
    public void Decide_AcceptsInterval_WhenDurationIsAtLimit(long duration)
    {
        // Act
        var decision = Decide(Interval(duration: duration));

        // Assert
        decision.Accepted.ShouldHaveSingleItem().DurationMilliseconds.ShouldBe(duration);
    }

    [TestCase("S-1-5-21-1-2-3-1002")]
    [TestCase("s-1-5-21-1-2-3-1001")]
    [TestCase("")]
    public void Decide_RejectsNotMapped_WhenSidIsUnknown(string sid)
    {
        // Act
        var decision = Decide(Interval() with { Sid = sid });

        // Assert
        AssertRejected(decision, RejectionReason.NotMapped);
    }

    [Test]
    public void Decide_RejectsBeforeMapping_WhenStartIsEarlier()
    {
        // Act
        var decision = Decide(Interval(startedAt: _mappedSince.AddTicks(-1)));

        // Assert
        AssertRejected(decision, RejectionReason.BeforeMapping);
    }

    [Test]
    public void Decide_AcceptsInterval_WhenItStartsWithMapping()
    {
        // Act
        var decision = Decide(Interval(startedAt: _mappedSince));

        // Assert
        decision.Accepted.ShouldHaveSingleItem();
    }

    [Test]
    public void Decide_AcceptsInterval_WhenMappedSinceIsNull()
    {
        // Act
        var decision = DecideWithoutCutoff(Interval(startedAt: _mappedSince.AddDays(-1)));

        // Assert
        decision.Accepted.ShouldHaveSingleItem();
    }

    [Test]
    public void Decide_AcceptsInterval_WhenEndIsAtTolerance()
    {
        // Act
        var decision = Decide(Interval(startedAt: _now, duration: FiveMinutes));

        // Assert
        decision.Accepted.ShouldHaveSingleItem();
    }

    [Test]
    public void Decide_RejectsInFuture_WhenEndIsAfterTolerance()
    {
        // Act
        var decision = Decide(Interval(startedAt: _now, duration: FiveMinutes + 1));

        // Assert
        AssertRejected(decision, RejectionReason.InFuture);
    }

    [Test]
    public void Decide_RejectsInFuture_WhenStartIsNearMaxValue()
    {
        // Act
        var decision = Decide(Interval(startedAt: DateTimeOffset.MaxValue));

        // Assert
        AssertRejected(decision, RejectionReason.InFuture);
    }

    [Test]
    public void Decide_AcceptsInterval_WhenStartIsAtRetention()
    {
        // Act
        var decision = DecideWithoutCutoff(Interval(startedAt: _now.AddDays(-90)));

        // Assert
        decision.Accepted.ShouldHaveSingleItem();
    }

    [Test]
    public void Decide_RejectsTooOld_WhenStartIsBeforeRetention()
    {
        // Act
        var decision = DecideWithoutCutoff(Interval(startedAt: _now.AddDays(-90).AddMilliseconds(-1)));

        // Assert
        AssertRejected(decision, RejectionReason.TooOld);
    }

    [TestCase(Sid)]
    [TestCase("S-1-5-21-1-2-3-1002")]
    public void Decide_CountsRepeated_WhenIdIsStored(string sid)
    {
        // Arrange
        var reported = Interval() with { Sid = sid };

        // Act
        var decision = UsageIntake.Decide(
            Device(_account),
            [reported],
            new HashSet<Guid> { reported.IntervalId },
            _now
        );

        // Assert
        decision.Accepted.ShouldBeEmpty();
        decision.Rejected.ShouldBeEmpty();
        decision.RepeatedCount.ShouldBe(1);
    }

    [Test]
    public void Decide_KeepsAcceptance_WhenIdRepeatsInBatch()
    {
        // Arrange
        var first = Interval();
        var repeated = first with { DurationMilliseconds = 0 };

        // Act
        var decision = Decide(first, repeated);

        // Assert
        decision.Accepted.ShouldHaveSingleItem().DurationMilliseconds.ShouldBe(FiveMinutes);
        decision.Rejected.ShouldBeEmpty();
        decision.RepeatedCount.ShouldBe(1);
    }

    [Test]
    public void Decide_KeepsRejection_WhenIdRepeatsInBatch()
    {
        // Arrange
        var repeated = Interval();
        var first = repeated with { DurationMilliseconds = 0 };

        // Act
        var decision = Decide(first, repeated);

        // Assert
        AssertRejected(decision, RejectionReason.Invalid);
        decision.RepeatedCount.ShouldBe(1);
    }

    [Test]
    public void Decide_AcceptsOthers_WhenOneIsRejected()
    {
        // Arrange
        var first = Interval();
        var bad = Interval(duration: 0);
        var last = Interval(startedAt: _start.AddMinutes(10));

        // Act
        var decision = Decide(first, bad, last);

        // Assert
        decision.Accepted.Select(interval => interval.IntervalId).ShouldBe([first.IntervalId, last.IntervalId]);
        decision.Rejected.ShouldBe([new RejectedInterval(bad.IntervalId, RejectionReason.Invalid)]);
    }

    [Test]
    public void ToString_HidesSid_WhenIntervalIsPrinted()
    {
        // Act
        var texts = new[] { Interval().ToString(), _account.ToString() };

        // Assert
        texts.ShouldBe([nameof(ReportedInterval), nameof(UsageAccount)]);
    }

    private static ReportedInterval Interval(DateTimeOffset? startedAt = null, long duration = FiveMinutes) =>
        new(Guid.NewGuid(), Sid, startedAt ?? _start, duration);

    private static void AssertRejected(UsageDecision decision, RejectionReason reason)
    {
        decision.Accepted.ShouldBeEmpty();
        decision.Rejected.ShouldHaveSingleItem().Reason.ShouldBe(reason);
    }

    private UsageDecision Decide(params ReportedInterval[] reported) =>
        UsageIntake.Decide(Device(_account), reported, new HashSet<Guid>(), _now);

    private UsageDecision DecideWithoutCutoff(ReportedInterval reported) =>
        UsageIntake.Decide(Device(_account with { MappedSince = null }), [reported], new HashSet<Guid>(), _now);

    private UsageDevice Device(UsageAccount account) => new(_familyId, _deviceId, [account]);
}
