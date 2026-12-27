using Brushka.Shared.Policy.Days;
using Brushka.Usage.Domain.Intervals;

namespace Brushka.Usage.Domain.Days;

public static class DayShares
{
    /// <summary>Divides the interval among the family days it touches.</summary>
    public static DaySharesResult Of(UsageInterval interval, string timeZoneId)
    {
        ArgumentNullException.ThrowIfNull(interval);
        var duration = TimeSpan.FromMilliseconds(interval.DurationMilliseconds);
        var end = interval.StartedAt + duration;
        var shares = new List<DayShare>();
        for (var moment = interval.StartedAt; moment < end; )
        {
            if (FamilyCalendar.Day(moment, timeZoneId) is not FamilyDay day)
                return new UnknownTimeZoneError(timeZoneId);

            var share = day.Overlap(interval.StartedAt, duration);
            shares.Add(new DayShare(day.Date, share.Ticks / TimeSpan.TicksPerMillisecond));
            moment = day.End;
        }

        return new DayShareList(shares);
    }
}

public sealed record DayShare(DateOnly Date, long Milliseconds);

public sealed record DayShareList(IReadOnlyList<DayShare> Shares);

public union DaySharesResult(DayShareList, UnknownTimeZoneError);
