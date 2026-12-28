using Ardalis.Specification;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Application.Intervals;

internal sealed class StoredIntervalIds : Specification<UsageInterval, Guid>
{
    public StoredIntervalIds(Guid deviceId, IReadOnlyList<Guid> intervalIds)
    {
        Query
            .Where(interval => interval.DeviceId == deviceId && intervalIds.Contains(interval.IntervalId))
            .Select(interval => interval.IntervalId);
    }
}
