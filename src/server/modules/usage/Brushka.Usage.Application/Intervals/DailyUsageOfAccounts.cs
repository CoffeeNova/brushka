using Ardalis.Specification;
using Brushka.Usage.Domain.Days;

namespace Brushka.Usage.Application.Intervals;

internal sealed class DailyUsageOfAccounts : Specification<DailyUsage>
{
    public DailyUsageOfAccounts(IReadOnlyList<Guid> accountIds, IReadOnlyList<DateOnly> dates)
    {
        Query.Where(day => accountIds.Contains(day.DeviceAccountId) && dates.Contains(day.Date));
    }
}
