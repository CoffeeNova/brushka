using Brushka.Shared.Contracts.Sync;
using Brushka.Usage.Application.Sync.Models;
using Brushka.Usage.Domain.Intervals;
using Riok.Mapperly.Abstractions;

namespace Brushka.Usage.Api.Sync;

[Mapper]
internal static partial class SyncResponseMapper
{
    [MapProperty(nameof(SyncDeviceModel.Rejected), nameof(SyncResponse.RejectedIntervals))]
    public static partial SyncResponse ToResponse(SyncDeviceModel model);

    [MapperIgnoreSource(nameof(UsageAccount.AccountId))]
    private static partial SyncAccount ToAccount(UsageAccount account);

    [MapProperty(nameof(ChildLimitsModel.Device), nameof(SyncChild.DeviceLimits))]
    [MapProperty(nameof(ChildLimitsModel.Shared), nameof(SyncChild.SharedLimits))]
    [MapValue(nameof(SyncChild.Grants), Use = nameof(NoGrants))]
    private static partial SyncChild ToChild(ChildLimitsModel child);

    [MapProperty(nameof(RejectedInterval.IntervalId), nameof(SyncRejectedInterval.Id))]
    private static partial SyncRejectedInterval ToRejected(RejectedInterval interval);

    private static IReadOnlyList<SyncGrant> NoGrants() => [];

    // Part of the API contract: a text never changes.
    private static string ToText(RejectionReason reason) =>
        reason switch
        {
            RejectionReason.Invalid => "invalid",
            RejectionReason.NotMapped => "notMapped",
            RejectionReason.BeforeMapping => "beforeMapping",
            RejectionReason.InFuture => "inFuture",
            RejectionReason.TooOld => "tooOld",
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, "Not a rejection reason."),
        };
}
