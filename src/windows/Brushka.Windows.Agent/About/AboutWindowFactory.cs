using Brushka.Windows.Agent.Browsing;

namespace Brushka.Windows.Agent.About;

internal sealed class AboutWindowFactory : IAboutWindowFactory
{
    private readonly BuildInfo _build;
    private readonly IBrowser _browser;

    public AboutWindowFactory(BuildInfo build, IBrowser browser)
    {
        _build = build;
        _browser = browser;
    }

    public IAboutWindow Create() => new AboutWindow { DataContext = new AboutViewModel(_build, _browser) };
}
