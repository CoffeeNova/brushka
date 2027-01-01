using Microsoft.Extensions.Options;

namespace Brushka.Windows.Application.Pairing;

internal sealed class ConfirmationLinks : IConfirmationLinks
{
    private readonly IOptions<PairingOptions> _options;

    public ConfirmationLinks(IOptions<PairingOptions> options)
    {
        _options = options;
    }

    public string ForCode(string userCode)
    {
        var page = new Uri(_options.Value.ConfirmationPage!, UriKind.Absolute);
        return $"{page.AbsoluteUri}?code={Uri.EscapeDataString(userCode)}";
    }
}
