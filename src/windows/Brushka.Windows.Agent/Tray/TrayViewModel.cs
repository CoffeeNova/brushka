using System.ComponentModel;
using System.Globalization;
using Brushka.Windows.Agent.About;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Pairing;
using Brushka.Windows.Agent.Reset;
using Brushka.Windows.Agent.Resources;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.Tray;

internal sealed class TrayViewModel : ITrayViewModel
{
    private readonly IAgentState _state;
    private readonly IAboutPresenter _about;
    private readonly IPairingPresenter _pairing;
    private readonly IServiceLink _link;
    private readonly IResetLauncher _reset;

    public event PropertyChangedEventHandler? PropertyChanged;

    public TrayViewModel(
        IAgentState state,
        IAboutPresenter about,
        IPairingPresenter pairing,
        IServiceLink link,
        IResetLauncher reset
    )
    {
        _state = state;
        _about = about;
        _pairing = pairing;
        _link = link;
        _reset = reset;
        Tooltip = TooltipOf(state.Current);
        state.Changed += (_, _) => Refresh();
    }

    public bool IsShown { get; private set; }

    public string Tooltip { get; private set; }

    public string? PairingText =>
        _state.Current.Pairing switch
        {
            null => null,
            PairingConnected => AgentText.GetCurrent("TrayConnectAgain"),
            PairingPreparing or PairingCode or PairingStopped or PairingUnavailable => AgentText.GetCurrent(
                "TrayConnect"
            ),
        };

    public string AboutText => AgentText.GetCurrent("About");

    public async Task Pair()
    {
        var status = _state.Current.Pairing;
        if (status is PairingConnected)
        {
            await _reset.Start();
            return;
        }

        if (status is PairingStopped)
            _link.StartPairing();

        if (status is not null)
            _pairing.Show();
    }

    public void OpenAbout() => _about.Show();

    private static string TooltipOf(AgentStatus status) =>
        status.Pairing is null or PairingConnected
            ? TimeLeftText.Tooltip(status.MinutesLeft, CultureInfo.CurrentUICulture)
            : AgentText.GetCurrent("TrayNotSetUp");

    private void Refresh()
    {
        var wasShown = IsShown;
        IsShown |= _state.Current.IsConnected;
        Tooltip = TooltipOf(_state.Current);
        if (IsShown != wasShown)
            Announce(nameof(IsShown));

        Announce(nameof(Tooltip));
        Announce(nameof(PairingText));
    }

    private void Announce(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
