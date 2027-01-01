namespace Brushka.Windows.Application.Accounting;

/// <summary>Lets one operation at a time change the stored screen time.</summary>
public interface IAccountingGate
{
    /// <summary>Waits for the operation that is running. Dispose the result to let the next one in.</summary>
    Task<IDisposable> Enter(CancellationToken cancellationToken);
}
