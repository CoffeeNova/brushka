namespace Brushka.BuildingBlocks.Infrastructure.Http;

internal static class ApiRequestOptions
{
    public static readonly HttpRequestOptionsKey<string> Operation = new("Brushka.Operation");

    public static readonly HttpRequestOptionsKey<bool> Retryable = new("Brushka.Retryable");
}
