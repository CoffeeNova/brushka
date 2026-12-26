namespace Brushka.Windows.Application.Agents;

public interface IAgentSupervisor
{
    Task Run(CancellationToken cancellationToken);
}
