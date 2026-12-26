using System.Globalization;
using Brushka.Windows.Agent.Tray;

namespace Brushka.Windows.Agent.UnitTests.Tray;

public sealed class TimeLeftTextTests
{
    [TestCase("en-US", null, "Brushka")]
    [TestCase("en-US", 80, "Brushka: 1 h 20 min left")]
    [TestCase("en-US", 60, "Brushka: 1 h left")]
    [TestCase("en-US", 20, "Brushka: 20 min left")]
    [TestCase("en-US", 0, "Brushka: 0 min left")]
    [TestCase("ru-RU", null, "Brushka")]
    [TestCase("ru-RU", 80, "Brushka: осталось 1 ч 20 мин")]
    [TestCase("ru-RU", 60, "Brushka: осталось 1 ч")]
    [TestCase("ru-RU", 20, "Brushka: осталось 20 мин")]
    [TestCase("ru-RU", 0, "Brushka: осталось 0 мин")]
    public void Tooltip_ShowsTimeLeft_WhenItIsKnown(string culture, int? minutes, string expected)
    {
        // Act
        var tooltip = TimeLeftText.Tooltip(minutes, new CultureInfo(culture));

        // Assert
        tooltip.ShouldBe(expected);
    }
}
