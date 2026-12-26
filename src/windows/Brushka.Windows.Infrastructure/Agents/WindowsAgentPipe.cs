using System.IO.Pipes;
using System.Runtime.InteropServices;
using Brushka.Windows.Application.Agents;
using Microsoft.Win32.SafeHandles;

namespace Brushka.Windows.Infrastructure.Agents;

internal sealed partial class WindowsAgentPipe : IAgentPipe
{
    // ERROR_NO_DATA: a previous client has closed its handle.
    private const int ClientLeft = 232;
    private const int Win32CodeMask = 0xFFFF;

    private readonly NamedPipeServerStream _server;

    public WindowsAgentPipe(NamedPipeServerStream server)
    {
        _server = server;
    }

    public async Task<AgentConnection> Accept(CancellationToken cancellationToken)
    {
        while (true)
        {
            if (!await TryConnect(cancellationToken))
                Release();
            else if (GetNamedPipeClientProcessId(_server.SafePipeHandle, out var id))
                return new AgentConnection(_server, id);
            else
                _server.Disconnect();
        }
    }

    // A client that left is still connected for Windows until this is called, also when a read has seen it leave.
    public void Disconnect() => _server.Disconnect();

    public void Dispose() => _server.Dispose();

    internal PipeSecurity Security() => _server.GetAccessControl();

    // A client that connected and left before the wait never became a connection of the stream, which therefore
    // refuses to disconnect it. Without the native call every later wait fails the same way.
    // A failure needs no handling: the next wait fails again and this is called again.
    private void Release() => _ = DisconnectNamedPipe(_server.SafePipeHandle);

    private async Task<bool> TryConnect(CancellationToken cancellationToken)
    {
        try
        {
            await _server.WaitForConnectionAsync(cancellationToken);
            return true;
        }
        catch (IOException exception) when ((exception.HResult & Win32CodeMask) == ClientLeft)
        {
            // Nothing is lost: the client left before it was accepted, and the next one is awaited.
            return false;
        }
    }

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool DisconnectNamedPipe(SafePipeHandle pipe);

    [LibraryImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool GetNamedPipeClientProcessId(SafePipeHandle pipe, out int clientProcessId);
}
