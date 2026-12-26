using System.ComponentModel;

namespace Brushka.Windows.Agent.Tray;

internal interface ITrayViewModel : INotifyPropertyChanged
{
    // True from the first connection to the service on.
    bool IsShown { get; }

    string Tooltip { get; }

    string AboutText { get; }

    void OpenAbout();
}
