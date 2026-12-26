using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Families.Application.Children.Models;
using Mediator;

namespace Brushka.Families.Application.Children.AddChild;

public sealed record AddChildCommand(Guid FamilyId, string DisplayName, string? Avatar) : ICommand<AddChildResult>;

public union AddChildResult(ChildProfileModel, ValidationError, NotFoundError);
