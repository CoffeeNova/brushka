using Avalonia;

namespace Brushka.Windows.Agent.Overlay;

// Bounds in pixels of the virtual screen, taskbar included.
internal sealed record MonitorArea(PixelRect Bounds, bool IsPrimary);
