namespace Brushka.Identity.Application.IdentityProvider;

public interface IProviderAvailability
{
    Task Require(CancellationToken cancellationToken);
}
