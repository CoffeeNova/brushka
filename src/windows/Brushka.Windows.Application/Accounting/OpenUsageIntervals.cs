using Ardalis.Specification;
using Brushka.Windows.Domain.Accounting;

namespace Brushka.Windows.Application.Accounting;

internal sealed class OpenUsageIntervals : Specification<UsageInterval>
{
    public OpenUsageIntervals()
    {
        Query.Where(interval => !interval.IsClosed);
    }
}
