using Avalonia.Controls;

namespace Brushka.Windows.Agent.Overlay;

internal sealed class AvaloniaMonitors : IMonitors
{
    // Never shown: Avalonia gives the monitors only to a window.
    private readonly Window _window = new();

    public IReadOnlyList<MonitorArea> Read() =>
        [.. _window.Screens.All.Select(screen => new MonitorArea(screen.Bounds, screen.IsPrimary))];
}
