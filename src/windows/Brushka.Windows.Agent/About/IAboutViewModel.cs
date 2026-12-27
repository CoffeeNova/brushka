namespace Brushka.Windows.Agent.About;

internal interface IAboutViewModel
{
    string Title { get; }

    string VersionText { get; }

    string LicenseText { get; }

    string SourceText { get; }

    Task OpenSource();
}
