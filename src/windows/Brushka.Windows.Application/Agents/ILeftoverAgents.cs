namespace Brushka.Windows.Application.Agents;

internal interface ILeftoverAgents
{
    Task EndAll(CancellationToken cancellationToken);
}
