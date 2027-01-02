namespace Brushka.Windows.Application.Overlay;

public interface IOverlayOrders
{
    ISessionOverlay OfSignIn(int sessionId, string userSid);

    ISessionOverlay ForDevelopment();

    void Forget(int sessionId, string userSid);
}
