using Brushka.Shared.Policy.Days;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Domain.Days;

public static class DeviceDayUsage
{
    /// <summary>One entry per PC of the accounts, ordered by ID, also for a PC without usage.</summary>
    public static IReadOnlyList<DeviceSeconds> Of(
        IReadOnlyList<CountedAccount> accounts,
        IReadOnlyList<UsageSpan> spans,
        FamilyDay day
    )
    {
        ArgumentNullException.ThrowIfNull(accounts);
        ArgumentNullException.ThrowIfNull(spans);
        ArgumentNullException.ThrowIfNull(day);
        var spansByAccount = spans.ToLookup(span => span.AccountId);
        var devices = accounts.GroupBy(
            account => account.DeviceId,
            account => TicksOf(account, spansByAccount[account.AccountId], day)
        );
        return
        [
            .. devices
                .OrderBy(device => device.Key)
                .Select(device => new DeviceSeconds(device.Key, device.Sum() / TimeSpan.TicksPerSecond)),
        ];
    }

    private static long TicksOf(CountedAccount account, IEnumerable<UsageSpan> spans, FamilyDay day)
    {
        // Stored starts are cut to whole milliseconds, so an interval that began with the mapping would be left out.
        DateTimeOffset? since = account.MappedSince is { } mapped ? UsageInterval.ToWholeMilliseconds(mapped) : null;
        return spans
            .Where(span => since is null || span.StartedAt >= since)
            .Sum(span => day.Overlap(span.StartedAt, TimeSpan.FromMilliseconds(span.DurationMilliseconds)).Ticks);
    }
}

/// <summary>MappedSince is null when all usage of the account counts.</summary>
public sealed record CountedAccount(Guid AccountId, Guid DeviceId, DateTimeOffset? MappedSince);

public sealed record UsageSpan(Guid AccountId, DateTimeOffset StartedAt, long DurationMilliseconds);

public sealed record DeviceSeconds(Guid DeviceId, long Seconds);
