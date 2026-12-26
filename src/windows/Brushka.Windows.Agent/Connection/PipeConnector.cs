using System.IO.Pipes;
using System.Security.Principal;

namespace Brushka.Windows.Agent.Connection;

internal sealed class PipeConnector : IPipeConnector
{
    // The service grants exactly these. A client that asks for more, as PipeDirection.InOut does, is refused.
    private const PipeAccessRights Rights =
        PipeAccessRights.ReadData
        | PipeAccessRights.WriteData
        | PipeAccessRights.ReadAttributes
        | PipeAccessRights.WriteAttributes
        | PipeAccessRights.ReadPermissions
        | PipeAccessRights.Synchronize;

    // Without a limit the client polls for a missing pipe without a pause.
    private static readonly TimeSpan _connectLimit = TimeSpan.FromSeconds(1);

    public async Task<ConnectResult> Connect(string pipeName, CancellationToken cancellationToken)
    {
        NamedPipeClientStream? client = null;
        try
        {
            client = Client(pipeName);
            await client.ConnectAsync(_connectLimit, cancellationToken);
            var connected = new ServiceConnected(client);
            client = null;
            return connected;
        }
        catch (Exception exception)
            when (exception is IOException or TimeoutException or UnauthorizedAccessException)
        {
            // Nothing is lost: the caller tries again.
            return new ServiceUnavailable();
        }
        finally
        {
            if (client is not null)
                await client.DisposeAsync();
        }
    }

    // The server never needs to act as this user.
    private static NamedPipeClientStream Client(string pipeName) =>
        new(
            ".",
            pipeName,
            Rights,
            PipeOptions.Asynchronous,
            TokenImpersonationLevel.Anonymous,
            HandleInheritability.None
        );
}
