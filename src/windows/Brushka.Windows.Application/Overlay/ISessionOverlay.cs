namespace Brushka.Windows.Application.Overlay;

// The confirmation is only a hint: the agent runs as the child, who can forge it. Never allow anything because of it.
public interface ISessionOverlay
{
    bool IsConfirmed { get; }

    void Show();

    void Hide();

    IAsyncEnumerable<OverlayOrder> Watch(CancellationToken cancellationToken);

    void Confirm();

    void WithdrawConfirmation();
}
