using Brushka.Shared.Contracts.Policies;

namespace Brushka.Shared.Contracts.Sync;

/// <summary>Sent intervals not in RejectedIntervals are stored. Send neither kind again.</summary>
public sealed record SyncResponse(
    DateTimeOffset ServerTime,
    string TimeZone,
    IReadOnlyList<SyncAccount> Accounts,
    IReadOnlyList<SyncChild> Children,
    IReadOnlyList<SyncRejectedInterval> RejectedIntervals
)
{
    // Keeps SIDs out of logs.
    public override string ToString() => nameof(SyncResponse);
}

/// <summary>MappedSince is null when usage of any time counts for the child.</summary>
public sealed record SyncAccount(string Sid, Guid ChildId, DateTimeOffset? MappedSince)
{
    public override string ToString() => nameof(SyncAccount);
}

/// <summary>PolicyVersion is 0 without a stored policy.</summary>
public sealed record SyncChild(
    Guid ChildId,
    int PolicyVersion,
    WeekdayLimits DeviceLimits,
    WeekdayLimits SharedLimits,
    IReadOnlyList<SyncGrant> Grants
);

/// <summary>DeviceId is null when the minutes hold on every PC.</summary>
public sealed record SyncGrant(DateOnly Date, int Minutes, Guid? DeviceId);

// ADR-0010, sync on the server.
public sealed record SyncRejectedInterval(Guid Id, string Reason);
