namespace Brushka.Windows.Agent.State;

internal sealed record AgentStatus(bool IsConnected, int? MinutesLeft);
