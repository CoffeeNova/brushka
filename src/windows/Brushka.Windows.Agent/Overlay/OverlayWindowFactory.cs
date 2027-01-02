namespace Brushka.Windows.Agent.Overlay;

internal sealed class OverlayWindowFactory : IOverlayWindowFactory
{
    private readonly ISessionLock _sessionLock;

    private readonly TimeProvider _time;

    public OverlayWindowFactory(ISessionLock sessionLock, TimeProvider time)
    {
        _sessionLock = sessionLock;
        _time = time;
    }

    public IOverlayWindow CreateWithContent(MonitorArea monitor, Action deactivated)
    {
        var window = Create(monitor, deactivated);
        window.DataContext = new OverlayViewModel(_sessionLock, _time);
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
