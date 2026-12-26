using Brushka.Windows.Application.Agents;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.UnitTests.Time;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Windows.UnitTests.Agents;

// An AgentChannel of session 1 over a fake pipe and fake clocks. The agent's process ID is 100.
internal sealed class ChannelFixture : IAsyncDisposable
{
    public const int ProcessId = 100;
    public const string PipeName = "Brushka.Agent.test";

    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly CancellationTokenSource _cancellation = new();
    private Task _serving = Task.CompletedTask;
    private Task? _silence;

    public ChannelFixture()
    {
        Channel = new AgentChannel(Pipe, PipeName, sessionId: 1, Clock, Time, Logger);
    }

    public FakeAgentPipe Pipe { get; } = new();

    public FakeUnbiasedClock Clock { get; } = new();

    public RecordingTimeProvider Time { get; } = new();

    public FakeLogger<AgentChannel> Logger { get; } = new();

    public AgentChannel Channel { get; }

    public void Serve(int? processId = ProcessId) => _serving = Channel.Serve(processId, _cancellation.Token);

    public Task WatchSilence() => _silence = Channel.WaitForSilence(_cancellation.Token);

    public async Task<FakeAgent> Greet()
    {
        var agent = Pipe.Connect(ProcessId);
        await agent.Send(new AgentHello(1));
        var welcome = await agent.Receive();
        welcome.ShouldBe(new ServiceWelcome(1));
        return agent;
    }

    // Lets the given number of silence checks pass, five seconds each, as long as the channel keeps waiting.
    public async Task Pass(int checks)
    {
        for (var check = 0; check < checks; check++)
        {
            var delay = await Time.WaitForDelay(Token);
            Clock.Advance(delay);
            Time.Advance(delay);
        }
    }

    public static async Task Until(Func<bool> condition)
    {
        using var limit = new CancellationTokenSource(_waitLimit);
        while (!condition())
            await Task.Delay(TimeSpan.FromMilliseconds(5), limit.Token);
    }

    // Also proves that neither task failed.
    public async ValueTask DisposeAsync()
    {
        await _cancellation.CancelAsync();
        foreach (var task in new[] { _serving, _silence ?? Task.CompletedTask })
            await Stopped(task);

        Channel.Dispose();
        _cancellation.Dispose();
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static async Task Stopped(Task task)
    {
        try
        {
            await task.WaitAsync(_waitLimit);
        }
        catch (OperationCanceledException)
        {
            // The requested stop.
        }
    }
}
