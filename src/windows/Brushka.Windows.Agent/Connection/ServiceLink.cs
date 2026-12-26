using Brushka.Windows.Agent.State;
using Brushka.Windows.Agent.Threading;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Agent.Connection;

internal sealed class ServiceLink : IServiceLink
{
    private static readonly TimeSpan _welcomeLimit = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan _reconnectPause = TimeSpan.FromSeconds(1);
    private static readonly TimeSpan _heartbeatInterval = TimeSpan.FromSeconds(5);

    private readonly IPipeConnector _connector;
    private readonly IAgentState _state;
    private readonly IUiDispatcher _dispatcher;
    private readonly TimeProvider _time;

    public ServiceLink(IPipeConnector connector, IAgentState state, IUiDispatcher dispatcher, TimeProvider time)
    {
        _connector = connector;
        _state = state;
        _dispatcher = dispatcher;
        _time = time;
    }

    public async Task<LinkEnd> Run(string pipeName, CancellationToken cancellationToken)
    {
        // Switched off by the first welcome.
        using var unwelcomed = new CancellationTokenSource(_welcomeLimit, _time);
        using var link = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, unwelcomed.Token);
        try
        {
            while (true)
            {
                await Connect(pipeName, unwelcomed, link.Token);
                await Task.Delay(_reconnectPause, _time, link.Token);
            }
        }
        catch (OperationCanceledException) when (link.IsCancellationRequested)
        {
            // Nothing is lost: the reason is in the return value.
            return cancellationToken.IsCancellationRequested ? LinkEnd.Stopped : LinkEnd.NeverWelcomed;
        }
    }

    private async Task Connect(string pipeName, CancellationTokenSource unwelcomed, CancellationToken cancellationToken)
    {
        var result = await _connector.Connect(pipeName, cancellationToken);
        if (result is not ServiceConnected connected)
            return;

        await using var stream = connected.Stream;
        await Talk(stream, unwelcomed, cancellationToken);
        cancellationToken.ThrowIfCancellationRequested();
    }

    private async Task Talk(Stream stream, CancellationTokenSource unwelcomed, CancellationToken cancellationToken)
    {
        // Ends everything started on this connection.
        using var connection = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        Task? heartbeats = null;
        try
        {
            var type = ChannelJsonContext.Default.ServiceMessage;
            await using var messages = MessageReader
                .ReadAll(stream, type, connection.Token)
                .GetAsyncEnumerator(connection.Token);
            if (await Greet(stream, messages, connection.Token))
            {
                heartbeats = BeginConnection(stream, unwelcomed, connection);
                await Follow(messages);
            }
        }
        catch (IOException)
        {
            // Nothing is lost: the service left, and the caller connects again.
        }
        finally
        {
            await Close(connection, heartbeats);
        }
    }

    private static async Task<bool> Greet(
        Stream stream,
        IAsyncEnumerator<ReadMessageResult<ServiceMessage>> messages,
        CancellationToken cancellationToken
    )
    {
        await Send(stream, new AgentHello(ChannelProtocol.Version), cancellationToken);
        return await messages.MoveNextAsync()
            && messages.Current is MessageReceived<ServiceMessage> received
            && received.Message is ServiceWelcome { ProtocolVersion: ChannelProtocol.Version };
    }

    private Task BeginConnection(Stream stream, CancellationTokenSource unwelcomed, CancellationTokenSource connection)
    {
        unwelcomed.CancelAfter(Timeout.InfiniteTimeSpan);
        Show(new AgentStatus(IsConnected: true, MinutesLeft: null));
        return SendHeartbeats(stream, connection);
    }

    private async Task Follow(IAsyncEnumerator<ReadMessageResult<ServiceMessage>> messages)
    {
        while (await messages.MoveNextAsync() && TimeLeft(messages.Current) is { } timeLeft)
            Show(new AgentStatus(IsConnected: true, timeLeft.Minutes));
    }

    // Null for anything else, which ends the connection.
    private static ServiceTimeLeft? TimeLeft(ReadMessageResult<ServiceMessage> result) =>
        result is MessageReceived<ServiceMessage> { Message: ServiceTimeLeft timeLeft } ? timeLeft : null;

    private async Task Close(CancellationTokenSource connection, Task? heartbeats)
    {
        await connection.CancelAsync();
        if (heartbeats is not null)
            await FinishConnection(heartbeats, connection.Token);
    }

    private async Task FinishConnection(Task heartbeats, CancellationToken cancellationToken)
    {
        Show(new AgentStatus(IsConnected: false, MinutesLeft: null));
        try
        {
            await heartbeats;
        }
        catch (Exception exception)
            when (exception is IOException
                || (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
            )
        {
            // Nothing is lost: the connection is over.
        }
    }

    // A failure that is not a lost connection has to surface at once, so it also ends the reading.
    private async Task SendHeartbeats(Stream stream, CancellationTokenSource connection)
    {
        try
        {
            await Beat(stream, connection.Token);
        }
        catch (Exception exception) when (exception is not (IOException or OperationCanceledException))
        {
            await connection.CancelAsync();
            throw;
        }
    }

    private async Task Beat(Stream stream, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await _dispatcher.Run(static () => { }, cancellationToken);
            await Send(stream, new AgentHeartbeat(), cancellationToken);
            await Task.Delay(_heartbeatInterval, _time, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private static Task Send(Stream stream, AgentMessage message, CancellationToken cancellationToken) =>
        MessageWriter.Write(stream, message, ChannelJsonContext.Default.AgentMessage, cancellationToken);

    private void Show(AgentStatus status) => _dispatcher.Post(() => _state.Update(status));
}
