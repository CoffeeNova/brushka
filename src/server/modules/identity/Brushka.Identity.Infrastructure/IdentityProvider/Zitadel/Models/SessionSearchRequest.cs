namespace Brushka.Identity.Infrastructure.IdentityProvider.Zitadel.Models;

internal sealed record SessionSearchRequest(IReadOnlyList<SessionQuery> Queries);
