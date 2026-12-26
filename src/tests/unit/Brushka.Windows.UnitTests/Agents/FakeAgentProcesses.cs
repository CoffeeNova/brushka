using System.Collections.Concurrent;
using System.Threading.Channels;
using Brushka.Windows.Application.Agents;

namespace Brushka.Windows.UnitTests.Agents;

internal sealed class FakeAgentProcesses : IAgentProcesses, ILeftoverAgents
{
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly ConcurrentQueue<string> _calls = new();
    private readonly ConcurrentQueue<int> _starts = new();
    private readonly ConcurrentQueue<AgentLaunch> _launches = new();
    private readonly ConcurrentDictionary<int, Func<StartAgentResult>> _scripts = new();
    private readonly ConcurrentDictionary<int, Channel<FakeAgentProcess>> _started = new();

    // "EndAll", "Start <session>", and "Terminate <session>" in order.
    public IReadOnlyList<string> Calls => [.. _calls];

    public IReadOnlyList<int> Starts => [.. _starts];

    public IReadOnlyList<AgentLaunch> Launches => [.. _launches];

    public void Fail(int sessionId, StartAgentResult result) => _scripts[sessionId] = () => result;

    public void Throw(int sessionId, Exception exception) => _scripts[sessionId] = () => throw exception;

    public void Recover(int sessionId) => _scripts.TryRemove(sessionId, out _);

    public Task<FakeAgentProcess> WaitForStart(int sessionId, CancellationToken cancellationToken) =>
        StartedIn(sessionId).Reader.ReadAsync(cancellationToken).AsTask().WaitAsync(_waitLimit, cancellationToken);

    public StartAgentResult Start(AgentLaunch launch)
    {
        var sessionId = launch.SessionId;
        _launches.Enqueue(launch);
        _calls.Enqueue($"Start {sessionId}");
        _starts.Enqueue(sessionId);
        if (_scripts.TryGetValue(sessionId, out var script))
            return script();

        var process = new FakeAgentProcess(1000 + _starts.Count, () => _calls.Enqueue($"Terminate {sessionId}"));
        StartedIn(sessionId).Writer.TryWrite(process);
        return new AgentStarted(process);
    }

    public Task EndAll(CancellationToken cancellationToken)
    {
        _calls.Enqueue("EndAll");
        return Task.CompletedTask;
    }

    private Channel<FakeAgentProcess> StartedIn(int sessionId) =>
        _started.GetOrAdd(sessionId, _ => Channel.CreateUnbounded<FakeAgentProcess>());
}
