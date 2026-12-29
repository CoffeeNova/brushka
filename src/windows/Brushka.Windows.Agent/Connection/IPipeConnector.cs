namespace Brushka.Windows.Agent.Connection;

internal sealed record ServiceConnected(Stream Stream);

internal sealed record ServiceUnavailableError;

internal union ConnectResult(ServiceConnected, ServiceUnavailableError);

internal interface IPipeConnector
{
    Task<ConnectResult> Connect(string pipeName, CancellationToken cancellationToken);
}
