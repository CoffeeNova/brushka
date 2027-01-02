using System.Runtime.CompilerServices;
using Brushka.Windows.Agent.Overlay;

namespace Brushka.Windows.Agent.UnitTests.Overlay;

public sealed class WindowsForegroundTests
{
    [Test]
    public void Input_HasSizeThatWindowsExpects_WhenProcessIs64Bit()
    {
        // Act
        var size = Unsafe.SizeOf<WindowsForeground.Input>();

        // Assert
        // Windows refuses the event when the size differs, and the overlay then never takes the foreground.
        size.ShouldBe(40);
    }
}
