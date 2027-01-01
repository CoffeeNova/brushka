using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Brushka.Windows.Agent.Pairing;

internal sealed partial class PairingWindow : Window, IPairingWindow
{
    public PairingWindow()
    {
        InitializeComponent();
        TextWindowWidth.Apply(this);
    }

    public IPairingViewModel ViewModel => (IPairingViewModel)DataContext!;

    // The window opens small and grows when the code arrives, which can push the button off a small screen.
    protected override void OnResized(WindowResizedEventArgs e)
    {
        base.OnResized(e);
        if (FrameSize is not { } size || Screens.ScreenFromWindow(this) is not { } screen)
            return;

        var window = new PixelRect(Position, PixelSize.FromSize(size, DesktopScaling));
        Position = WindowPlacement.KeepInside(window, screen.WorkingArea);
    }

    // An event handler cannot return the task. A failure ends the agent, and the service starts it again.
    private async void OnActionClicked(object? sender, RoutedEventArgs e) => await ViewModel.Act();
}
