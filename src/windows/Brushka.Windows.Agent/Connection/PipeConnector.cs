using System.IO.Pipes;
using System.Security.Principal;
using Brushka.Windows.Contracts.Channel;

namespace Brushka.Windows.Agent.Connection;

internal sealed class PipeConnector : IPipeConnector
{
    public async Task<ConnectResult> Connect(string pipeName, CancellationToken cancellationToken)
    {
        var client = Client(pipeName);
        var connected = false;
        try
        {
            connected = await TryConnect(client, cancellationToken);
            if (connected)
                return new ServiceConnected(client);

            return new ServiceUnavailableError();
        }
        finally
        {
            if (!connected)
                await client.DisposeAsync();
        }
    }

    // One attempt per call: the client otherwise polls for a missing pipe without a pause until the time is up,
    // and the caller already repeats.
    private static async Task<bool> TryConnect(NamedPipeClientStream client, CancellationToken cancellationToken)
    {
        try
        {
            await client.ConnectAsync(TimeSpan.Zero, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is IOException or TimeoutException or UnauthorizedAccessException)
        {
            // Nothing is lost: the caller tries again.
            return false;
        }
    }

    // The server never needs to act as this user.
    private static NamedPipeClientStream Client(string pipeName) =>
        new(
            ".",
            pipeName,
            ChannelProtocol.ClientRights,
            PipeOptions.Asynchronous,
            TokenImpersonationLevel.Anonymous,
            HandleInheritability.None
        );
}
