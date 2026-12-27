using Brushka.BuildingBlocks.Domain;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Domain.Days;

// Stored, not summed on each read: the intervals are deleted long before the daily totals.
public sealed class DailyUsage : AggregateRoot, IFamilyOwned
{
    private DailyUsage() { }

    public Guid FamilyId { get; private set; }

    public Guid DeviceId { get; private set; }

    public Guid DeviceAccountId { get; private set; }

    public Guid ChildId { get; private set; }

    /// <summary>Local date in the family time zone.</summary>
    public DateOnly Date { get; private set; }

    public long DurationMilliseconds { get; private set; }

    /// <summary>An empty day of the account and child of the interval.</summary>
    public static DailyUsage Create(UsageInterval interval, DateOnly date)
    {
        ArgumentNullException.ThrowIfNull(interval);
        return new DailyUsage
        {
            FamilyId = interval.FamilyId,
            DeviceId = interval.DeviceId,
            DeviceAccountId = interval.DeviceAccountId,
            ChildId = interval.ChildId,
            Date = date,
        };
    }

    public void Add(long milliseconds)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(milliseconds, 1);
        DurationMilliseconds += milliseconds;
    }
}
