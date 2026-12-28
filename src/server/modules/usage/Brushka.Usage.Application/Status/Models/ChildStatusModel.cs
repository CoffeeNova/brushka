namespace Brushka.Usage.Application.Status.Models;

public sealed record ChildStatusModel(DateOnly LocalDate, long UsedSeconds, IReadOnlyList<DeviceStatusModel> Devices);

public sealed record DeviceStatusModel(
    Guid DeviceId,
    long UsedSeconds,
    long? SecondsLeft,
    bool AllowedNow,
    DateTimeOffset NextChangeAt
)
{
    public bool IsUnlimited => SecondsLeft is null;
}
