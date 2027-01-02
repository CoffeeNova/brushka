using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Agent.Threading;

namespace Brushka.Windows.Agent.Overlay;

internal sealed class OverlayPresenter : IOverlayPresenter
{
    private static readonly TimeSpan _checkInterval = TimeSpan.FromSeconds(1);

    private readonly IAgentState _state;
    private readonly IServiceLink _link;
    private readonly IMonitors _monitors;
    private readonly IOverlayWindowFactory _windows;
    private readonly IForeground _foreground;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _time;
    private readonly Dictionary<MonitorArea, IOverlayWindow> _open = [];
    private ITimer? _checks;

    public OverlayPresenter(
        IAgentState state,
        IServiceLink link,
        IMonitors monitors,
        IOverlayWindowFactory windows,
        IForeground foreground,
        IUiDispatcher dispatcher,
        TimeProvider time
    )
    {
        _state = state;
        _link = link;
        _monitors = monitors;
        _windows = windows;
        _foreground = foreground;
        _dispatcher = dispatcher;
        _time = time;
    }

    public void Start() => _state.Changed += OnChanged;

    private bool IsShown => _state.Current is { IsConnected: true, IsOverlayShown: true };

    private void OnChanged(object? sender, EventArgs e)
    {
        if (IsShown)
            Show();
        else
            Hide();
    }

    private void Show()
    {
        _checks ??= _time.CreateTimer(_ => _dispatcher.Post(Check), null, _checkInterval, _checkInterval);
        var wasOpen = _open.Count > 0;
        CoverMonitors();
        // At every status: a hide between two orders to show may have been skipped, and the service then waits for
        // a new confirmation.
        if (_open.Count > 0)
            _link.ConfirmOverlay();

        if (!wasOpen)
            KeepInFront();
    }

    private void Hide()
    {
        _checks?.Dispose();
        _checks = null;
        Release([.. _open.Keys]);
    }

    private void Check()
    {
        // A tick that was posted before the overlay was hidden.
        if (!IsShown)
            return;

        var wasOpen = _open.Count > 0;
        CoverMonitors();
        if (!wasOpen && _open.Count > 0)
            _link.ConfirmOverlay();

        KeepInFront();
    }

    private void CoverMonitors()
    {
        var monitors = _monitors.Read();
        Release([.. _open.Keys.Except(monitors)]);
        foreach (var monitor in monitors.Except(_open.Keys).ToList())
            Open(monitor);
    }

    private void Open(MonitorArea monitor)
    {
        var window = monitor.IsPrimary
            ? _windows.CreateWithContent(monitor, OnDeactivated)
            : _windows.CreateBackground(monitor, OnDeactivated);
        _open.Add(monitor, window);
        window.Show();
    }

    private void Release(IReadOnlyList<MonitorArea> monitors)
    {
        foreach (var monitor in monitors)
        {
            _open.Remove(monitor, out var window);
            window?.Release();
        }
    }

    // Posted, because the next window is not active yet when this one reports the loss.
    private void OnDeactivated() => _dispatcher.Post(KeepInFront);

    private void KeepInFront()
    {
        foreach (var window in _open.Values)
            window.BringToFront();

        if (_open.Values.Any(window => _foreground.IsForeground(window.Handle)))
            return;

        // Windows may refuse: the next check tries again.
        if (_open.FirstOrDefault(pair => pair.Key.IsPrimary).Value is { } primary)
            TakeForeground(primary);
    }

    private void TakeForeground(IOverlayWindow primary)
    {
        if (_foreground.Take(primary.Handle) is ForegroundTaken)
            primary.RestartIgnoredTime();
    }
}
