using Microsoft.Extensions.Localization;

namespace Brushka.Web.Panel.Features.Rules;

// Not from the culture: a browser with another language has English texts, and the days must match them.
internal sealed class DayNames : IDayNames
{
    public DayNames(IStringLocalizer<RulesText> text)
    {
        Text = text;
    }

    public string Full(DayOfWeek day) =>
        day switch
        {
            DayOfWeek.Monday => Text["Monday"],
            DayOfWeek.Tuesday => Text["Tuesday"],
            DayOfWeek.Wednesday => Text["Wednesday"],
            DayOfWeek.Thursday => Text["Thursday"],
            DayOfWeek.Friday => Text["Friday"],
            DayOfWeek.Saturday => Text["Saturday"],
            DayOfWeek.Sunday => Text["Sunday"],
            _ => throw new ArgumentOutOfRangeException(nameof(day), day, "Unknown day."),
        };

    public string Short(DayOfWeek day) =>
        day switch
        {
            DayOfWeek.Monday => Text["MondayShort"],
            DayOfWeek.Tuesday => Text["TuesdayShort"],
            DayOfWeek.Wednesday => Text["WednesdayShort"],
            DayOfWeek.Thursday => Text["ThursdayShort"],
            DayOfWeek.Friday => Text["FridayShort"],
            DayOfWeek.Saturday => Text["SaturdayShort"],
            DayOfWeek.Sunday => Text["SundayShort"],
            _ => throw new ArgumentOutOfRangeException(nameof(day), day, "Unknown day."),
        };

    // Not a field: a test finds the used keys by this name.
    private IStringLocalizer<RulesText> Text { get; }
}
