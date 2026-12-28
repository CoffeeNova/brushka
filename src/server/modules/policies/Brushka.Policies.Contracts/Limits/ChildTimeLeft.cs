using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Policies.Contracts.Limits;

public sealed record ChildTimeLeft(IReadOnlyList<DeviceTimeLeft> Devices);

/// <summary>
/// SecondsLeft is null when no limit applies. NextChangeAt: when the answer changes also if nobody plays, in UTC.
/// </summary>
public sealed record DeviceTimeLeft(Guid DeviceId, long? SecondsLeft, bool AllowedNow, DateTimeOffset NextChangeAt);

public sealed record UnknownFamilyTimeZoneError : IError;

public union ChildTimeLeftResult(ChildTimeLeft, UnknownFamilyTimeZoneError);
