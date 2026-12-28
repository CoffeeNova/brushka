using System.Net;
using System.Text;

namespace Brushka.Web.Panel.UnitTests.Api;

internal sealed class ScriptedHandler : HttpMessageHandler
{
    private readonly Func<CancellationToken, Task<HttpResponseMessage>> _answer;
    private readonly List<HttpRequestMessage> _requests = [];

    private ScriptedHandler(Func<CancellationToken, Task<HttpResponseMessage>> answer)
    {
        _answer = answer;
    }

    public IReadOnlyList<HttpRequestMessage> Requests => _requests;

    public static ScriptedHandler Answers(
        HttpStatusCode status,
        string body = "",
        string contentType = "application/json"
    ) =>
        new(_ =>
        {
            var content = new ByteArrayContent(Encoding.UTF8.GetBytes(body));
            content.Headers.TryAddWithoutValidation("Content-Type", contentType);
            return Task.FromResult(new HttpResponseMessage(status) { Content = content });
        });

    public static ScriptedHandler Throws(Exception exception) =>
        new(_ => Task.FromException<HttpResponseMessage>(exception));

    public static ScriptedHandler Hangs() =>
        new(async cancellationToken =>
        {
            await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
            return new HttpResponseMessage(HttpStatusCode.OK);
        });

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        _requests.Add(request);
        return _answer(cancellationToken);
    }
}
