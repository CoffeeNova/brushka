namespace Brushka.Server.E2ETests.Api.Models;

internal sealed record DeviceResponse(
    Guid Id,
    string Name,
    string Platform,
    string OsVersion,
    string ClientVersion,
    DateTimeOffset CreatedAt,
    DateTimeOffset? LastSyncAt
);
