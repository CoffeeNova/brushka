namespace Brushka.Web.Panel.Api;

internal sealed record ApiRequest
{
    public required HttpMethod Method { get; init; }

    public required Uri Uri { get; init; }

    public required string Operation { get; init; }

    public object? Content { get; init; }

    public string? IfMatch { get; init; }
}
