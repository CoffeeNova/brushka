namespace Brushka.Windows.Application.Pairing;

public interface IFamilyDataRemoval
{
    // Not the device credential: a new pairing replaces that row, and a row marked as deleted would stay deleted.
    Task Remove(CancellationToken cancellationToken);
}
