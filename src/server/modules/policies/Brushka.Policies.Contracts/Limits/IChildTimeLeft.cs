namespace Brushka.Policies.Contracts.Limits;

public interface IChildTimeLeft
{
    /// <summary>One entry per PC in usage.</summary>
    Task<ChildTimeLeftResult> Evaluate(ChildUsage usage, CancellationToken cancellationToken);
}
