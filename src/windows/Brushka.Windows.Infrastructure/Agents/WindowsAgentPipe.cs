using System.IO.Pipes;
using System.Runtime.InteropServices;
using Brushka.Windows.Application.Agents;
using Microsoft.Win32.SafeHandles;

namespace Brushka.Windows.Infrastructure.Agents;

internal sealed partial class WindowsAgentPipe : IAgentPipe
{
    private readonly NamedPipeServerStream _server;

    public WindowsAgentPipe(NamedPipeServerStream server)
    {
        _server = server;
    }

    public async Task<AgentConnection> Accept(CancellationToken cancellationToken)
    {
        while (true)
        {
            if (await TryConnect(cancellationToken) && GetNamedPipeClientProcessId(_server.SafePipeHandle, out var id))
                return new AgentConnection(_server, id);

            // The client is gone already, or Windows cannot say who it is.
            _server.Disconnect();
        }
    }

    // A client that left is still connected for Windows until this is called.
    public void Disconnect()
    {
        if (_server.IsConnected)
            _server.Disconnect();
    }

    public void Dispose() => _server.Dispose();

    internal PipeSecurity Security() => _server.GetAccessControl();

    private async Task<bool> TryConnect(CancellationToken cancellationToken)
    {
        try
        {
            await _server.WaitForConnectionAsync(cancellationToken);
            return true;
        }
        catch (IOException)
        {
            // Nothing is lost: the client left before it was accepted, and the next one is awaited.
            return false;
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out int clientProcessId);
}
