using Brushka.BuildingBlocks.Contracts.Errors;
using Mediator;

namespace Brushka.Families.Application.Children.RemoveChild;

public sealed record RemoveChildCommand(Guid FamilyId, Guid ChildId) : ICommand<RemoveChildResult>;

public union RemoveChildResult(ChildRemoved, NotFoundError);

public sealed record ChildRemoved;
