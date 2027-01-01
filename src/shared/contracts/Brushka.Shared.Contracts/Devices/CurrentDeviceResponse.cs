namespace Brushka.Shared.Contracts.Devices;

public sealed record CurrentDeviceResponse(
    Guid Id,
    string Name,
    string Platform,
    string OsVersion,
    string ClientVersion,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastSyncAt,
    string FamilyName
);
