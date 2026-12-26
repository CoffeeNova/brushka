using Brushka.Identity.Application.IdentityProvider;

namespace Brushka.Identity.Infrastructure.IdentityProvider;

internal sealed class ProviderAvailability : IProviderAvailability
{
    private readonly IProviderMetadata _metadata;

    public ProviderAvailability(IProviderMetadata metadata)
    {
        _metadata = metadata;
    }

    public async Task Require(CancellationToken cancellationToken) =>
        await _metadata.Manager.GetConfigurationAsync(cancellationToken);
}
