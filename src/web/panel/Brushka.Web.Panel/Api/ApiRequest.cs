namespace Brushka.Web.Panel.Api;

internal sealed record ApiRequest
{
    public required HttpMethod Method { get; init; }

    public required Uri Uri { get; init; }

    public required string Operation { get; init; }

    public ApiContent? Content { get; init; }

    public string? IfMatch { get; init; }

    public static ApiRequest Create(HttpMethod method, string path, string operation) =>
        new()
        {
            Method = method,
            Uri = new Uri(path, UriKind.Relative),
            Operation = operation,
        };
}
