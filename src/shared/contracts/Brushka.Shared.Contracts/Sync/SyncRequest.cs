using System.ComponentModel.DataAnnotations;
using System.Text.Json.Serialization;

namespace Brushka.Shared.Contracts.Sync;

public sealed record SyncRequest(
    [property: JsonRequired, Required, MaxLength(SyncFields.MaxIntervals)] IReadOnlyList<SyncInterval> Intervals
)
{
    // The SIDs and times of use must never reach a log.
    public override string ToString() => nameof(SyncRequest);
}

// Every field is required in the JSON: a silent default would count wrong usage. An empty SID passes, so that it is
// rejected alone and does not refuse the whole batch.
public sealed record SyncInterval(
    [property: JsonRequired] Guid Id,
    [property: JsonRequired, Required(AllowEmptyStrings = true)] string Sid,
    [property: JsonRequired] DateTimeOffset StartedAt,
    [property: JsonRequired] long DurationMilliseconds
)
{
    public override string ToString() => nameof(SyncInterval);
}
