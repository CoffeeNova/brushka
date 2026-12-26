using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Infrastructure.Agents;
using Brushka.Windows.IntegrationTests.Support;
using Microsoft.Win32.SafeHandles;

namespace Brushka.Windows.IntegrationTests.Agents;

public class WindowsAgentProcessTests
{
    private static readonly TimeSpan _limit = TimeSpan.FromSeconds(5);
    private TempFolder _folder = null!;
    private TestAgent _agent = null!;
    private WindowsAgentProcess _process = null!;

    [SetUp]
    public void SetUp()
    {
        _folder = new TempFolder();
        _agent = TestAgent.Start(_folder.Path);
        _process = new WindowsAgentProcess(
            new SafeProcessHandle(_agent.Process.Handle, ownsHandle: false),
            _agent.Process.Id
        );
    }

    [TearDown]
    public void TearDown()
    {
        _process.Dispose();
        _agent.Dispose();
        _folder.Dispose();
    }

    [Test]
    public async Task WaitForExit_Completes_WhenProcessExits()
    {
        // Arrange
        var exit = _process.WaitForExit(Token);
        var completedBefore = exit.IsCompleted;

        // Act
        _agent.Process.StandardInput.Close();
        await exit.WaitAsync(_limit, Token);

        // Assert
        completedBefore.ShouldBeFalse();
        _agent.Process.HasExited.ShouldBeTrue();
    }

    [Test]
    public async Task WaitForExit_ReturnsExitCode_WhenProcessExits()
    {
        // Arrange
        var exit = _process.WaitForExit(Token);

        // Act
        await _agent.Process.StandardInput.WriteLineAsync("exit 3");

        // Assert
        var exitCode = await exit.WaitAsync(_limit, Token);
        exitCode.ShouldBe(3);
    }

    // DBG_TERMINATE_PROCESS and STATUS_DLL_INIT_FAILED_LOGOFF
    [TestCase(0x40010004u)]
    [TestCase(0xC000026Bu)]
    public async Task WaitForExit_ReturnsSessionEnding_WhenWindowsEndsProcessAtSignOut(uint status)
    {
        // Arrange
        var exit = _process.WaitForExit(Token);

        // Act
        await _agent.Process.StandardInput.WriteLineAsync($"exit {unchecked((int)status)}");

        // Assert
        var exitCode = await exit.WaitAsync(_limit, Token);
        exitCode.ShouldBe(AgentExitCodes.SessionEnding);
    }

    [Test]
    public async Task WaitForExit_ReturnsExitCode_WhenProcessFails()
    {
        // Arrange
        var exit = _process.WaitForExit(Token);

        // Act
        await _agent.Process.StandardInput.WriteLineAsync("exit 1");

        // Assert
        var exitCode = await exit.WaitAsync(_limit, Token);
        exitCode.ShouldBe(1);
    }

    [Test]
    public async Task WaitForExit_IsCancelled_WhenProcessStillRuns()
    {
        // Arrange
        using var cancellation = new CancellationTokenSource();
        var exit = _process.WaitForExit(cancellation.Token);

        // Act
        await cancellation.CancelAsync();

        // Assert
        await Should.ThrowAsync<OperationCanceledException>(() => exit.WaitAsync(_limit, Token));
        _agent.Process.HasExited.ShouldBeFalse();
    }

    [Test]
    public async Task Terminate_EndsProcess_WhenItRuns()
    {
        // Act
        _process.Terminate();

        // Assert
        await _process.WaitForExit(Token).WaitAsync(_limit, Token);
        _agent.Process.HasExited.ShouldBeTrue();
    }

    [Test]
    public async Task Terminate_DoesNotThrow_WhenProcessHasExited()
    {
        // Arrange
        _agent.Process.Kill();
        await _agent.Process.WaitForExitAsync(Token);

        // Act and Assert
        Should.NotThrow(_process.Terminate);
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;
}
