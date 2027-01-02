using Brushka.Windows.Application.Broadcasting;

namespace Brushka.Windows.Application.Overlay;

internal sealed class SessionOverlay : ISessionOverlay
{
    private readonly Lock _gate = new();
    private readonly ILatestValueBroadcaster<OverlayOrder> _orders;
    private bool _isShown;
    private bool _isConfirmed;

    public SessionOverlay(ILatestValueBroadcaster<OverlayOrder> orders)
    {
        _orders = orders;
    }

    public bool IsConfirmed
    {
        get
        {
            lock (_gate)
                return _isConfirmed;
        }
    }

    public void Show()
    {
        lock (_gate)
        {
            _isShown = true;
            _orders.Publish(new OverlayOrder(IsShown: true));
        }
    }

    public void Hide()
    {
        lock (_gate)
        {
            _isShown = false;
            _isConfirmed = false;
            _orders.Publish(new OverlayOrder(IsShown: false));
        }
    }

    public IAsyncEnumerable<OverlayOrder> Watch(CancellationToken cancellationToken) =>
        _orders.Watch(cancellationToken);

    // Without an order to show, this is a confirmation that crossed a hide on the way.
    public void Confirm()
    {
        lock (_gate)
            _isConfirmed = _isShown;
    }

    public void WithdrawConfirmation()
    {
        lock (_gate)
            _isConfirmed = false;
    }
}
