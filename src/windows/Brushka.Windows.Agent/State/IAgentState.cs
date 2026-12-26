namespace Brushka.Windows.Agent.State;

internal interface IAgentState
{
    event EventHandler? Changed;

    AgentStatus Current { get; }

    void Update(AgentStatus status);
}
