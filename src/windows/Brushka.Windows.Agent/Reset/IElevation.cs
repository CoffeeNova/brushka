namespace Brushka.Windows.Agent.Reset;

internal sealed record ElevatedStarted;

internal sealed record ElevationDeclinedError;

internal sealed record ElevationFailedError(int Win32Error);

internal union ElevateResult(ElevatedStarted, ElevationDeclinedError, ElevationFailedError);

internal interface IElevation
{
    /// <summary>Starts this program as administrator. Blocks until the UAC dialog was answered.</summary>
    ElevateResult Start(string argument);
}
