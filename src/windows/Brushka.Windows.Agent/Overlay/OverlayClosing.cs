using Avalonia.Controls;

namespace Brushka.Windows.Agent.Overlay;

internal static class OverlayClosing
{
    // The overlay must never hold up a sign-out or a shutdown of Windows.
    public static bool IsAllowed(WindowCloseReason reason, bool isReleased) =>
        isReleased || reason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown;
}
