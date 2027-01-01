namespace Brushka.Windows.Application.Pairing;

public interface IResetListener
{
    Task Run(CancellationToken cancellationToken);
}
