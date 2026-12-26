namespace Brushka.Shared.Contracts.Identity.Parents;

public sealed record ParentResponse(Guid ParentId, bool EmailVerified, string? Login);
