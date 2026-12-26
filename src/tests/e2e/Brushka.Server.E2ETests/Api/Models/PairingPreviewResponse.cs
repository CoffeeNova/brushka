namespace Brushka.Server.E2ETests.Api.Models;

internal sealed record PairingPreviewResponse(string OsVersion, string ClientVersion, DateTimeOffset StartedAt);
