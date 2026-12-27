using Brushka.Shared.Contracts.Policies;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Application.Sync.Models;

public sealed record SyncDeviceModel(
    DateTimeOffset ServerTime,
    string TimeZone,
    IReadOnlyList<UsageAccount> Accounts,
    IReadOnlyList<ChildLimitsModel> Children,
    IReadOnlyList<RejectedInterval> Rejected
)
{
    // The accounts identify people: they must never reach a log.
    public override string ToString() => nameof(SyncDeviceModel);
}

public sealed record ChildLimitsModel(Guid ChildId, int PolicyVersion, WeekdayLimits Device, WeekdayLimits Shared);
