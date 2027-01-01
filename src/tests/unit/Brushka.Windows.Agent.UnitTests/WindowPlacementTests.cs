using Avalonia;

namespace Brushka.Windows.Agent.UnitTests;

public sealed class WindowPlacementTests
{
    private static readonly PixelRect _area = new(100, 50, 1000, 600);

    [TestCase(300, 200, 300, 200, TestName = "Inside")]
    [TestCase(300, 400, 300, 250, TestName = "Below")]
    [TestCase(900, 200, 700, 200, TestName = "Right")]
    [TestCase(20, 10, 100, 50, TestName = "Above and left")]
    public void KeepInside_ReturnsNearestPosition_WhenWindowFits(int x, int y, int expectedX, int expectedY)
    {
        // Act
        var position = WindowPlacement.KeepInside(new PixelRect(x, y, 400, 400), _area);

        // Assert
        position.ShouldBe(new PixelPoint(expectedX, expectedY));
    }

    [Test]
    public void KeepInside_KeepsTopVisible_WhenWindowIsTooHigh()
    {
        // Act
        var position = WindowPlacement.KeepInside(new PixelRect(300, 200, 400, 900), _area);

        // Assert
        position.ShouldBe(new PixelPoint(300, 50));
    }
}
