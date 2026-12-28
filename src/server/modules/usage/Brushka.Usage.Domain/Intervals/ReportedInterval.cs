namespace Brushka.Usage.Domain.Intervals;

public sealed record ReportedInterval(Guid IntervalId, string Sid, DateTimeOffset StartedAt, long DurationMilliseconds)
{
    // Keeps the SID and the times of use out of logs.
    public override string ToString() => nameof(ReportedInterval);
}
