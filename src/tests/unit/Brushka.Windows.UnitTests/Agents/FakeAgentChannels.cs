using System.Collections.Concurrent;
using System.Threading.Channels;
using Brushka.Windows.Application.Agents;

namespace Brushka.Windows.UnitTests.Agents;

// Channels without pipes and timers. A test decides when one is silent, has a heartbeat, or fails.
internal sealed class FakeAgentChannels : IAgentChannelFactory
{
    private static readonly TimeSpan _waitLimit = TimeSpan.FromSeconds(5);
    private readonly ConcurrentQueue<FakeAgentChannel> _opened = new();
    private readonly ConcurrentDictionary<int, int> _failures = new();
    private readonly ConcurrentDictionary<int, Channel<FakeAgentChannel>> _waiting = new();
    private int _count;

    public IReadOnlyList<FakeAgentChannel> Opened => [.. _opened];

    public void Fail(int sessionId, int win32Error) => _failures[sessionId] = win32Error;

    public void Recover(int sessionId) => _failures.TryRemove(sessionId, out _);

    public Task<FakeAgentChannel> WaitForOpen(int sessionId, CancellationToken cancellationToken) =>
        OpenedIn(sessionId).Reader.ReadAsync(cancellationToken).AsTask().WaitAsync(_waitLimit, cancellationToken);

    public OpenChannelResult Open(int sessionId, string userSid)
    {
        if (_failures.TryGetValue(sessionId, out var error))
            return new PipeCreationFailedError(error);

        var channel = new FakeAgentChannel(sessionId, userSid, $"pipe-{Interlocked.Increment(ref _count)}");
        _opened.Enqueue(channel);
        OpenedIn(sessionId).Writer.TryWrite(channel);
        return new AgentChannelOpened(channel);
    }

    public OpenChannelResult OpenForDevelopment() => throw new NotSupportedException();

    private Channel<FakeAgentChannel> OpenedIn(int sessionId) =>
        _waiting.GetOrAdd(sessionId, _ => Channel.CreateUnbounded<FakeAgentChannel>());
}

internal sealed class FakeAgentChannel : IAgentChannel
{
    private readonly TaskCompletionSource _serving = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource _silence = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private readonly TaskCompletionSource<int?> _served = new(TaskCreationOptions.RunContinuationsAsynchronously);
    private volatile bool _hasHeartbeat;
    private volatile bool _isDisposed;

    public FakeAgentChannel(int sessionId, string userSid, string pipeName)
    {
        SessionId = sessionId;
        UserSid = userSid;
        PipeName = pipeName;
    }

    public int SessionId { get; }

    public string UserSid { get; }

    public string PipeName { get; }

    public bool HasHeartbeat => _hasHeartbeat;

    public bool IsDisposed => _isDisposed;

    // The process ID given to Serve.
    public Task<int?> Served => _served.Task.WaitAsync(TimeSpan.FromSeconds(5));

    public void Beat() => _hasHeartbeat = true;

    public void Silence() => _silence.TrySetResult();

    public void Break(Exception exception) => _serving.TrySetException(exception);

    public Task Serve(int? processId, CancellationToken cancellationToken)
    {
        _served.TrySetResult(processId);
        return _serving.Task.WaitAsync(cancellationToken);
    }

    public Task WaitForSilence(CancellationToken cancellationToken) => _silence.Task.WaitAsync(cancellationToken);

    public void Dispose() => _isDisposed = true;
}
