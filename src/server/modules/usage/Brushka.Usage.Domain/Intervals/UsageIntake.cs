namespace Brushka.Usage.Domain.Intervals;

/// <summary>Decides which reported intervals count. The outcome of each interval is final.</summary>
public static class UsageIntake
{
    // A PC closes an interval after 5 minutes plus one step.
    private const long MaxDurationMilliseconds = 15 * TimeSpan.MillisecondsPerMinute;
    private static readonly TimeSpan _futureTolerance = TimeSpan.FromMinutes(5);
    private static readonly TimeSpan _retention = TimeSpan.FromDays(90);

    /// <param name="device">The reporting PC.</param>
    /// <param name="reported">The intervals in the order sent; a repeated ID keeps the outcome of the first.</param>
    /// <param name="storedIds">IDs among the reported ones that this PC already stored.</param>
    /// <param name="now">Server time.</param>
    public static UsageDecision Decide(
        UsageDevice device,
        IReadOnlyList<ReportedInterval> reported,
        IReadOnlySet<Guid> storedIds,
        DateTimeOffset now
    )
    {
        ArgumentNullException.ThrowIfNull(device);
        ArgumentNullException.ThrowIfNull(reported);
        ArgumentNullException.ThrowIfNull(storedIds);
        var fresh = reported
            .Where(interval => !storedIds.Contains(interval.IntervalId))
            .DistinctBy(interval => interval.IntervalId);
        var outcomes = fresh.Select(interval => Judge(device, interval, now)).ToList();
        return new UsageDecision(
            [.. outcomes.Select(outcome => outcome.Value).OfType<UsageInterval>()],
            reported.Count - outcomes.Count,
            [.. outcomes.Select(outcome => outcome.Value).OfType<RejectedInterval>()]
        );
    }

    private static IntervalOutcome Judge(UsageDevice device, ReportedInterval interval, DateTimeOffset now)
    {
        if (interval.IntervalId == Guid.Empty || interval.DurationMilliseconds is < 1 or > MaxDurationMilliseconds)
            return new RejectedInterval(interval.IntervalId, RejectionReason.Invalid);

        var account = device.Accounts.FirstOrDefault(account =>
            string.Equals(account.Sid, interval.Sid, StringComparison.Ordinal)
        );
        if (account is null)
            return new RejectedInterval(interval.IntervalId, RejectionReason.NotMapped);

        return CheckTime(account, interval, now) is { } reason
            ? new RejectedInterval(interval.IntervalId, reason)
            : UsageInterval.Create(device, account, interval);
    }

    private static RejectionReason? CheckTime(UsageAccount account, ReportedInterval interval, DateTimeOffset now)
    {
        if (interval.StartedAt < account.MappedSince)
            return RejectionReason.BeforeMapping;

        // Subtracted from the limit, not added to the start: a start near the largest date would overflow.
        var latestStart = now + _futureTolerance - TimeSpan.FromMilliseconds(interval.DurationMilliseconds);
        if (interval.StartedAt > latestStart)
            return RejectionReason.InFuture;

        return interval.StartedAt < now - _retention ? RejectionReason.TooOld : null;
    }

    private union IntervalOutcome(UsageInterval, RejectedInterval);
}

public sealed record UsageDecision(
    IReadOnlyList<UsageInterval> Accepted,
    int RepeatedCount,
    IReadOnlyList<RejectedInterval> Rejected
);
