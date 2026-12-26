namespace Brushka.Windows.Agent.State;

internal sealed class AgentState : IAgentState
{
    public event EventHandler? Changed;

    public AgentStatus Current { get; private set; } = new(IsConnected: false, MinutesLeft: null);

    public void Update(AgentStatus status)
    {
        Current = status;
        Changed?.Invoke(this, EventArgs.Empty);
    }
}
