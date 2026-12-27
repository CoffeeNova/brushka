namespace Brushka.Windows.Agent.About;

internal interface IAboutWindow
{
    event EventHandler? Closed;

    void Show();

    void Activate();
}
