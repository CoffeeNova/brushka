namespace Brushka.BuildingBlocks.Contracts.Errors;

public sealed record ValidationError(IReadOnlyList<string> Errors) : IError;
