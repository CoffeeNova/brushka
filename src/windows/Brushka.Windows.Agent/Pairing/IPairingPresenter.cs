namespace Brushka.Windows.Agent.Pairing;

internal interface IPairingPresenter
{
    // Call it once, before the connection to the service starts.
    void Start();

    void Show();
}
