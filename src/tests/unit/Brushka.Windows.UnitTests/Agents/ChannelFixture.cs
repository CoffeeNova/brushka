using System.Threading.Channels;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Overlay;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.UnitTests.Channels;
using Brushka.Windows.UnitTests.Time;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Windows.UnitTests.Agents;

// The real AgentChannel of session 1 over a substituted pipe and fake clocks. The test plays the agent.
// The agent's process ID is 100.
internal sealed class ChannelFixture : IAsyncDisposable
{
    public const int ProcessId = 100;
    public const string PipeName = "Brushka.Agent.test";

    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly CancellationTokenSource _cancellation = new();
    private readonly Channel<AgentConnection> _connections =
        System.Threading.Channels.Channel.CreateUnbounded<AgentConnection>();
    private readonly IAgentPipe _pipe = Substitute.For<IAgentPipe>();
    private Stream? _current;
    private Task _serving = Task.CompletedTask;
    private Task? _silence;

    // Channels that share the pairing state are the agents of several sessions.
    public ChannelFixture(PairingState? pairing = null, SessionOverlay? overlay = null)
    {
        Overlay = overlay ?? new SessionOverlay(new LatestValueBroadcaster<OverlayOrder>());
        Pairing = pairing ?? new PairingState(new LatestValueBroadcaster<PairingStatus>());
        _pipe.Accept(default).ReturnsForAnyArgs(call => Accept(call.Arg<CancellationToken>()));
        _pipe.When(pipe => pipe.Disconnect()).Do(_ => _current?.Dispose());
        Channel = new AgentChannel(_pipe, PipeName, sessionId: 1, Clock, Pairing, Overlay, Time, Logger);
    }

    public FakeUnbiasedClock Clock { get; } = new();

    public RecordingTimeProvider Time { get; } = new();

    public FakeLogger<AgentChannel> Logger { get; } = new();

    public PairingState Pairing { get; }

    public SessionOverlay Overlay { get; }

    public AgentChannel Channel { get; }

    public void Serve(int? processId = ProcessId) => _serving = Channel.Serve(processId, _cancellation.Token);

    public Task WatchSilence() => _silence = Channel.WaitForSilence(_cancellation.Token);

    public MessagePeer<AgentMessage, ServiceMessage> Connect(int processId)
    {
        var context = ChannelJsonContext.Default;
        var agent = new MessagePeer<AgentMessage, ServiceMessage>(context.AgentMessage, context.ServiceMessage);
        _connections.Writer.TryWrite(new AgentConnection(agent.Stream, processId));
        return agent;
    }

    public async Task<MessagePeer<AgentMessage, ServiceMessage>> Greet()
    {
        var agent = Connect(ProcessId);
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

    private async Task<AgentConnection> Accept(CancellationToken cancellationToken)
    {
        var connection = await _connections.Reader.ReadAsync(cancellationToken);
        _current = connection.Stream;
        return connection;
    }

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
