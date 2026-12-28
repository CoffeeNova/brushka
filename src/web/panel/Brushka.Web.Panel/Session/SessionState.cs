using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Session;

internal sealed class SessionState : ISessionState, ISessionStatusWriter, ISessionLossListener
{
    public event EventHandler? Changed;

    public SessionStatus Status { get; private set; } = new SessionStarting();

    public void Set(SessionStatus status)
    {
        Status = status;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    // During the start, SessionStarter decides what a lost session means.
    public void SessionLost()
    {
        if (Status is SignedIn)
            Set(new SessionEnded());
    }
}
