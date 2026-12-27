using System.ComponentModel;
using System.Globalization;
using Brushka.Windows.Agent.About;
using Brushka.Windows.Agent.Resources;
using Brushka.Windows.Agent.State;

namespace Brushka.Windows.Agent.Tray;

internal sealed class TrayViewModel : ITrayViewModel
{
    private readonly IAgentState _state;
    private readonly IAboutPresenter _about;

    public event PropertyChangedEventHandler? PropertyChanged;

    public TrayViewModel(IAgentState state, IAboutPresenter about)
    {
        _state = state;
        _about = about;
        Tooltip = TooltipOf(state.Current);
        state.Changed += (_, _) => Refresh();
    }

    public bool IsShown { get; private set; }

    public string Tooltip { get; private set; }

    public string AboutText => AgentText.Get("About", CultureInfo.CurrentUICulture);

    public void OpenAbout() => _about.Show();

    private static string TooltipOf(AgentStatus status) =>
        TimeLeftText.Tooltip(status.MinutesLeft, CultureInfo.CurrentUICulture);

    private void Refresh()
    {
        var wasShown = IsShown;
        IsShown |= _state.Current.IsConnected;
        Tooltip = TooltipOf(_state.Current);
        if (IsShown != wasShown)
            Announce(nameof(IsShown));

        Announce(nameof(Tooltip));
    }

    private void Announce(string property) => PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(property));
}
