using Brushka.Shared.Contracts.Sync;
using Brushka.Usage.Domain.Intervals;
using Riok.Mapperly.Abstractions;

namespace Brushka.Usage.Api.Sync;

[Mapper]
internal static partial class SyncRequestMapper
{
    [MapProperty(nameof(SyncInterval.Id), nameof(ReportedInterval.IntervalId))]
    public static partial ReportedInterval ToReported(SyncInterval interval);
}
