using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Brushka.Windows.Agent.Pairing;

internal sealed partial class PairingWindow : Window, IPairingWindow
{
    // The texts wrap at this width, so it cannot come from the content. Counted in the widest space of the theme.
    private const int WidthInSpaces = 12;

    public PairingWindow()
    {
        InitializeComponent();
        Width = WidthInSpaces * (double)this.FindResource("Space7")!;
    }

    public IPairingViewModel ViewModel => (IPairingViewModel)DataContext!;

    // An event handler cannot return the task. A failure ends the agent, and the service starts it again.
    private async void OnActionClicked(object? sender, RoutedEventArgs e) => await ViewModel.Act();
}
