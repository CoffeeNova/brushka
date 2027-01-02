using Avalonia.Controls;
using Avalonia.Interactivity;
using Brushka.Windows.Agent.Resources;

namespace Brushka.Windows.Agent.Overlay;

internal sealed partial class OverlayWindow : Window, IOverlayWindow
{
    private const uint ToolWindowStyle = 0x80;

    private bool _isReleased;

    public OverlayWindow()
    {
        InitializeComponent();
        Title = AgentText.GetCurrent("OverlayHeading");
        // Windows shows a tool window on every virtual desktop, and not in Alt+Tab. Any other window stays on the
        // desktop where it was opened, and Win+Ctrl+D would open one without the overlay.
        Win32Properties.AddWindowStylesCallback(this, (style, extended) => (style, extended | ToolWindowStyle));
    }

    public required MonitorArea Monitor
    {
        get;
        init
        {
            field = value;
            Position = value.Bounds.Position;
        }
    }

    public nint Handle => TryGetPlatformHandle()!.Handle;

    public void BringToFront()
    {
        Cover();
        // Only a change moves the window above others that are topmost too.
        Topmost = false;
        Topmost = true;
        ActionButton.Focus();
    }

    public void Release()
    {
        _isReleased = true;
        Close();
    }

    protected override void OnOpened(EventArgs e)
    {
        base.OnOpened(e);
        Cover();
        ActionButton.Focus();
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        e.Cancel = !OverlayClosing.IsAllowed(e.CloseReason, _isReleased);
        base.OnClosing(e);
    }

    // Windows gives a full-screen window the exact bounds of the monitor it is on, whatever its scaling is.
    private void Cover()
    {
        // Win+Shift+arrow can move the window to another monitor.
        if (WindowState == WindowState.FullScreen && Position == Monitor.Bounds.Position)
            return;

        // A minimized window does not become full-screen directly.
        WindowState = WindowState.Normal;
        Position = Monitor.Bounds.Position;
        WindowState = WindowState.FullScreen;
    }

    private void OnActionClicked(object? sender, RoutedEventArgs e) => ((IOverlayViewModel)DataContext!).Act();
}
