using Ardalis.Specification;
using Brushka.Windows.Domain.Accounting;

namespace Brushka.Windows.Application.Accounting;

internal sealed class ProvisionalUsageIntervals : Specification<UsageInterval>
{
    public ProvisionalUsageIntervals(Guid runId)
    {
        Query.Where(interval => interval.ProvisionalRun == runId);
    }
}
