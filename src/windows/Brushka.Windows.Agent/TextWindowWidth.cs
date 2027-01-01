using Avalonia.Controls;

namespace Brushka.Windows.Agent;

internal static class TextWindowWidth
{
    // Counted in the widest space of the theme, which has no token for a width.
    private const int WidthInSpaces = 12;

    // The texts wrap at this width, so it cannot come from the content.
    public static void Apply(Window window) => window.Width = WidthInSpaces * (double)window.FindResource("Space7")!;
}
