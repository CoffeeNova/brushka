using Brushka.Windows.Application.Agents;

namespace Brushka.Windows.UnitTests.Agents;

public sealed class AgentLaunchTests
{
    [Test]
    public void Create_QuotesExecutable_WhenPathHasSpaces()
    {
        // Act
        var launch = AgentLaunch.Create(
            @"C:\Program Files\Brushka\agent\Brushka.Windows.Agent.exe",
            "Brushka.Agent.0123456789abcdef0123456789abcdef",
            3
        );

        // Assert
        launch.CommandLine.ShouldBe(
            "\"C:\\Program Files\\Brushka\\agent\\Brushka.Windows.Agent.exe\" --pipe Brushka.Agent.0123456789abcdef0123456789abcdef"
        );
        launch.Executable.ShouldBe(@"C:\Program Files\Brushka\agent\Brushka.Windows.Agent.exe");
        launch.SessionId.ShouldBe(3);
    }
}
