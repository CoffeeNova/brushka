using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Brushka.Windows.Agent.About;

internal sealed partial class AboutWindow : Window, IAboutWindow
{
    public AboutWindow()
    {
        InitializeComponent();
    }

    // An event handler cannot return the task. A failure ends the agent, and the service starts it again.
    private async void OnSourceClicked(object? sender, RoutedEventArgs e) =>
        await ((IAboutViewModel)DataContext!).OpenSource();
}
