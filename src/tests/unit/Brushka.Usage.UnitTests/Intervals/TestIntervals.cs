using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.UnitTests.Intervals;

internal static class TestIntervals
{
    public const string Sid = "S-1-5-21-1-2-3-1001";

    public static ReportedInterval Reported(DateTimeOffset startedAt, long duration) =>
        new(Guid.NewGuid(), Sid, startedAt, duration);

    // An accepted interval of a new account and child.
    public static UsageInterval Create(DateTimeOffset startedAt, long duration)
    {
        var account = new UsageAccount(Guid.NewGuid(), Sid, Guid.NewGuid(), MappedSince: null);
        var device = new UsageDevice(Guid.NewGuid(), Guid.NewGuid(), [account]);
        return UsageInterval.Create(device, account, Reported(startedAt, duration));
    }

    // An accepted interval of a new account, with the IDs that the specifications select by.
    public static UsageInterval Of(Guid familyId, Guid deviceId, Guid childId, Guid? intervalId = null)
    {
        var account = new UsageAccount(Guid.NewGuid(), Sid, childId, MappedSince: null);
        var device = new UsageDevice(familyId, deviceId, [account]);
        var reported = new ReportedInterval(intervalId ?? Guid.NewGuid(), Sid, DateTimeOffset.UnixEpoch, 1000);
        return UsageInterval.Create(device, account, reported);
    }
}
