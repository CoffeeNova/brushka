namespace Brushka.Windows.Agent.State;

// Lives as long as the agent. Read and changed only on the UI thread.
internal interface IAgentState
{
    event EventHandler? Changed;

    AgentStatus Current { get; }

    void Update(AgentStatus status);
}
