using System.ComponentModel;

namespace Brushka.Windows.Agent.Pairing;

internal interface IPairingViewModel : INotifyPropertyChanged, IDisposable
{
    string Title { get; }

    string Heading { get; }

    string Text { get; }

    string? Code { get; }

    QrMatrix? Qr { get; }

    // For a screen reader.
    string QrName { get; }

    string? UpdatedNote { get; }

    string? FamilyText { get; }

    // Null hides the button.
    string? ActionText { get; }

    Task Act();
}
