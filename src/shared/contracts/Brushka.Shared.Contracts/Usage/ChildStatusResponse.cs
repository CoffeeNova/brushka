namespace Brushka.Shared.Contracts.Usage;

public sealed record ChildStatusResponse(
    DateOnly LocalDate,
    long UsedSeconds,
    IReadOnlyList<DeviceStatusResponse> Devices
);

/// <summary>SecondsLeft is null exactly when IsUnlimited is true. NextChangeAt: when the answer changes also if nobody plays.</summary>
public sealed record DeviceStatusResponse(
    Guid DeviceId,
    long UsedSeconds,
    bool IsUnlimited,
    long? SecondsLeft,
    bool AllowedNow,
    DateTimeOffset NextChangeAt
);
