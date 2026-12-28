namespace Brushka.Shared.Contracts.Usage;

public sealed record ChildStatusResponse(
    DateOnly LocalDate,
    long UsedSeconds,
    IReadOnlyList<DeviceStatusResponse> Devices
);

/// <summary>SecondsLeft is null exactly when IsUnlimited is true. NextChangeAt is the next time the values change without any use of the PC.</summary>
public sealed record DeviceStatusResponse(
    Guid DeviceId,
    long UsedSeconds,
    bool IsUnlimited,
    long? SecondsLeft,
    bool AllowedNow,
    DateTimeOffset NextChangeAt
);
