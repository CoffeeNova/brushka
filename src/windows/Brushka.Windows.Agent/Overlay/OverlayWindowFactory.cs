namespace Brushka.Windows.Agent.Overlay;

internal sealed class OverlayWindowFactory : IOverlayWindowFactory
{
    private readonly ISessionLock _sessionLock;

    public OverlayWindowFactory(ISessionLock sessionLock)
    {
        _sessionLock = sessionLock;
    }

    public IOverlayWindow CreateWithContent(MonitorArea monitor, Action deactivated)
    {
        var window = Create(monitor, deactivated);
        window.DataContext = new OverlayViewModel(_sessionLock);
        return window;
    }

    // It must not take the focus from the button.
    public IOverlayWindow CreateBackground(MonitorArea monitor, Action deactivated)
    {
        var window = Create(monitor, deactivated);
        window.ShowActivated = false;
        return window;
    }

    private static OverlayWindow Create(MonitorArea monitor, Action deactivated)
    {
        var window = new OverlayWindow { Monitor = monitor };
        window.Deactivated += (_, _) => deactivated();
        return window;
    }
}
