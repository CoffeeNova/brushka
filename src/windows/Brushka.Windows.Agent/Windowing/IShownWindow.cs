namespace Brushka.Windows.Agent.Windowing;

internal interface IShownWindow
{
    event EventHandler? Closed;

    void Show();

    void Activate();
}
