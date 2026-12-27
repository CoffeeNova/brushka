using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Application.Intervals;

public interface IUsageRecorder
{
    /// <summary>
    /// Adds the accepted intervals and their daily totals without saving. The caller holds <see cref="IUsageLock"/>.
    /// </summary>
    Task<UsageDecision> Record(
        UsageDevice device,
        IReadOnlyList<ReportedInterval> reported,
        string timeZoneId,
        CancellationToken cancellationToken
    );
}
