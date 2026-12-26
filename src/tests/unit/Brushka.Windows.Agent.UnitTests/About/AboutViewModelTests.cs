using Brushka.Windows.Agent.About;

namespace Brushka.Windows.Agent.UnitTests.About;

[SetUICulture("en-US")]
public sealed class AboutViewModelTests
{
    private static readonly BuildInfo _build = new("1.2.3", null, new Uri("https://example.test/source"));

    [Test]
    public void Texts_ShowVersionAndLicense_WhenCreated()
    {
        // Act
        var viewModel = new AboutViewModel(_build, new FakeBrowser());

        // Assert
        viewModel.VersionText.ShouldBe("Version 1.2.3");
        viewModel.LicenseText.ShouldBe("License: AGPL-3.0-or-later");
    }

    [Test]
    public async Task OpenSource_OpensSourceLink_WhenChosen()
    {
        // Arrange
        var browser = new FakeBrowser();
        var viewModel = new AboutViewModel(_build, browser);

        // Act
        await viewModel.OpenSource();

        // Assert
        browser.Opened.ShouldBe([_build.SourceUrl]);
    }

    private sealed class FakeBrowser : IBrowser
    {
        private readonly List<Uri> _opened = [];

        public IReadOnlyList<Uri> Opened => _opened;

        public Task Open(Uri address)
        {
            _opened.Add(address);
            return Task.CompletedTask;
        }
    }
}
