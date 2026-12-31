namespace Brushka.Devices.Application.Devices.Models;

public sealed record DeviceModel(
    Guid Id,
    string Name,
    string Platform,
    string OsVersion,
    string ClientVersion,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastSyncAt
);
