namespace Brushka.Usage.Application.Intervals;

/// <summary>Held until the unit of work of the scope commits.</summary>
public interface IUsageLock
{
    Task Acquire(Guid familyId, CancellationToken cancellationToken);
}
