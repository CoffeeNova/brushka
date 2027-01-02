namespace Brushka.Windows.Agent.Overlay;

// Windows locks the session after the call has returned, so a success only means that it has started.
internal sealed record SessionLockStarted;

internal sealed record SessionLockFailedError(int Win32Error);

internal union LockSessionResult(SessionLockStarted, SessionLockFailedError);
