using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.BuildingBlocks.Infrastructure.Jobs;

public sealed record CleanupCompleted;

public sealed record CleanupIncompleteError(int FailedRows) : IError;

public union CleanupJobResult(CleanupCompleted, CleanupIncompleteError);
