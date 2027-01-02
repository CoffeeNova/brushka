using Avalonia.Controls;

namespace Brushka.Windows.Agent.Overlay;

internal static class OverlayClosing
{
    public static bool IsAllowed(WindowCloseReason reason, bool isReleased) =>
        isReleased || reason is WindowCloseReason.ApplicationShutdown or WindowCloseReason.OSShutdown;
}
