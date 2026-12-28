namespace Brushka.Server.E2ETests.Api.Models;

internal sealed record SyncResponse(
    string TimeZone,
    SyncAccountResponse[] Accounts,
    SyncChildResponse[] Children,
    SyncRejectedIntervalResponse[] RejectedIntervals
);

internal sealed record SyncAccountResponse(string Sid, Guid ChildId, DateTimeOffset? MappedSince)
{
    public override string ToString() => nameof(SyncAccountResponse);
}

internal sealed record SyncChildResponse(Guid ChildId, Dictionary<string, int?> SharedLimits);

internal sealed record SyncRejectedIntervalResponse(Guid Id, string Reason);
