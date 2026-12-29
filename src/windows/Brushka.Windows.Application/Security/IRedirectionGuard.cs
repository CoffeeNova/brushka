namespace Brushka.Windows.Application.Security;

public sealed record RedirectionGuardEnabled;

public sealed record RedirectionGuardUnavailableError(int Win32Error);

public union RedirectionGuardResult(RedirectionGuardEnabled, RedirectionGuardUnavailableError);

public interface IRedirectionGuard
{
    /// <summary>
    /// Stops this process from following junctions made by non-administrators, for the rest of its life.
    /// </summary>
    RedirectionGuardResult Enable();
}
