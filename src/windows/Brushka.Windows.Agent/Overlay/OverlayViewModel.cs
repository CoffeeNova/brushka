using System.ComponentModel;
using System.Diagnostics;
using Brushka.Windows.Agent.Resources;

namespace Brushka.Windows.Agent.Overlay;

internal sealed class OverlayViewModel : IOverlayViewModel
{
    internal const string HeadingKey = "OverlayHeading";

    private static readonly TimeSpan _ignoredTime = TimeSpan.FromSeconds(1);

    private readonly ISessionLock _sessionLock;
    private readonly TimeProvider _time;
    private long _ignoredSince;
    private bool _hasProblem;

    public event PropertyChangedEventHandler? PropertyChanged;

    public OverlayViewModel(ISessionLock sessionLock, TimeProvider time)
    {
        _sessionLock = sessionLock;
        _time = time;
        _ignoredSince = time.GetTimestamp();
    }

    public string Heading => AgentText.GetCurrent(HeadingKey);

    public string Text => AgentText.GetCurrent("OverlayText");

    public string ActionText => AgentText.GetCurrent("OverlayAction");

    public string? Problem => _hasProblem ? AgentText.GetCurrent("OverlayProblem") : null;

    public void RestartIgnoredTime() => _ignoredSince = _time.GetTimestamp();

    public void Act()
    {
        if (_time.GetElapsedTime(_ignoredSince) < _ignoredTime)
            return;

        _hasProblem = _sessionLock.Lock() switch
        {
            SessionLockStarted => false,
            SessionLockFailedError => true,
            null => throw new UnreachableException(),
        };
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(nameof(Problem)));
    }
}
