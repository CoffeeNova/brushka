namespace Brushka.Policies.Contracts.Limits;

/// <summary>Devices holds every PC of the child once, also one without usage today.</summary>
public sealed record ChildUsage(
    Guid FamilyId,
    Guid ChildId,
    DateTimeOffset Now,
    string TimeZoneId,
    IReadOnlyList<DeviceUsedSeconds> Devices
);

public sealed record DeviceUsedSeconds(Guid DeviceId, long Seconds);
