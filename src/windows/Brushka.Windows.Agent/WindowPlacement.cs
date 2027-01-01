using Avalonia;

namespace Brushka.Windows.Agent;

internal static class WindowPlacement
{
    /// <summary>Moves the window only as far as needed. One that is too large keeps its top left corner visible.</summary>
    public static PixelPoint KeepInside(PixelRect window, PixelRect area) =>
        new(Fit(window.X, window.Right, area.X, area.Right), Fit(window.Y, window.Bottom, area.Y, area.Bottom));

    private static int Fit(int start, int end, int areaStart, int areaEnd) =>
        Math.Max(areaStart, start - Math.Max(0, end - areaEnd));
}
