using Brushka.Windows.Application.Sessions;

namespace Brushka.Windows.Application.Overlay;

internal sealed class OverlayOrders : IOverlayOrders
{
    private readonly Lock _gate = new();
    private readonly ISessionOverlayFactory _factory;
    private readonly Dictionary<SignIn, ISessionOverlay> _overlays = [];
    private readonly ISessionOverlay _development;

    public OverlayOrders(ISessionOverlayFactory factory)
    {
        _factory = factory;
        _development = factory.Create();
    }

    public ISessionOverlay OfSignIn(int sessionId, string userSid)
    {
        var signIn = new SignIn(sessionId, userSid);
        lock (_gate)
        {
            if (!_overlays.TryGetValue(signIn, out var overlay))
            {
                overlay = _factory.Create();
                _overlays.Add(signIn, overlay);
            }

            return overlay;
        }
    }

    public ISessionOverlay ForDevelopment() => _development;

    public void Forget(int sessionId, string userSid)
    {
        lock (_gate)
            _overlays.Remove(new SignIn(sessionId, userSid));
    }
}
