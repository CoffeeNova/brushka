using Ardalis.Specification;
using Brushka.Usage.Domain.Days;

namespace Brushka.Usage.Application.Intervals.RemoveChildUsage;

internal sealed class DaysOfChild : Specification<DailyUsage>
{
    public DaysOfChild(Guid familyId, Guid childId)
    {
        Query.Where(day => day.FamilyId == familyId && day.ChildId == childId);
    }
}
