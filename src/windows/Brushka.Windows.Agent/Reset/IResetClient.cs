namespace Brushka.Windows.Agent.Reset;

internal sealed record ResetConfirmed;

// The service said no, or nothing in time. It may still have done the reset.
internal sealed record ResetNotDoneError;

internal union ResetResult(ResetConfirmed, ResetNotDoneError);

internal interface IResetClient
{
    Task<ResetResult> Reset(CancellationToken cancellationToken);
}
