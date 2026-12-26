using System.Globalization;
using Brushka.Windows.Agent.Resources;

namespace Brushka.Windows.Agent.About;

internal sealed class AboutViewModel : IAboutViewModel
{
    private const string License = "AGPL-3.0-or-later";
    private const int ShortCommitLength = 7;

    private readonly BuildInfo _build;
    private readonly IBrowser _browser;

    public AboutViewModel(BuildInfo build, IBrowser browser)
    {
        _build = build;
        _browser = browser;
    }

    public string Title => AgentText.Get("AboutTitle", CultureInfo.CurrentUICulture);

    public string VersionText => AgentText.Format("Version", CultureInfo.CurrentUICulture, Version);

    public string LicenseText => AgentText.Format("License", CultureInfo.CurrentUICulture, License);

    public string SourceText => AgentText.Get("SourceCode", CultureInfo.CurrentUICulture);

    public Task OpenSource() => _browser.Open(_build.SourceUrl);

    // The commit tells the builds between two releases apart.
    private string Version =>
        _build.Commit is { } commit ? $"{_build.Version} ({commit[..ShortCommitLength]})" : _build.Version;
}
