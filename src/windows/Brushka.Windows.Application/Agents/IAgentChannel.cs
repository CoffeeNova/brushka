namespace Brushka.Windows.Application.Agents;

public interface IAgentChannel : IDisposable
{
    string PipeName { get; }

    bool HasHeartbeat { get; }

    /// <summary>Serves one connection after another until cancelled. A null process ID accepts every process.</summary>
    Task Serve(int? processId, CancellationToken cancellationToken);

    /// <summary>Ends when the agent has been silent for too long, counted from this call.</summary>
    Task WaitForSilence(CancellationToken cancellationToken);
}
