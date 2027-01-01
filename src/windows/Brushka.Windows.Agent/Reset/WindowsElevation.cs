using System.ComponentModel;
using System.Diagnostics;

namespace Brushka.Windows.Agent.Reset;

internal sealed class WindowsElevation : IElevation
{
    // ERROR_CANCELLED: the user declined the UAC dialog.
    private const int Cancelled = 1223;

    public ElevateResult Start(string argument)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!, argument) { UseShellExecute = true, Verb = "runas" };
        try
        {
            using var process = Process.Start(start);
            return new ElevatedStarted();
        }
        catch (Win32Exception exception) when (exception.NativeErrorCode == Cancelled)
        {
            return new ElevationDeclinedError();
        }
        catch (Win32Exception exception)
        {
            return new ElevationFailedError(exception.NativeErrorCode);
        }
    }
}
