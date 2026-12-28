using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Brushka.Shared.Contracts.Sync;

public sealed record SyncRequest(
    [property: JsonRequired, Required, MaxLength(SyncFields.MaxIntervals)] IReadOnlyList<SyncInterval> Intervals
)
{
    // Keeps SIDs and times of use out of logs.
    public override string ToString() => nameof(SyncRequest);
}

// A silent default would count wrong usage. An empty SID passes, so that it does not refuse the whole batch.
public sealed record SyncInterval(
    [property: JsonRequired] Guid Id,
    [property: JsonRequired, Required(AllowEmptyStrings = true)] string Sid,
    [property: JsonRequired] DateTimeOffset StartedAt,
    [property: JsonRequired] long DurationMilliseconds
)
{
    public override string ToString() => nameof(SyncInterval);
}
