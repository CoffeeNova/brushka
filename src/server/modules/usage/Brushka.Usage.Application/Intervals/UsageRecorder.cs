using Brushka.BuildingBlocks.Application.Data;
using Brushka.Usage.Domain.Days;
using Brushka.Usage.Domain.Intervals;
using Microsoft.Extensions.Logging;

namespace Brushka.Usage.Application.Intervals;

internal sealed class UsageRecorder : IUsageRecorder
{
    private readonly IReadRepository<UsageInterval> _stored;
    private readonly IRepository<UsageInterval> _intervals;
    private readonly IRepository<DailyUsage> _days;
    private readonly TimeProvider _clock;
    private readonly ILogger<UsageRecorder> _logger;

    public UsageRecorder(
        IReadRepository<UsageInterval> stored,
        IRepository<UsageInterval> intervals,
        IRepository<DailyUsage> days,
        TimeProvider clock,
        ILogger<UsageRecorder> logger
    )
    {
        _stored = stored;
        _intervals = intervals;
        _days = days;
        _clock = clock;
        _logger = logger;
    }

    public async Task<UsageDecision> Record(
        UsageDevice device,
        IReadOnlyList<ReportedInterval> reported,
        string timeZoneId,
        CancellationToken cancellationToken
    )
    {
        var ids = reported.Select(interval => interval.IntervalId).ToList();
        var storedIds = await _stored.List(new StoredIntervalIds(device.DeviceId, ids), cancellationToken);
        var decision = UsageIntake.Decide(device, reported, storedIds.ToHashSet(), _clock.GetUtcNow());
        foreach (var interval in decision.Accepted)
            _intervals.Add(interval);

        await AddToDays(device.FamilyId, decision.Accepted, timeZoneId, cancellationToken);
        return decision;
    }

    private async Task AddToDays(
        Guid familyId,
        IReadOnlyList<UsageInterval> accepted,
        string timeZoneId,
        CancellationToken cancellationToken
    )
    {
        var shares = new List<IntervalShare>();
        foreach (var interval in accepted)
        {
            if (DayShares.Of(interval, timeZoneId) is not DayShareList days)
            {
                // Refusing the sync instead would keep new rules from the PC.
                _logger.LogError("Family {FamilyId} has an unknown time zone: stored usage without totals.", familyId);
                return;
            }

            shares.AddRange(days.Shares.Select(share => new IntervalShare(interval, share)));
        }

        await AddShares(shares, cancellationToken);
    }

    private async Task AddShares(IReadOnlyList<IntervalShare> shares, CancellationToken cancellationToken)
    {
        if (shares.Count == 0)
            return;

        var days = await LoadDays(shares, cancellationToken);
        foreach (var (interval, share) in shares)
        {
            var key = new DayKey(interval.DeviceAccountId, interval.ChildId, share.Date);
            if (!days.TryGetValue(key, out var day))
            {
                day = DailyUsage.Create(interval, share.Date);
                days.Add(key, day);
                _days.Add(day);
            }

            day.Add(share.Milliseconds);
        }
    }

    private async Task<Dictionary<DayKey, DailyUsage>> LoadDays(
        IReadOnlyList<IntervalShare> shares,
        CancellationToken cancellationToken
    )
    {
        var accountIds = shares.Select(share => share.Interval.DeviceAccountId).Distinct().ToList();
        var dates = shares.Select(share => share.Share.Date).Distinct().ToList();
        var days = await _days.List(new DailyUsageOfAccounts(accountIds, dates), cancellationToken);
        return days.ToDictionary(day => new DayKey(day.DeviceAccountId, day.ChildId, day.Date));
    }

    private sealed record IntervalShare(UsageInterval Interval, DayShare Share);

    private sealed record DayKey(Guid AccountId, Guid ChildId, DateOnly Date);
}
