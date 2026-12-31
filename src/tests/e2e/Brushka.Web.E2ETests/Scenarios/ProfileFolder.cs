namespace Brushka.Web.E2ETests.Scenarios;

internal sealed class ProfileFolder : IDisposable
{
    private readonly DirectoryInfo _folder = Directory.CreateTempSubdirectory("brushka-e2e-");

    public string Path => _folder.FullName;

    public void Dispose() => _folder.Delete(recursive: true);
}
