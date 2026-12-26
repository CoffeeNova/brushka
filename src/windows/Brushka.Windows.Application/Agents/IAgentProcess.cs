namespace Brushka.Windows.Application.Agents;

public interface IAgentProcess : IDisposable
{
    Task WaitForExit(CancellationToken cancellationToken);

    void Terminate();
}
