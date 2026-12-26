using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Families.Application.Families.Models;
using Mediator;

namespace Brushka.Families.Application.Families.GetFamily;

public sealed record GetFamilyQuery(Guid FamilyId) : IQuery<GetFamilyResult>;

public union GetFamilyResult(FamilyModel, NotFoundError);
