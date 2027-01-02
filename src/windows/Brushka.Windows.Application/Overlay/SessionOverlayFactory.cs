using Brushka.Windows.Application.Broadcasting;

namespace Brushka.Windows.Application.Overlay;

internal sealed class SessionOverlayFactory : ISessionOverlayFactory
{
    public ISessionOverlay Create() => new SessionOverlay(new LatestValueBroadcaster<OverlayOrder>());
}
