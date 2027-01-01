namespace Brushka.Windows.Application.Pairing;

public interface IResetListener
{
    /// <summary>
    /// Serves the pipe for administrators until it is cancelled. Ends after one warning when the pipe cannot be created.
    /// </summary>
    Task Run(CancellationToken cancellationToken);
}
