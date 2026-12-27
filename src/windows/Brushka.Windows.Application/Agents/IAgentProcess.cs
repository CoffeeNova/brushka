namespace Brushka.Windows.Application.Agents;

public interface IAgentProcess : IDisposable
{
    int Id { get; }

    /// <summary>Returns the exit code.</summary>
    Task<int> WaitForExit(CancellationToken cancellationToken);

    void Terminate();
}
