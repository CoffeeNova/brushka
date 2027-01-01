namespace Brushka.Windows.Agent.Reset;

internal interface IResetWindow
{
    event EventHandler? Closed;

    void Show();
}
