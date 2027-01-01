using System.ComponentModel;
using System.Globalization;
using Brushka.Windows.Agent.Browsing;
using Brushka.Windows.Agent.Connection;
using Brushka.Windows.Agent.Resources;
using Brushka.Windows.Agent.State;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Agent.Pairing;

internal sealed class PairingViewModel : IPairingViewModel
{
    private readonly IAgentState _state;
    private readonly IServiceLink _link;
    private readonly IBrowser _browser;
    private readonly IShownCode _shown;
    private PairingStatus? _status;
    private bool _isUpdated;

    public event PropertyChangedEventHandler? PropertyChanged;

    public PairingViewModel(IAgentState state, IServiceLink link, IBrowser browser, IShownCode shown)
    {
        _state = state;
        _link = link;
        _browser = browser;
        _shown = shown;
        Accept(state.Current.Pairing);
        state.Changed += OnStateChanged;
    }

    public string Title => AgentText.GetCurrent("PairingTitle");

    public string Heading =>
        _status switch
        {
            PairingPreparing => AgentText.GetCurrent("PairingPreparing"),
            PairingCode => AgentText.GetCurrent("PairingCode"),
            PairingStopped => AgentText.GetCurrent("PairingStopped"),
            PairingConnected => AgentText.GetCurrent("PairingConnected"),
            PairingUnavailable or null => AgentText.GetCurrent("PairingUnavailable"),
        };

    public string Text =>
        _status switch
        {
            PairingPreparing => AgentText.GetCurrent("PairingPreparingText"),
            PairingCode => AgentText.GetCurrent("PairingCodeText"),
            PairingStopped => AgentText.GetCurrent("PairingStoppedText"),
            PairingConnected => AgentText.GetCurrent("PairingNextStep"),
            PairingUnavailable or null => AgentText.GetCurrent("PairingUnavailableText"),
        };

    public string? Code => (_status as PairingCode)?.UserCode;

    public QrMatrix? Qr { get; private set; }

    public string QrName => AgentText.GetCurrent("PairingQrName");

    public string? UpdatedNote => _status is PairingCode && _isUpdated ? AgentText.GetCurrent("PairingUpdated") : null;

    public string? FamilyText =>
        _status is PairingConnected { FamilyName: { } name }
            ? AgentText.Format("PairingFamily", CultureInfo.CurrentUICulture, name)
            : null;

    public string? ActionText =>
        _status switch
        {
            PairingCode => AgentText.GetCurrent("PairingOpen"),
            PairingStopped => AgentText.GetCurrent("PairingGetCode"),
            PairingPreparing or PairingUnavailable or PairingConnected or null => null,
        };

    public Task Act()
    {
        if (_status is PairingCode code)
            return _browser.Open(new Uri(code.Link));

        if (_status is PairingStopped)
            _link.StartPairing();

        return Task.CompletedTask;
    }

    public void Dispose() => _state.Changed -= OnStateChanged;

    // The empty name stands for all properties.
    private void OnStateChanged(object? sender, EventArgs e)
    {
        Accept(_state.Current.Pairing);
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }

    private void Accept(PairingStatus? status)
    {
        _status = status;
        Qr = status is PairingCode code ? QrMatrix.Encode(code.Link) : null;
        if (Code is { } shown)
            Remember(shown);
    }

    // The same code again, as after a lost connection, leaves the note as it was.
    private void Remember(string code)
    {
        if (string.Equals(code, _shown.Last, StringComparison.Ordinal))
            return;

        _isUpdated = _shown.Last is not null;
        _shown.Last = code;
    }
}
