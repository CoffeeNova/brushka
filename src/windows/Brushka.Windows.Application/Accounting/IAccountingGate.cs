namespace Brushka.Windows.Application.Accounting;

public interface IAccountingGate
{
    Task<IDisposable> Enter(CancellationToken cancellationToken);
}
