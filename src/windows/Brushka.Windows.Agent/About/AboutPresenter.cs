using Brushka.Windows.Agent.Windowing;

namespace Brushka.Windows.Agent.About;

internal sealed class AboutPresenter : IAboutPresenter
{
    private readonly IAboutWindowFactory _windows;
    private readonly ISingleWindow<IAboutWindow> _window;

    public AboutPresenter(IAboutWindowFactory windows, ISingleWindow<IAboutWindow> window)
    {
        _windows = windows;
        _window = window;
    }

    public void Show() => _window.Show(_windows.Create);
}
