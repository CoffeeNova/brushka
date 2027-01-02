using System.Collections.Concurrent;
using System.Threading.Channels;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Overlay;
using Brushka.Windows.UnitTests.Sessions;
using Microsoft.Extensions.Logging.Testing;
using NSubstitute.ExceptionExtensions;
using NSubstitute.Extensions;

namespace Brushka.Windows.UnitTests.Agents;

internal sealed class SupervisorFixture : IAsyncDisposable
{
    public const string Executable = @"C:\Test\agent\Brushka.Windows.Agent.exe";

    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly CancellationTokenSource _cancellation = new();
    private readonly ConcurrentDictionary<int, AgentRun> _opened = new();
    private readonly ConcurrentDictionary<int, Channel<AgentRun>> _started = new();
    private readonly AgentSupervisor _supervisor;
    private int _lastId = 1000;

    public SupervisorFixture()
    {
        Channels.Open(default, default!).ReturnsForAnyArgs(call => Open(call.Arg<int>()));
        Processes.Start(default!).ReturnsForAnyArgs(call => Started(call.Arg<AgentLaunch>().SessionId));
        var agents = new SessionAgentFactory(
            Channels,
            Processes,
            new AgentExecutable(Executable),
            new RestartBackoff(),
            Time,
            Logger
        );
        _supervisor = new AgentSupervisor(Sessions.Tracker, Leftovers, agents, Overlays);
    }

    public TrackerFixture Sessions { get; } = new();

    public ILeftoverAgents Leftovers { get; } = Substitute.For<ILeftoverAgents>();

    public IOverlayOrders Overlays { get; } = Substitute.For<IOverlayOrders>();

    public IAgentProcesses Processes { get; } = Substitute.For<IAgentProcesses>();

    public IAgentChannelFactory Channels { get; } = Substitute.For<IAgentChannelFactory>();

    public RecordingTimeProvider Time { get; } = new();

    public FakeLogger<SessionAgent> Logger { get; } = new();

    public Task Running { get; private set; } = Task.CompletedTask;

    public IReadOnlyList<AgentLaunch> Launches =>
        [.. Processes.ReceivedCalls().Select(call => (AgentLaunch)call.GetArguments()[0]!)];

    // The session of every start, failed ones too.
    public IReadOnlyList<int> Starts => [.. Launches.Select(launch => launch.SessionId)];

    public void Start() => Running = _supervisor.Run(_cancellation.Token);

    public Task Cancel() => _cancellation.CancelAsync();

    public async Task Stop()
    {
        await Cancel();
        await WaitForEnd();
    }

    public Task WaitForEnd() => Running.WaitAsync(_waitLimit, Token);

    public void FailStart(int sessionId, StartAgentResult result) => StartIn(sessionId).Returns(result);

    public void ThrowOnStart(int sessionId, Exception exception) => StartIn(sessionId).Throws(exception);

    public void RecoverStart(int sessionId) => StartIn(sessionId).Returns(_ => Started(sessionId));

    public void FailPipe(int sessionId, int win32Error) =>
        OpenIn(sessionId).Returns(new PipeCreationFailedError(win32Error));

    public void RecoverPipe(int sessionId) => OpenIn(sessionId).Returns(_ => Open(sessionId));

    public Task<AgentRun> WaitForStart(int sessionId) =>
        StartedIn(sessionId).Reader.ReadAsync(Token).AsTask().WaitAsync(_waitLimit, Token);

    // Lets the next delay pass and returns its length in seconds.
    public async Task<double> PassDelay()
    {
        var delay = await Time.WaitForDelay(Token);
        Time.Advance(delay);
        return delay.TotalSeconds;
    }

    public async ValueTask DisposeAsync()
    {
        if (!Running.IsCompleted)
            await Stop();

        _cancellation.Dispose();
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private StartAgentResult StartIn(int sessionId) =>
        Processes.Configure().Start(Arg.Is<AgentLaunch>(launch => launch.SessionId == sessionId));

    private OpenChannelResult OpenIn(int sessionId) => Channels.Configure().Open(sessionId, Arg.Any<string>());

    private OpenChannelResult Open(int sessionId)
    {
        var run = new AgentRun(Interlocked.Increment(ref _lastId));
        _opened[sessionId] = run;
        return new AgentChannelOpened(run.Channel);
    }

    private StartAgentResult Started(int sessionId)
    {
        var run = _opened[sessionId];
        StartedIn(sessionId).Writer.TryWrite(run);
        return new AgentStarted(run.Process);
    }

    private Channel<AgentRun> StartedIn(int sessionId) =>
        _started.GetOrAdd(sessionId, _ => Channel.CreateUnbounded<AgentRun>());
}
