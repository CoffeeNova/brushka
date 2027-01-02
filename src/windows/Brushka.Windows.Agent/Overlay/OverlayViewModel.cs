using Brushka.Windows.Agent.Resources;

namespace Brushka.Windows.Agent.Overlay;

internal sealed class OverlayViewModel : IOverlayViewModel
{
    private readonly ISessionLock _sessionLock;

    public OverlayViewModel(ISessionLock sessionLock)
    {
        _sessionLock = sessionLock;
    }

    public string Heading => AgentText.GetCurrent("OverlayHeading");

    public string Text => AgentText.GetCurrent("OverlayText");

    public string ActionText => AgentText.GetCurrent("OverlayAction");

    // A failure changes nothing: the overlay stays, and the button can be pressed again.
    public void Act() => _sessionLock.Lock();
}
