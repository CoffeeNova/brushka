using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Brushka.Windows.Agent.Pairing;

internal sealed partial class PairingWindow : Window, IPairingWindow
{
    public PairingWindow()
    {
        InitializeComponent();
        TextWindow.SetWidth(this);
    }

    public IPairingViewModel ViewModel => (IPairingViewModel)DataContext!;

    // An event handler cannot return the task. A failure ends the agent, and the service starts it again.
    private async void OnActionClicked(object? sender, RoutedEventArgs e) => await ViewModel.Act();
}
