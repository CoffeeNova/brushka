namespace Brushka.Web.Panel.Api;

internal sealed record ApiRequest
{
    public required HttpMethod Method { get; init; }

    public required Uri Uri { get; init; }

    // Named in the log instead of the address, which can hold IDs and codes.
    public required string Operation { get; init; }

    public object? Content { get; init; }

    public string? IfMatch { get; init; }
}
