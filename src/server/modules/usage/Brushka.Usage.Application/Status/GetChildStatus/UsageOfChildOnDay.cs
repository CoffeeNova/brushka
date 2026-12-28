using Ardalis.Specification;
using Brushka.Shared.Policy.Days;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Application.Status.GetChildStatus;

internal sealed class UsageOfChildOnDay : Specification<UsageInterval, UsageSpan>
{
    public UsageOfChildOnDay(Guid familyId, Guid childId, FamilyDay day)
    {
        // No interval is longer, so one that began earlier cannot reach the day.
        var earliest = day.Start.AddMilliseconds(-UsageInterval.MaxDurationMilliseconds);
        var end = day.End;
        Query
            .Where(interval => interval.FamilyId == familyId && interval.ChildId == childId)
            .Where(interval => interval.StartedAt > earliest && interval.StartedAt < end)
            .Select(interval => new UsageSpan(
                interval.DeviceAccountId,
                interval.StartedAt,
                interval.DurationMilliseconds
            ));
    }
}
