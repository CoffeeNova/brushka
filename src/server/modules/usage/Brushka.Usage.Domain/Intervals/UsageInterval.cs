using Brushka.BuildingBlocks.Domain;

namespace Brushka.Usage.Domain.Intervals;

public sealed class UsageInterval : AggregateRoot, IFamilyOwned
{
    private UsageInterval() { }

    public Guid FamilyId { get; private set; }

    public Guid DeviceId { get; private set; }

    public Guid DeviceAccountId { get; private set; }

    // Stored, not looked up: the account can get another child or be deleted before its usage expires.
    public Guid ChildId { get; private set; }

    /// <summary>The ID the PC gave the interval, unique only within that PC.</summary>
    public Guid IntervalId { get; private set; }

    /// <summary>In UTC, in whole milliseconds.</summary>
    public DateTimeOffset StartedAt { get; private set; }

    public long DurationMilliseconds { get; private set; }

    internal static UsageInterval Create(UsageDevice device, UsageAccount account, ReportedInterval reported) =>
        new()
        {
            FamilyId = device.FamilyId,
            DeviceId = device.DeviceId,
            DeviceAccountId = account.AccountId,
            ChildId = account.ChildId,
            IntervalId = reported.IntervalId,
            StartedAt = ToWholeMilliseconds(reported.StartedAt),
            DurationMilliseconds = reported.DurationMilliseconds,
        };

    // Days start at a whole millisecond, so the shares of the days add up exactly to the duration.
    private static DateTimeOffset ToWholeMilliseconds(DateTimeOffset time)
    {
        var utc = time.ToUniversalTime();
        return utc.AddTicks(-(utc.Ticks % TimeSpan.TicksPerMillisecond));
    }
}
