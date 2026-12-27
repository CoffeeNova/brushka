using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.UnitTests.Intervals;

internal static class TestIntervals
{
    // An accepted interval of a new account and child.
    public static UsageInterval Create(DateTimeOffset startedAt, long duration)
    {
        var account = new UsageAccount(Guid.NewGuid(), "S-1-5-21-1-2-3-1001", Guid.NewGuid(), MappedSince: null);
        var device = new UsageDevice(Guid.NewGuid(), Guid.NewGuid(), [account]);
        return UsageInterval.Create(
            device,
            account,
            new ReportedInterval(Guid.NewGuid(), account.Sid, startedAt, duration)
        );
    }
}
