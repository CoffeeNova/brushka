namespace Brushka.Usage.Domain.Intervals;

public sealed record RejectedInterval(Guid IntervalId, RejectionReason Reason);
