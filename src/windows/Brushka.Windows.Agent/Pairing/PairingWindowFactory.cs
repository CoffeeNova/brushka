using Brushka.Windows.Agent.Browsing;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.State;

namespace Brushka.Windows.Agent.Pairing;

internal sealed class PairingWindowFactory : IPairingWindowFactory
{
    private readonly IAgentState _state;
    private readonly IServiceLink _link;
    private readonly IBrowser _browser;
    private readonly IShownCode _shown;

    public PairingWindowFactory(IAgentState state, IServiceLink link, IBrowser browser, IShownCode shown)
    {
        _state = state;
        _link = link;
        _browser = browser;
        _shown = shown;
    }

    public IPairingWindow Create() =>
        new PairingWindow { DataContext = new PairingViewModel(_state, _link, _browser, _shown) };
}
