using System.Net;

namespace Brushka.E2ETests.Support.Stack;

// Answers every request with 200, except those to the unavailable port.
internal sealed class ProbeHandler : HttpMessageHandler
{
    private readonly int? _unavailablePort;

    public ProbeHandler(int? unavailablePort = null)
    {
        _unavailablePort = unavailablePort;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    ) =>
        Task.FromResult(
            new HttpResponseMessage(
                request.RequestUri!.Port == _unavailablePort ? HttpStatusCode.ServiceUnavailable : HttpStatusCode.OK
            )
        );
}
