using Brushka.Families.Application.Families.Models;
using Mediator;

namespace Brushka.Families.Application.Families.ListFamilies;

public sealed record ListFamiliesQuery : IQuery<IReadOnlyList<FamilySummaryModel>>;
