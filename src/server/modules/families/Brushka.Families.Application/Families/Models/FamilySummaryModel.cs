using Brushka.Families.Domain.Families;

namespace Brushka.Families.Application.Families.Models;

public sealed record FamilySummaryModel(Guid Id, string Name, FamilyRole Role);
