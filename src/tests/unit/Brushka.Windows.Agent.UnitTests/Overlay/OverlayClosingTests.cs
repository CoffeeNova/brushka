using Avalonia.Controls;
using Brushka.Windows.Agent.Overlay;

namespace Brushka.Windows.Agent.UnitTests.Overlay;

public sealed class OverlayClosingTests
{
    [TestCase(WindowCloseReason.Undefined, true, true)]
    [TestCase(WindowCloseReason.WindowClosing, true, true)]
    [TestCase(WindowCloseReason.OwnerWindowClosing, true, true)]
    [TestCase(WindowCloseReason.ApplicationShutdown, true, true)]
    [TestCase(WindowCloseReason.OSShutdown, true, true)]
    [TestCase(WindowCloseReason.Undefined, false, false)]
    [TestCase(WindowCloseReason.WindowClosing, false, false)]
    [TestCase(WindowCloseReason.OwnerWindowClosing, false, false)]
    [TestCase(WindowCloseReason.ApplicationShutdown, false, true)]
    [TestCase(WindowCloseReason.OSShutdown, false, true)]
    public void IsAllowed_ReturnsExpected_WhenWindowCloses(WindowCloseReason reason, bool isReleased, bool expected)
    {
        // Act
        var isAllowed = OverlayClosing.IsAllowed(reason, isReleased);

        // Assert
        isAllowed.ShouldBe(expected);
    }
}
