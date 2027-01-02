using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.State;

// Pairing is null while the service has not reported one.
internal sealed record AgentStatus(
    bool IsConnected,
    int? MinutesLeft,
    PairingStatus? Pairing = null,
    bool IsOverlayShown = false
);
