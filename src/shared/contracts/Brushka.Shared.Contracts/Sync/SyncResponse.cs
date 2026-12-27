using Brushka.Shared.Contracts.Policies;

namespace Brushka.Shared.Contracts.Sync;

/// <summary>
/// The full state a PC enforces. Every sent interval that is not in RejectedIntervals is stored; both outcomes are
/// final.
/// </summary>
public sealed record SyncResponse(
    DateTimeOffset ServerTime,
    string TimeZone,
    IReadOnlyList<SyncAccount> Accounts,
    IReadOnlyList<SyncChild> Children,
    IReadOnlyList<SyncRejectedInterval> RejectedIntervals
)
{
    // The accounts identify people: they must never reach a log.
    public override string ToString() => nameof(SyncResponse);
}

/// <summary>MappedSince is null when usage of any time counts for the child.</summary>
public sealed record SyncAccount(string Sid, Guid ChildId, DateTimeOffset? MappedSince)
{
    public override string ToString() => nameof(SyncAccount);
}

/// <summary>
/// PolicyVersion is 0 without a stored policy. DeviceLimits hold for the calling PC, SharedLimits across all PCs.
/// </summary>
public sealed record SyncChild(
    Guid ChildId,
    int PolicyVersion,
    WeekdayLimits DeviceLimits,
    WeekdayLimits SharedLimits,
    IReadOnlyList<SyncGrant> Grants
);

/// <summary>Extra minutes for one family date. DeviceId is null when they hold on every PC.</summary>
public sealed record SyncGrant(DateOnly Date, int Minutes, Guid? DeviceId);

// The reason is a string, not an enum: an older PC must be able to read a reason added later.
public sealed record SyncRejectedInterval(Guid Id, string Reason);
