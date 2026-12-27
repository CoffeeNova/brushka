namespace Brushka.Usage.Application.Intervals;

/// <summary>Orders the changes to the usage of one family. Held until the unit of work of the scope commits.</summary>
public interface IUsageLock
{
    Task Acquire(Guid familyId, CancellationToken cancellationToken);
}
