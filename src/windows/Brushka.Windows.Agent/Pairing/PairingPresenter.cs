using Brushka.Windows.Agent.State;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.Pairing;

internal sealed class PairingPresenter : IPairingPresenter
{
    private readonly IAgentState _state;
    private readonly IPairingWindowFactory _windows;
    private readonly IShownCode _shown;
    private IPairingWindow? _open;
    private PairingStatus? _previous;

    public PairingPresenter(IAgentState state, IPairingWindowFactory windows, IShownCode shown)
    {
        _state = state;
        _windows = windows;
        _shown = shown;
    }

    public void Start() => _state.Changed += OnChanged;

    public void Show()
    {
        if (_open is not null)
        {
            _open.Activate();
            return;
        }

        var window = _windows.Create();
        window.Closed += (_, _) => Close(window);
        _open = window;
        window.Show();
    }

    // The window opens by itself only when a pairing begins. Later it stays as the user left it.
    private void OnChanged(object? sender, EventArgs e)
    {
        // A lost connection says nothing about the pairing, so the status before it still counts.
        if (_state.Current.Pairing is not { } status)
            return;

        var begins = NeedsPairing(status) && _previous is null or PairingConnected;
        _previous = status;
        if (status is PairingConnected)
            _shown.Last = null;

        if (begins)
            Show();
    }

    private static bool NeedsPairing(PairingStatus status) =>
        status is PairingPreparing or PairingCode or PairingUnavailable;

    private void Close(IPairingWindow window)
    {
        _open = null;
        window.ViewModel.Dispose();
    }
}
