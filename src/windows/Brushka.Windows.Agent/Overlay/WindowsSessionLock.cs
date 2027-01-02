using System.Runtime.InteropServices;

namespace Brushka.Windows.Agent.Overlay;

internal sealed partial class WindowsSessionLock : ISessionLock
{
    public LockSessionResult Lock()
    {
        if (LockWorkStation())
            return new SessionLockStarted();

        return new SessionLockFailedError(Marshal.GetLastPInvokeError());
    }

    [LibraryImport("user32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static partial bool LockWorkStation();
}
