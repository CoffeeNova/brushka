using System.Net;
using Microsoft.Extensions.Options;

namespace Brushka.Web.Host.Configuration;

internal sealed class ProxyOptionsValidator : IValidateOptions<ProxyOptions>
{
    private const string Failure =
        $"{ProxyOptions.SectionName}:{nameof(ProxyOptions.TrustedNetworks)} must contain valid CIDR ranges.";

    public ValidateOptionsResult Validate(string? name, ProxyOptions options)
    {
        ArgumentNullException.ThrowIfNull(options);
        return options.TrustedNetworks.All(network => IPNetwork.TryParse(network, out _))
            ? ValidateOptionsResult.Success
            : ValidateOptionsResult.Fail(Failure);
    }
}
