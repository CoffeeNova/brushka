using System.Threading.Channels;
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

    // The requests of the current connection. Written by the connection, read by the UI thread.
    private volatile Channel<AgentMessage>? _requests;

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

    public void StartPairing() => Request(new AgentStartPairing());

    public void ConfirmOverlay() => Request(new AgentOverlayShown());

    private void Request(AgentMessage message) => _requests?.Writer.TryWrite(message);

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
        Task? sending = null;
        try
        {
            var type = ChannelJsonContext.Default.ServiceMessage;
            await using var messages = MessageReader
                .ReadAll(stream, type, connection.Token)
                .GetAsyncEnumerator(connection.Token);
            if (await Greet(stream, messages, connection.Token))
            {
                sending = BeginConnection(stream, unwelcomed, connection);
                await Follow(messages);
            }
        }
        catch (IOException)
        {
            // Nothing is lost: the service left, and the caller connects again.
        }
        finally
        {
            await Close(connection, sending);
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
        Show(_ => new AgentStatus(IsConnected: true, MinutesLeft: null));
        var requests = Channel.CreateUnbounded<AgentMessage>();
        _requests = requests;
        return SendAll(stream, requests.Reader, connection);
    }

    private async Task Follow(IAsyncEnumerator<ReadMessageResult<ServiceMessage>> messages)
    {
        while (await messages.MoveNextAsync() && ChangeOf(messages.Current) is { } change)
            Show(change);
    }

    // Each message keeps what the others said. Null for anything else, which ends the connection.
    private static Func<AgentStatus, AgentStatus>? ChangeOf(ReadMessageResult<ServiceMessage> result) =>
        result is MessageReceived<ServiceMessage> received
            ? received.Message switch
            {
                ServiceTimeLeft timeLeft => status => status with { MinutesLeft = timeLeft.Minutes },
                ServicePairing pairing => status => status with { Pairing = pairing.Status },
                ServiceOverlay overlay => status => status with { IsOverlayShown = overlay.IsShown },
                ServiceWelcome => null,
            }
            : null;

    private async Task Close(CancellationTokenSource connection, Task? sending)
    {
        await connection.CancelAsync();
        if (sending is not null)
            await FinishConnection(sending, connection.Token);
    }

    private async Task FinishConnection(Task sending, CancellationToken cancellationToken)
    {
        _requests = null;
        Show(_ => new AgentStatus(IsConnected: false, MinutesLeft: null));
        try
        {
            await sending;
        }
        catch (Exception exception)
            when (exception is IOException
                || (exception is OperationCanceledException && cancellationToken.IsCancellationRequested)
            )
        {
            // Nothing is lost: the connection is over.
        }
    }

    // Heartbeats and requests take turns: messages must not mix.
    private async Task SendAll(Stream stream, ChannelReader<AgentMessage> requests, CancellationTokenSource connection)
    {
        using var gate = new SemaphoreSlim(1);
        await Task.WhenAll(
            EndReadingOnFailure(Beat(stream, gate, connection.Token), connection),
            EndReadingOnFailure(SendRequests(stream, gate, requests, connection.Token), connection)
        );
    }

    // A failure that is not a lost connection has to surface at once, so it also ends the reading.
    private static async Task EndReadingOnFailure(Task sending, CancellationTokenSource connection)
    {
        try
        {
            await sending;
        }
        catch (Exception exception) when (exception is not (IOException or OperationCanceledException))
        {
            await connection.CancelAsync();
            throw;
        }
    }

    private async Task Beat(Stream stream, SemaphoreSlim gate, CancellationToken cancellationToken)
    {
        while (!cancellationToken.IsCancellationRequested)
        {
            await _dispatcher.Run(static () => { }, cancellationToken);
            await SendInTurn(stream, gate, new AgentHeartbeat(), cancellationToken);
            await Task.Delay(_heartbeatInterval, _time, cancellationToken);
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private static async Task SendRequests(
        Stream stream,
        SemaphoreSlim gate,
        ChannelReader<AgentMessage> requests,
        CancellationToken cancellationToken
    )
    {
        await foreach (var request in requests.ReadAllAsync(cancellationToken))
            await SendInTurn(stream, gate, request, cancellationToken);
    }

    private static async Task SendInTurn(
        Stream stream,
        SemaphoreSlim gate,
        AgentMessage message,
        CancellationToken cancellationToken
    )
    {
        await gate.WaitAsync(cancellationToken);
        try
        {
            await Send(stream, message, cancellationToken);
        }
        finally
        {
            gate.Release();
        }
    }

    private static Task Send(Stream stream, AgentMessage message, CancellationToken cancellationToken) =>
        MessageWriter.Write(stream, message, ChannelJsonContext.Default.AgentMessage, cancellationToken);

    // The change is applied on the UI thread, where the state is read and written.
    private void Show(Func<AgentStatus, AgentStatus> change) =>
        _dispatcher.Post(() => _state.Update(change(_state.Current)));
}
