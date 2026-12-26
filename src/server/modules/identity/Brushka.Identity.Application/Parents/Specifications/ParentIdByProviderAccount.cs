using Ardalis.Specification;
using Brushka.Identity.Application.IdentityProvider;
using Brushka.Identity.Domain.Parents;

namespace Brushka.Identity.Application.Parents.Specifications;

public sealed class ParentIdByProviderAccount : Specification<Parent, Guid?>
{
    public ParentIdByProviderAccount(ProviderAccount account)
    {
        ArgumentNullException.ThrowIfNull(account);
        Query.ByProviderAccount(account);
        Query.Select(parent => parent.Id);
    }
}
