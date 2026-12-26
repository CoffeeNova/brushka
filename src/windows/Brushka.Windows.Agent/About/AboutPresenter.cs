namespace Brushka.Windows.Agent.About;

internal sealed class AboutPresenter : IAboutPresenter
{
    private readonly IAboutWindowFactory _windows;
    private IAboutWindow? _open;

    public AboutPresenter(IAboutWindowFactory windows)
    {
        _windows = windows;
    }

    public void Show()
    {
        if (_open is not null)
        {
            _open.Activate();
            return;
        }

        _open = _windows.Create();
        _open.Closed += (_, _) => _open = null;
        _open.Show();
    }
}
