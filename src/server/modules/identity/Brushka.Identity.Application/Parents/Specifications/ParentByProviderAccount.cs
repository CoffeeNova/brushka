using Ardalis.Specification;
using Brushka.Identity.Application.IdentityProvider;
using Brushka.Identity.Domain.Parents;

namespace Brushka.Identity.Application.Parents.Specifications;

public sealed class ParentByProviderAccount : Specification<Parent>
{
    public ParentByProviderAccount(ProviderAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);
        Query.ByProviderAccount(account);
    }
}
