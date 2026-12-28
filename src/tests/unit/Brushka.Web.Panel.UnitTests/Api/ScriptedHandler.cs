using System.Net;
using System.Text;

namespace Brushka.Web.Panel.UnitTests.Api;

internal sealed class ScriptedHandler : HttpMessageHandler
{
    private readonly Func<CancellationToken, Task<HttpResponseMessage>> _answer;
    private readonly List<HttpRequestMessage> _requests = [];
    private readonly List<string?> _bodies = [];

    private ScriptedHandler(Func<CancellationToken, Task<HttpResponseMessage>> answer)
    {
        _answer = answer;
    }

    public IReadOnlyList<HttpRequestMessage> Requests => _requests;

    public IReadOnlyList<string?> Bodies => _bodies;

    public static ScriptedHandler Answers(
        HttpStatusCode status,
        string body = "",
        string contentType = "application/json",
        string? eTag = null
    ) =>
        new(_ =>
        {
            var content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
            content.Headers.TryAddWithoutValidation("Content-Type", contentType);
            var response = new HttpResponseMessage(status) { Content = content };
            if (eTag is not null)
                response.Headers.TryAddWithoutValidation("ETag", eTag);
            return Task.FromResult(response);
        });

    public static ScriptedHandler Throws(Exception exception) =>
        new(_ => Task.FromException<HttpResponseMessage>(exception));

    public static ScriptedHandler Hangs() =>
        new(async cancellationToken =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

    protected override async Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        _requests.Add(request);
        // Read now, because the client disposes the content after the request.
        _bodies.Add(request.Content is { } content ? await content.ReadAsStringAsync(cancellationToken) : null);
        return await _answer(cancellationToken);
    }
}
