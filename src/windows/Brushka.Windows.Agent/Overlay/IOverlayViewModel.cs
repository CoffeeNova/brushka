using System.ComponentModel;

namespace Brushka.Windows.Agent.Overlay;

internal interface IOverlayViewModel : INotifyPropertyChanged
{
    string Heading { get; }

    string Text { get; }

    string ActionText { get; }

    string? Problem { get; }

    void RestartIgnoredTime();

    void Act();
}
