namespace Brushka.Windows.Application.Overlay;

// IsConfirmed is only a hint (ADR-0005).
public interface ISessionOverlay
{
    bool IsConfirmed { get; }

    void Show();

    void Hide();

    IAsyncEnumerable<OverlayOrder> Watch(CancellationToken cancellationToken);

    void Confirm();

    void WithdrawConfirmation();
}
