using System.ComponentModel;
using System.Globalization;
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

    public string Title => Get("ResetTitle");

    public string Text => Get("ResetText");

    public string? Problem => _hasProblem ? Get("ResetProblem") : null;

    public string ConfirmText => Get(_hasFailedBefore ? "ResetRetry" : "ResetConfirm");

    public string CancelText => Get("ResetCancel");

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

    private static string Get(string key) => AgentText.Get(key, CultureInfo.CurrentUICulture);

    // The empty name stands for all properties.
    private void Update(bool isBusy, bool hasProblem)
    {
        IsBusy = isBusy;
        _hasProblem = hasProblem;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(string.Empty));
    }
}
