using System.Globalization;
using Brushka.Windows.Agent.Resources;

namespace Brushka.Windows.Agent.Tray;

internal static class TimeLeftText
{
    private const string ProductName = "Brushka";
    private const int MinutesPerHour = 60;

    public static string Tooltip(int? minutes, CultureInfo culture)
    {
        if (minutes is not { } left)
            return ProductName;

        var hours = left / MinutesPerHour;
        var rest = left % MinutesPerHour;
        if (hours == 0)
            return AgentText.Format("MinutesLeft", culture, rest);

        if (rest == 0)
            return AgentText.Format("HoursLeft", culture, hours);

        return AgentText.Format("HoursAndMinutesLeft", culture, hours, rest);
    }
}
