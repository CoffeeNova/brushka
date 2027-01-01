using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.Reset;

internal sealed class ResetClient : IResetClient
{
    private static readonly TimeSpan _reconnectPause = TimeSpan.FromSeconds(1);

    private readonly IPipeConnector _connector;
    private readonly TimeProvider _time;

    public ResetClient(IPipeConnector connector, TimeProvider time)
    {
        _connector = connector;
        _time = time;
    }

    // One limit for connecting, sending, and reading.
    public async Task<ResetResult> Reset(CancellationToken cancellationToken)
    {
        using var limit = new CancellationTokenSource(ResetProtocol.TimeLimit, _time);
        using var attempt = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        try
        {
            await using var stream = await Connect(attempt.Token);
            return await Ask(stream, attempt.Token);
        }
        catch (Exception exception)
            when (exception is IOException
                || (exception is OperationCanceledException && !cancellationToken.IsCancellationRequested)
            )
        {
            return new ResetNotDoneError();
        }
    }

    // The pipe serves one client at a time, so another request can hold it for a moment.
    private async Task<Stream> Connect(CancellationToken cancellationToken)
    {
        while (true)
        {
            if (await _connector.Connect(ResetProtocol.PipeName, cancellationToken) is ServiceConnected connected)
                return connected.Stream;

            await Task.Delay(_reconnectPause, _time, cancellationToken);
        }
    }

    private static async Task<ResetResult> Ask(Stream stream, CancellationToken cancellationToken)
    {
        var context = ChannelJsonContext.Default;
        await MessageWriter.Write(stream, new ResetPairing(), context.ResetRequest, cancellationToken);
        await using var replies = MessageReader
            .ReadAll(stream, context.ResetReply, cancellationToken)
            .GetAsyncEnumerator(cancellationToken);
        var isDone =
            await replies.MoveNextAsync() && replies.Current is MessageReceived<ResetReply> { Message: ResetDone };
        return isDone ? new ResetConfirmed() : new ResetNotDoneError();
    }
}
