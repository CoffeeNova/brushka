namespace Brushka.Windows.Agent.Connection;

internal sealed record ServiceConnected(Stream Stream);

internal sealed record ServiceUnavailable;

internal union ConnectResult(ServiceConnected, ServiceUnavailable);

internal interface IPipeConnector
{
    Task<ConnectResult> Connect(string pipeName, CancellationToken cancellationToken);
}
