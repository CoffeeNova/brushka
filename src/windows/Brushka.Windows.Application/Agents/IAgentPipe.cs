namespace Brushka.Windows.Application.Agents;

public sealed record AgentConnection(Stream Stream, int ProcessId);

public interface IAgentPipe : IDisposable
{
    /// <summary>Waits for a client. The stream is valid until <see cref="Disconnect"/>.</summary>
    Task<AgentConnection> Accept(CancellationToken cancellationToken);

    void Disconnect();
}
