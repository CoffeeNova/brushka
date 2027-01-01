using Brushka.Shared.Contracts.Usage;
using Microsoft.Extensions.Localization;

namespace Brushka.Web.Panel.Features.Rules;

internal sealed class DurationText : IDurationText
{
    private const int MinutesPerHour = 60;
    private const int SecondsPerMinute = 60;

    public DurationText(IStringLocalizer<RulesText> text)
    {
        Text = text;
    }

    public string Limit(int? minutes) =>
        minutes switch
        {
            null => Text["NoLimit"],
            0 => Text["NotAllowed"],
            { } limit => Duration(limit),
        };

    public string Used(long seconds) =>
        seconds is > 0 and < SecondsPerMinute ? Text["LessThanMinute"] : Duration(seconds / SecondsPerMinute);

    // Rounded up, so that used and left add up to the limit.
    public string Left(DeviceStatusResponse device) =>
        device.SecondsLeft switch
        {
            null => Text["NoLimitToday"],
            <= 0 => Text["NoTimeLeft"],
            { } seconds => Text["LeftToday", Duration((seconds + SecondsPerMinute - 1) / SecondsPerMinute)],
        };

    // Not a field: a test finds the used keys by this name.
    private IStringLocalizer<RulesText> Text { get; }

    private string Duration(long minutes)
    {
        var hours = minutes / MinutesPerHour;
        var rest = minutes % MinutesPerHour;
        return (hours, rest) switch
        {
            (0, _) => Text["OnlyMinutes", rest],
            (_, 0) => Text["OnlyHours", hours],
            _ => Text["HoursAndMinutes", hours, rest],
        };
    }
}
