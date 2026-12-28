using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Application.Intervals;

public interface IUsageRecorder
{
    /// <summary>Does not save. The caller holds <see cref="IUsageLock"/>.</summary>
    Task<UsageDecision> Record(
        UsageDevice device,
        IReadOnlyList<ReportedInterval> reported,
        string timeZoneId,
        CancellationToken cancellationToken
    );
}
