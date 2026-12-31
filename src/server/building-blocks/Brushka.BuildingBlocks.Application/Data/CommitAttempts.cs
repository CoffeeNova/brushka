using System.Diagnostics;
using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.BuildingBlocks.Application.Data;

/// <summary>
/// Repeats an attempt that lost a race, up to three attempts, then throws. Each attempt must read its data again.
/// </summary>
public static class CommitAttempts
{
    private const int Max = 3;

    public static Task Run(Func<CancellationToken, Task<CommitResult>> attempt, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(attempt);
        return Run(token => Commit(attempt, token), cancellationToken);
    }

    public static async Task<TResult> Run<TResult>(
        Func<CancellationToken, Task<AttemptResult<TResult>>> attempt,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(attempt);
        for (var number = 0; number < Max; number++)
        {
            var result = await attempt(cancellationToken);
            if (result is AttemptFinished<TResult> finished)
                return finished.Result;
        }

        throw new InvalidOperationException($"The data kept changing during {Max} attempts.");
    }

    public static async Task<AttemptResult<TResult>> Finish<TResult>(
        IModuleCommits commits,
        TResult result,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(commits);
        var commit = await commits.Commit(cancellationToken);
        if (commit is ConflictError conflict)
            return conflict;

        return new AttemptFinished<TResult>(result);
    }

    private static async Task<AttemptResult<ChangesCommitted>> Commit(
        Func<CancellationToken, Task<CommitResult>> attempt,
        CancellationToken cancellationToken
    )
    {
        var result = await attempt(cancellationToken);
        return result switch
        {
            ChangesCommitted committed => new AttemptFinished<ChangesCommitted>(committed),
            ConflictError conflict => conflict,
            null => throw new UnreachableException(),
        };
    }
}

public sealed record AttemptFinished<TResult>(TResult Result);

public union AttemptResult<TResult>(AttemptFinished<TResult>, ConflictError);
