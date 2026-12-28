using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Policies.Contracts.Limits;

public sealed record ChildTimeLeft(IReadOnlyList<DeviceTimeLeft> Devices);

/// <summary>
/// SecondsLeft is null when no limit applies. NextChangeAt is the next time the values change without any use of the PC, in UTC.
/// </summary>
public sealed record DeviceTimeLeft(Guid DeviceId, long? SecondsLeft, bool AllowedNow, DateTimeOffset NextChangeAt);

public sealed record UnknownFamilyTimeZoneError : IError;

public union ChildTimeLeftResult(ChildTimeLeft, UnknownFamilyTimeZoneError);
