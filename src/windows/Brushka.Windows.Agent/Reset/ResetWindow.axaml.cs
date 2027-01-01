using Avalonia.Controls;
using Avalonia.Interactivity;

namespace Brushka.Windows.Agent.Reset;

internal sealed partial class ResetWindow : Window, IResetWindow
{
    public ResetWindow()
    {
        InitializeComponent();
        TextWindowWidth.Apply(this);

        // Enter pressed without reading must not reset the PC.
        Opened += (_, _) => Cancel.Focus();
    }

    // An event handler cannot return the task. A failure ends this process, and the PC stays as it is.
    private async void OnConfirmClicked(object? sender, RoutedEventArgs e)
    {
        await ((IResetViewModel)DataContext!).Confirm();

        // The buttons were disabled meanwhile, which takes the focus away from them.
        Cancel.Focus();
    }

    private void OnCancelClicked(object? sender, RoutedEventArgs e) => Close();
}
