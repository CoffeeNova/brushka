using System.Diagnostics;
using Brushka.Windows.Application.Overlay;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Time;
using Brushka.Windows.Contracts.Channel;
using Microsoft.Extensions.Logging;

namespace Brushka.Windows.Application.Agents;

internal sealed class AgentChannel : IAgentChannel
{
    private readonly IAgentPipe _pipe;
    private readonly int _sessionId;
    private readonly IUnbiasedClock _clock;
    private readonly IPairingState _pairing;
    private readonly ISessionOverlay _overlay;
    private readonly TimeProvider _time;
    private readonly ILogger<AgentChannel> _logger;

    // Serve writes and WaitForSilence reads on different threads.
    private readonly Lock _gate = new();
    private TimeSpan? _lastSign;
    private bool _hasHeartbeat;

    private bool _warnedRefusal;
    private bool _warnedMessage;
    private bool _loggedConnected;
    private bool _loggedDisconnected;

    public AgentChannel(
        IAgentPipe pipe,
        string pipeName,
        int sessionId,
        IUnbiasedClock clock,
        IPairingState pairing,
        ISessionOverlay overlay,
        TimeProvider time,
        ILogger<AgentChannel> logger
    )
    {
        _pipe = pipe;
        PipeName = pipeName;
        _sessionId = sessionId;
        _clock = clock;
        _pairing = pairing;
        _overlay = overlay;
        _time = time;
        _logger = logger;
    }

    public string PipeName { get; }

    public bool HasHeartbeat
    {
        get
        {
            lock (_gate)
                return _hasHeartbeat;
        }
    }

    public async Task Serve(int? processId, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            var connection = await _pipe.Accept(cancellationToken);
            if (processId is not null && connection.ProcessId != processId)
            {
                await Refuse(cancellationToken);
                continue;
            }

            await Talk(connection.Stream, cancellationToken);
            _pipe.Disconnect();
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    public async Task WaitForSilence(CancellationToken cancellationToken)
    {
        var start = _clock.Elapsed;
        do await Task.Delay(AgentLimits.HeartbeatCheckInterval, _time, cancellationToken);
        while (!IsSilent(start));
    }

    public void Dispose() => _pipe.Dispose();

    private bool IsSilent(TimeSpan start)
    {
        lock (_gate)
        {
            if (_lastSign is { } lastSign)
                return _clock.Elapsed - lastSign >= AgentLimits.MaximumSilence;

            return _clock.Elapsed - start >= AgentLimits.MaximumStartTime;
        }
    }

    private async Task Refuse(CancellationToken cancellationToken)
    {
        _pipe.Disconnect();
        if (!_warnedRefusal)
        {
            _warnedRefusal = true;
            _logger.LogWarning("Another process was refused at the agent pipe of session {SessionId}.", _sessionId);
        }

        await Task.Delay(AgentLimits.RefusalPause, _time, cancellationToken);
    }

    private async Task Talk(Stream stream, CancellationToken cancellationToken)
    {
        // Ends the task that is started on this connection.
        using var connection = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        await using var messages = MessageReader
            .ReadAll(stream, ChannelJsonContext.Default.AgentMessage, connection.Token)
            .GetAsyncEnumerator(connection.Token);
        if (await Greet(stream, messages, connection.Token))
            await Converse(stream, messages, connection);
    }

    private async Task<bool> Greet(
        Stream stream,
        IAsyncEnumerator<ReadMessageResult<AgentMessage>> messages,
        CancellationToken cancellationToken
    )
    {
        while (await messages.MoveNextAsync() && Receive(messages.Current, connected: false))
        {
            if (await Welcome(stream, cancellationToken))
                return true;
        }

        return false;
    }

    private async Task Converse(
        Stream stream,
        IAsyncEnumerator<ReadMessageResult<AgentMessage>> messages,
        CancellationTokenSource connection
    )
    {
        var sending = SendAll(stream, connection);
        try
        {
            var isOpen = true;
            while (isOpen)
                isOpen = await messages.MoveNextAsync() && Receive(messages.Current, connected: true);
        }
        finally
        {
            await Close(connection, sending);
        }
    }

    private async Task Close(CancellationTokenSource connection, Task sending)
    {
        LogDisconnected();
        _overlay.WithdrawConfirmation();
        await connection.CancelAsync();
        try
        {
            await sending;
        }
        catch (OperationCanceledException) when (connection.IsCancellationRequested)
        {
            // Nothing is lost: the agent gets the current values when it connects again.
        }
    }

    // The two senders take turns: messages must not mix.
    private async Task SendAll(Stream stream, CancellationTokenSource connection)
    {
        using var gate = new SemaphoreSlim(1);
        var statuses = _pairing.Watch(connection.Token).Select(status => (ServiceMessage)new ServicePairing(status));
        var orders = _overlay
            .Watch(connection.Token)
            .Select(order => (ServiceMessage)new ServiceOverlay(order.IsShown));
        await Task.WhenAll(SendEach(stream, gate, statuses, connection), SendEach(stream, gate, orders, connection));
    }

    // A failure that is not a lost connection has to surface at once, so it also ends the reading.
    private static async Task SendEach(
        Stream stream,
        SemaphoreSlim gate,
        IAsyncEnumerable<ServiceMessage> messages,
        CancellationTokenSource connection
    )
    {
        try
        {
            await foreach (var message in messages)
                await SendInTurn(stream, gate, message, connection.Token);
        }
        catch (IOException)
        {
            // Nothing is lost: the agent left, and the reading ends too.
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            await connection.CancelAsync();
            throw;
        }
    }

    private static async Task SendInTurn(
        Stream stream,
        SemaphoreSlim gate,
        ServiceMessage message,
        CancellationToken cancellationToken
    )
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            await MessageWriter.Write(stream, message, ChannelJsonContext.Default.ServiceMessage, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private void LogDisconnected() =>
        _logger.Log(LevelOfNext(ref _loggedDisconnected), "Agent disconnected in session {SessionId}.", _sessionId);

    // False for a message that ends the connection.
    private bool Receive(ReadMessageResult<AgentMessage> result, bool connected)
    {
        var problem = result switch
        {
            MessageReceived<AgentMessage> received => CheckAndRecord(received.Message, connected),
            InvalidMessageError { Problem: MessageProblem.TooLong } => ChannelProblem.LineTooLong,
            InvalidMessageError => ChannelProblem.Malformed,
            null => throw new UnreachableException(),
        };
        if (problem is { } found)
            WarnMessage(found);

        return problem is null;
    }

    private ChannelProblem? CheckAndRecord(AgentMessage message, bool connected)
    {
        var problem = Check(message, connected);
        if (problem is null)
            Record(message);

        return problem;
    }

    private static ChannelProblem? Check(AgentMessage message, bool connected) =>
        message switch
        {
            AgentHello when connected => ChannelProblem.RepeatedHello,
            AgentHello hello when hello.ProtocolVersion != ChannelProtocol.Version => ChannelProblem.OtherVersion,
            AgentHello => null,
            AgentHeartbeat when !connected => ChannelProblem.HeartbeatBeforeHello,
            AgentHeartbeat => null,
            AgentStartPairing when !connected => ChannelProblem.StartBeforeHello,
            AgentStartPairing => null,
            AgentOverlayShown when !connected => ChannelProblem.OverlayShownBeforeHello,
            AgentOverlayShown => null,
        };

    private void Record(AgentMessage message)
    {
        Action record = message switch
        {
            AgentStartPairing => _pairing.RequestStart,
            AgentOverlayShown => _overlay.Confirm,
            AgentHello or AgentHeartbeat => () => RecordSign(message),
        };
        record();
    }

    // Only the first hello counts: an agent that hangs could reconnect again and again.
    private void RecordSign(AgentMessage message)
    {
        lock (_gate)
        {
            if (message is AgentHeartbeat)
                _hasHeartbeat = true;
            else if (_lastSign is not null)
                return;

            _lastSign = _clock.Elapsed;
        }
    }

    private async Task<bool> Welcome(Stream stream, CancellationToken cancellationToken)
    {
        try
        {
            var welcome = new ServiceWelcome(ChannelProtocol.Version);
            var type = ChannelJsonContext.Default.ServiceMessage;
            await MessageWriter.Write(stream, welcome, type, cancellationToken);
        }
        catch (IOException)
        {
            _logger.LogDebug("The agent in session {SessionId} left before the welcome.", _sessionId);
            return false;
        }

        _logger.Log(LevelOfNext(ref _loggedConnected), "Agent connected in session {SessionId}.", _sessionId);
        return true;
    }

    // Repeats are kept out of the normal log: an agent that reconnects in a loop would push older lines out of it.
    private static LogLevel LevelOfNext(ref bool logged)
    {
        var level = logged ? LogLevel.Debug : LogLevel.Information;
        logged = true;
        return level;
    }

    private void WarnMessage(ChannelProblem problem)
    {
        if (_warnedMessage)
            return;

        _warnedMessage = true;
        _logger.LogWarning(
            "The agent connection of session {SessionId} was ended for a message: {Problem}.",
            _sessionId,
            problem
        );
    }

    private enum ChannelProblem
    {
        LineTooLong,
        Malformed,
        OtherVersion,
        HeartbeatBeforeHello,
        StartBeforeHello,
        OverlayShownBeforeHello,
        RepeatedHello,
    }
}
