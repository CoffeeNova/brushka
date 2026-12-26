using Brushka.Windows.Application.Storage;
using Brushka.Windows.Infrastructure.Bootstrap;
using Brushka.Windows.Service.Hosting;

namespace Brushka.Windows.IntegrationTests.Hosting;

public class ServiceHostPathsTests
{
    [Test]
    public void ForMachine_ReturnsDataFolderInProgramFiles_WhenProcessIs64Bit()
    {
        // Arrange
        var programFiles = Environment.GetEnvironmentVariable("ProgramW6432")!;

        // Act
        var paths = ServiceHostPaths.ForMachine(StartupAdapters.CreateKnownFolders());

        // Assert
        paths.DataRoot.ShouldBe(Path.Combine(programFiles, "Brushka", "data"));
    }

    [Test]
    public void ForMachine_ReturnsInstalledAgent_WhenProgramFilesIsGiven()
    {
        // Arrange
        var folders = Substitute.For<IKnownFolders>();
        folders.ProgramFiles.Returns(@"X:\Programs");

        // Act
        var paths = ServiceHostPaths.ForMachine(folders);

        // Assert
        paths.AgentExecutable.ShouldBe(@"X:\Programs\Brushka\agent\Brushka.Windows.Agent.exe");
    }
}
