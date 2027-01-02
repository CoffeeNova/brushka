namespace Brushka.Windows.Application.Overlay;

public interface IOverlayOrders
{
    // Ask for it each time: the overlay of a sign-in that has ended is replaced.
    ISessionOverlay OfSignIn(int sessionId, string userSid);

    ISessionOverlay ForDevelopment();

    void Forget(int sessionId, string userSid);
}
