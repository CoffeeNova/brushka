using System.Diagnostics;
using Brushka.Windows.Application.Agents;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Contracts.Channel;
using Brushka.Windows.Contracts.Pairing;
using Microsoft.Extensions.Logging;

namespace Brushka.Windows.Application.Pairing;

// Why the connected program is not checked: ADR-0005.
internal sealed class ResetListener : IResetListener
{
    private readonly IAgentPipes _pipes;
    private readonly IPairingReset _reset;
    private readonly TimeProvider _time;
    private readonly ILogger<ResetListener> _logger;

    public ResetListener(IAgentPipes pipes, IPairingReset reset, TimeProvider time, ILogger<ResetListener> logger)
    {
        _pipes = pipes;
        _reset = reset;
        _time = time;
        _logger = logger;
    }

    public Task Run(CancellationToken cancellationToken) =>
        _pipes.CreateForAdministrators(ResetProtocol.PipeName) switch
        {
            AgentPipeCreated created => Serve(created.Pipe, cancellationToken),
            PipeCreationFailedError error => Report(error),
            null => throw new UnreachableException(),
        };

    private async Task Serve(IAgentPipe pipe, CancellationToken cancellationToken)
    {
        using (pipe)
        {
            while (!cancellationToken.IsCancellationRequested)
            {
                var connection = await pipe.Accept(cancellationToken);
                await Talk(connection.Stream, cancellationToken);
                pipe.Disconnect();
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    private async Task Talk(Stream stream, CancellationToken cancellationToken)
    {
        using var limit = new CancellationTokenSource(ResetProtocol.TimeLimit, _time);
        using var connection = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken, limit.Token);
        try
        {
            await Answer(stream, limit, connection.Token, cancellationToken);
        }
        catch (IOException)
        {
            // Nothing is lost: the client left, and the result of the reset stays.
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // Nothing is lost: the time limit passed, and the next client is served.
        }
    }

    private async Task Answer(
        Stream stream,
        CancellationTokenSource limit,
        CancellationToken connectionToken,
        CancellationToken cancellationToken
    )
    {
        await using var requests = MessageReader
            .ReadAll(stream, ChannelJsonContext.Default.ResetRequest, connectionToken)
            .GetAsyncEnumerator(connectionToken);
        if (!await requests.MoveNextAsync() || requests.Current is not MessageReceived<ResetRequest>)
            return;

        // The limit is for the client. A reset that has begun is always answered.
        limit.CancelAfter(Timeout.InfiniteTimeSpan);
        var reply = await Reset(cancellationToken);
        limit.CancelAfter(ResetProtocol.TimeLimit);
        await MessageWriter.Write(stream, reply, ChannelJsonContext.Default.ResetReply, connectionToken);
        await WaitUntilClientLeaves(requests);
    }

    private async Task<ResetReply> Reset(CancellationToken cancellationToken) =>
        await _reset.Reset(cancellationToken) switch
        {
            PairingWasReset => new ResetDone(),
            LocalDatabaseError => new ResetFailed(),
            null => throw new UnreachableException(),
        };

    // A disconnect discards an answer that was not read yet. Further requests are ignored.
    private static async Task WaitUntilClientLeaves(IAsyncEnumerator<ReadMessageResult<ResetRequest>> requests)
    {
        var isConnected = true;
        while (isConnected)
            isConnected = await requests.MoveNextAsync();
    }

    private Task Report(PipeCreationFailedError error)
    {
        _logger.LogWarning(
            "Creating the pipe for administrators failed with error {Win32Error}. The pairing cannot be reset.",
            error.Win32Error
        );
        return Task.CompletedTask;
    }
}
