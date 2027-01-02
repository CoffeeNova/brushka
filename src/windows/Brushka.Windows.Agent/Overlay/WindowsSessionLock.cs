using System.Runtime.InteropServices;

namespace Brushka.Windows.Agent.Overlay;

internal sealed partial class WindowsSessionLock : ISessionLock
{
    public LockSessionResult Lock()
    {
        if (LockWorkStation())
            return new SessionLockStarted();

        return new SessionLockFailedError();
    }

    [LibraryImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool LockWorkStation();
}
