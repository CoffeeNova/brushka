namespace Brushka.Windows.Agent.Reset;

internal sealed record ElevatedStarted;

internal sealed record ElevationDeclinedError;

internal sealed record ElevationFailedError;

internal union ElevateResult(ElevatedStarted, ElevationDeclinedError, ElevationFailedError);

internal interface IElevation
{
    // Starts this program as administrator. Blocks until the UAC dialog was answered.
    ElevateResult Start(string argument);
}
