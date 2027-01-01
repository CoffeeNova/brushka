namespace Brushka.Windows.Agent.Pairing;

internal interface IPairingWindow
{
    event EventHandler? Closed;

    IPairingViewModel ViewModel { get; }

    void Show();

    void Activate();
}
