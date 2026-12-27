namespace Brushka.Usage.Domain.Intervals;

public sealed record ReportedInterval(Guid IntervalId, string Sid, DateTimeOffset StartedAt, long DurationMilliseconds)
{
    // The SID and the times identify a person and its habits: they must never reach a log.
    public override string ToString() => nameof(ReportedInterval);
}
