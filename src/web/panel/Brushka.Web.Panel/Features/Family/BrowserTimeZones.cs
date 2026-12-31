namespace Brushka.Web.Panel.Features.Family;

internal sealed class BrowserTimeZones : ITimeZones
{
    private readonly TimeProvider _time;

    public BrowserTimeZones(TimeProvider time)
    {
        _time = time;
    }

    public string LocalId => _time.LocalTimeZone.Id;

    public IReadOnlyList<TimeZoneChoice> List()
    {
        var now = _time.GetUtcNow();
        return
        [
            .. TimeZoneInfo
                .GetSystemTimeZones()
                .Append(_time.LocalTimeZone)
                .DistinctBy(zone => zone.Id)
                .OrderBy(zone => zone.Id, StringComparer.Ordinal)
                .Select(zone => new TimeZoneChoice(zone.Id, Label(zone, now))),
        ];
    }

    private static string Label(TimeZoneInfo zone, DateTimeOffset now)
    {
        var offset = zone.GetUtcOffset(now);
        var sign = offset < TimeSpan.Zero ? '-' : '+';
        return $"{zone.Id} (UTC{sign}{offset:hh\\:mm})";
    }
}
