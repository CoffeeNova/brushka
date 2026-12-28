using Ardalis.Specification;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Application.Intervals.RemoveChildUsage;

internal sealed class IntervalsOfChild : Specification<UsageInterval>
{
    public IntervalsOfChild(Guid familyId, Guid childId)
    {
        Query.Where(interval => interval.FamilyId == familyId && interval.ChildId == childId);
    }
}
