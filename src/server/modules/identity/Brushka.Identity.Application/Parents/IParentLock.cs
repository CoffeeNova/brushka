using Brushka.Identity.Application.IdentityProvider;

namespace Brushka.Identity.Application.Parents;

public interface IParentLock
{
    Task Acquire(ProviderAccount account, CancellationToken cancellationToken);
}
