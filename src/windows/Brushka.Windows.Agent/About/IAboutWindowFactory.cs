namespace Brushka.Windows.Agent.About;

internal interface IAboutWindowFactory
{
    // A new window with a new view model.
    IAboutWindow Create();
}
