using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Families.Application.Children.Models;
using Mediator;

namespace Brushka.Families.Application.Children.UpdateChild;

public sealed record UpdateChildCommand(Guid FamilyId, Guid ChildId, string DisplayName, string? Avatar)
    : ICommand<UpdateChildResult>;

public union UpdateChildResult(ChildProfileModel, ValidationError, NotFoundError);
