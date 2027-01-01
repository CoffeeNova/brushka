using System.ComponentModel;

namespace Brushka.Windows.Agent.Tray;

internal interface ITrayViewModel : INotifyPropertyChanged
{
    // True from the first connection to the service on.
    bool IsShown { get; }

    string Tooltip { get; }

    // Null hides the item.
    string? PairingText { get; }

    string AboutText { get; }

    Task Pair();

    void OpenAbout();
}
