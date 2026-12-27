using Brushka.Windows.Application.Agents;

namespace Brushka.Windows.UnitTests.Agents;

// One start of an agent, its process and its channel. The test decides how it ends.
internal sealed class AgentRun
{
    private readonly TaskCompletionSource<int> _exit = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _disposal = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _serving = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _silence = new(TaskCreationOptions.RunContinuationsAsynchronously);

    public AgentRun(int id)
    {
        Process.Id.Returns(id);
        Process.WaitForExit(default).ReturnsForAnyArgs(call => _exit.Task.WaitAsync(call.Arg<CancellationToken>()));
        Process.When(process => process.Terminate()).Do(_ => EndUnlessIgnored());
        Process.When(process => process.Dispose()).Do(_ => _disposal.TrySetResult());
        Channel.PipeName.Returns($"pipe-{id}");
        Channel
            .Serve(default, default)
            .ReturnsForAnyArgs(call => _serving.Task.WaitAsync(call.Arg<CancellationToken>()));
        Channel
            .WaitForSilence(default)
            .ReturnsForAnyArgs(call => _silence.Task.WaitAsync(call.Arg<CancellationToken>()));
    }

    public IAgentProcess Process { get; } = Substitute.For<IAgentProcess>();

    public IAgentChannel Channel { get; } = Substitute.For<IAgentChannel>();

    public bool IgnoresTerminate { get; set; }

    public Task Disposed => _disposal.Task;

    public void Exit(int exitCode = 0) => _exit.TrySetResult(exitCode);

    public void Silence() => _silence.TrySetResult();

    public void BreakChannel(Exception exception) => _serving.TrySetException(exception);

    private void EndUnlessIgnored()
    {
        if (!IgnoresTerminate)
            Exit();
    }
}
