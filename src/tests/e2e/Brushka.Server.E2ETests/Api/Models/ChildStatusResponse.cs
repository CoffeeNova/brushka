namespace Brushka.Server.E2ETests.Api.Models;

internal sealed record ChildStatusResponse(long UsedSeconds, DeviceStatusResponse[] Devices);

internal sealed record DeviceStatusResponse(
    Guid DeviceId,
    long UsedSeconds,
    bool IsUnlimited,
    long? SecondsLeft,
    bool AllowedNow
);
