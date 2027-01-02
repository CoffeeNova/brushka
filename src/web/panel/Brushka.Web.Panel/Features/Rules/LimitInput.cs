using System.Globalization;
using Brushka.Shared.Contracts.Policies;

namespace Brushka.Web.Panel.Features.Rules;

public sealed record LimitInput(string Hours, string Minutes, bool IsUnlimited)
{
    private const int MinutesPerHour = (int)TimeSpan.MinutesPerHour;
    private const int MaxHours = LimitFields.MaxMinutes / MinutesPerHour;

    public static LimitInput Of(int? minutes) =>
        minutes is { } limit
            ? new LimitInput(Text(limit / MinutesPerHour), Text(limit % MinutesPerHour), false)
            : new LimitInput(string.Empty, string.Empty, true);

    internal LimitReading Read()
    {
        if (IsUnlimited)
            return new LimitValue(null);
        if (string.IsNullOrWhiteSpace(Hours) && string.IsNullOrWhiteSpace(Minutes))
            return LimitProblem.Empty;
        if (Number(Hours, MaxHours) is not { } hours || Number(Minutes, MinutesPerHour - 1) is not { } minutes)
            return LimitProblem.NotWholeNumbers;

        var total = hours * MinutesPerHour + minutes;
        return total > LimitFields.MaxMinutes ? LimitProblem.TooLong : new LimitValue(total);
    }

    private static string Text(int number) => number.ToString(CultureInfo.InvariantCulture);

    private static int? Number(string text, int max)
    {
        if (string.IsNullOrWhiteSpace(text))
            return 0;

        var isNumber = int.TryParse(text.Trim(), NumberStyles.None, CultureInfo.InvariantCulture, out var number);
        return isNumber && number <= max ? number : null;
    }
}

internal union LimitReading(LimitValue, LimitProblem);

internal sealed record LimitValue(int? Minutes);

internal enum LimitProblem
{
    Empty,
    NotWholeNumbers,
    TooLong,
}
