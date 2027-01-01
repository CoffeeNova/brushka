using System.ComponentModel;
using Brushka.Windows.Agent.Resources;

namespace Brushka.Windows.Agent.Reset;

internal sealed class ResetViewModel : IResetViewModel
{
    private readonly IResetClient _client;
    private bool _hasProblem;
    private bool _hasFailedBefore;

    public event PropertyChangedEventHandler? PropertyChanged;

    public event EventHandler? Finished;

    public ResetViewModel(IResetClient client)
    {
        _client = client;
    }

    public string Title => AgentText.GetCurrent("ResetTitle");

    public string Text => AgentText.GetCurrent("ResetText");

    public string? Problem => _hasProblem ? AgentText.GetCurrent("ResetProblem") : null;

    public string ConfirmText => AgentText.GetCurrent(_hasFailedBefore ? "ResetRetry" : "ResetConfirm");

    public string CancelText => AgentText.GetCurrent("ResetCancel");

    public bool IsBusy { get; private set; }

    public async Task Confirm()
    {
        if (IsBusy)
            return;

        Update(isBusy: true, hasProblem: false);
        var result = await _client.Reset(CancellationToken.None);
        var isDone = result is ResetConfirmed;
        _hasFailedBefore = !isDone;
        Update(isBusy: false, hasProblem: !isDone);
        if (isDone)
            Finished?.Invoke(this, EventArgs.Empty);
    }

    // The empty name stands for all properties.
    private void Update(bool isBusy, bool hasProblem)
    {
        IsBusy = isBusy;
        _hasProblem = hasProblem;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }
}
