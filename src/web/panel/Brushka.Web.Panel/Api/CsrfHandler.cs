using Brushka.Shared.Contracts.Panel;

namespace Brushka.Web.Panel.Api;

internal sealed class CsrfHandler : DelegatingHandler
{
    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        request.Headers.Add(CsrfHeader.Name, CsrfHeader.Value);
        return base.SendAsync(request, cancellationToken);
    }
}
