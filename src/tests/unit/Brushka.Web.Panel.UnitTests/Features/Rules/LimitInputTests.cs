using Brushka.Web.Panel.Features.Rules;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public sealed class LimitInputTests
{
    [TestCase("1", "15", false, 75)]
    [TestCase(" 2 ", "", false, 120)]
    [TestCase("", "45", false, 45)]
    [TestCase("0", "0", false, 0)]
    [TestCase("24", "0", false, 1440)]
    [TestCase("abc", "5", true, null)]
    [TestCase("", "", true, null)]
    public void Read_ReturnsMinutes_WhenInputIsValid(string hours, string minutes, bool isUnlimited, int? expected)
    {
        // Act
        var reading = new LimitInput(hours, minutes, isUnlimited).Read();

        // Assert
        reading.Value.ShouldBe(new LimitValue(expected));
    }

    [TestCase("", "", LimitProblem.Empty)]
    [TestCase(" ", " ", LimitProblem.Empty)]
    [TestCase("24", "1", LimitProblem.TooLong)]
    [TestCase("25", "0", LimitProblem.NotWholeNumbers)]
    [TestCase("1", "60", LimitProblem.NotWholeNumbers)]
    [TestCase("-1", "0", LimitProblem.NotWholeNumbers)]
    [TestCase("+1", "0", LimitProblem.NotWholeNumbers)]
    [TestCase("1.5", "0", LimitProblem.NotWholeNumbers)]
    [TestCase("1,5", "0", LimitProblem.NotWholeNumbers)]
    [TestCase("abc", "0", LimitProblem.NotWholeNumbers)]
    [TestCase("99999999999", "0", LimitProblem.NotWholeNumbers)]
    [TestCase("1", "abc", LimitProblem.NotWholeNumbers)]
    public void Read_ReturnsProblem_WhenInputIsRefused(string hours, string minutes, object expected)
    {
        // Act
        var reading = new LimitInput(hours, minutes, false).Read();

        // Assert
        reading.Value.ShouldBe(expected);
    }

    [TestCase(75, "1", "15", false)]
    [TestCase(0, "0", "0", false)]
    [TestCase(1440, "24", "0", false)]
    [TestCase(null, "", "", true)]
    public void Of_FillsFields_WhenLimitIsKnown(int? limit, string hours, string minutes, bool isUnlimited)
    {
        // Act
        var input = LimitInput.Of(limit);

        // Assert
        input.ShouldBe(new LimitInput(hours, minutes, isUnlimited));
    }
}
