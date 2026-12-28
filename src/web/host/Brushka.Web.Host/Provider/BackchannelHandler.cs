using Brushka.Web.Host.Configuration;
using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.Provider;

// Keeps the provider's public host in the Host header, so the provider still answers as its public address: the issuer
// and every endpoint in the discovery document stay the ones that the tokens and the browser use.
internal sealed class BackchannelHandler : DelegatingHandler
{
    private readonly IOptions<OidcOptions> _options;

    public BackchannelHandler(IOptions<OidcOptions> options)
    {
        _options = options;
    }

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request,
        CancellationToken cancellationToken
    )
    {
        var options = _options.Value;
        var authority = new Uri(options.Authority);
        if (!string.IsNullOrEmpty(options.BackchannelAddress) && IsSameOrigin(request.RequestUri, authority))
            Redirect(request, new Uri(options.BackchannelAddress), authority);

        return base.SendAsync(request, cancellationToken);
    }

    private static bool IsSameOrigin(Uri? address, Uri authority) =>
        Uri.Compare(
            address,
            authority,
            UriComponents.SchemeAndServer,
            UriFormat.Unescaped,
            StringComparison.OrdinalIgnoreCase
        ) == 0;

    private static void Redirect(HttpRequestMessage request, Uri backchannel, Uri authority)
    {
        request.RequestUri = new UriBuilder(request.RequestUri!)
        {
            Scheme = backchannel.Scheme,
            Host = backchannel.Host,
            Port = backchannel.Port,
        }.Uri;
        request.Headers.Host = authority.Authority;
    }
}
