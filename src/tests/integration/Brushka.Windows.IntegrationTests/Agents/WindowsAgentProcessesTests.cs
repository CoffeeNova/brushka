using System.Diagnostics;
using System.Security.Principal;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Infrastructure.Agents;
using Brushka.Windows.IntegrationTests.Support;

namespace Brushka.Windows.IntegrationTests.Agents;

public class WindowsAgentProcessesTests
{
    private readonly WindowsAgentProcesses _processes = new();
    private TempFolder _installed = null!;

    [SetUp]
    public void SetUp() => _installed = new TempFolder();

    [TearDown]
    public void TearDown() => _installed.Dispose();

    [Test]
    public void Start_ReturnsStartFailed_WhenProcessIsNotLocalSystem()
    {
        // Arrange
        using var identity = WindowsIdentity.GetCurrent();
        using var current = Process.GetCurrentProcess();
        Assume.That(identity.IsSystem, Is.False);
        Assume.That(current.SessionId, Is.Not.Zero);

        // Act
        var result = _processes.Start(
            AgentLaunch.Create(_installed.Combine(TestAgent.FileName), "test", current.SessionId)
        );

        // Assert
        result.Value.ShouldBe(new AgentStartFailedError(AgentStartStep.ReadUserToken, 1314));
    }
}
