using System.Security.Claims;

namespace Brushka.Families.Contracts.Callers;

public interface ICallerResolver
{
    Task Resolve(ClaimsPrincipal user, CancellationToken cancellationToken);
}
