using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Families.Application.Children.Models;
using Mediator;

namespace Brushka.Families.Application.Children.GetChild;

public sealed record GetChildQuery(Guid FamilyId, Guid ChildId) : IQuery<GetChildResult>;

public union GetChildResult(ChildProfileModel, NotFoundError);
