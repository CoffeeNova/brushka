using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Families.Application.Families.Models;
using Mediator;

namespace Brushka.Families.Application.Families.CreateFamily;

public sealed record CreateFamilyCommand(string Name, string TimeZone) : ICommand<CreateFamilyResult>;

public union CreateFamilyResult(FamilyModel, ValidationError, ConflictError);
