namespace Brushka.Windows.Agent.State;

// Lives as long as the agent. Read and changed only on the UI thread.
internal interface IAgentState
{
    AgentStatus Current { get; }

    event EventHandler? Changed;

    void Update(AgentStatus status);
}
