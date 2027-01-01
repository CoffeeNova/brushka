using System.ComponentModel;

namespace Brushka.Windows.Agent.Reset;

internal interface IResetViewModel : INotifyPropertyChanged
{
    // The PC was reset, so the window has nothing more to do.
    event EventHandler? Finished;

    string Title { get; }

    string Text { get; }

    string? Problem { get; }

    string ConfirmText { get; }

    string CancelText { get; }

    bool IsBusy { get; }

    Task Confirm();
}
