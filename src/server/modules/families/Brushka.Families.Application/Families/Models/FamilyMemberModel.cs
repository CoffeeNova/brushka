using Brushka.Families.Domain.Families;

namespace Brushka.Families.Application.Families.Models;

// Login and Email are null while the parent has none or the profile is unknown (deleted account).
public sealed record FamilyMemberModel(Guid ParentId, FamilyRole Role, string? Login, string? Email);
