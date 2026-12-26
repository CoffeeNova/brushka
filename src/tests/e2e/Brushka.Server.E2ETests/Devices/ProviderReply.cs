using System.Net;

namespace Brushka.Server.E2ETests.Devices;

internal sealed record ProviderReply(HttpStatusCode Status, IReadOnlyList<string> FieldNames, string? AccessToken)
{
    public override string ToString() => $"HTTP {(int)Status}";
}
