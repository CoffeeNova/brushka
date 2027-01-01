namespace Brushka.Windows.Application.Pairing;

public interface IFamilyDataRemoval
{
    /// <summary>
    /// Marks all family data except the device credential for deletion and does not save. A new pairing calls it
    /// before <see cref="Credentials.IDeviceCredentials.Save"/> in one operation: that replaces the single row, and a
    /// row already marked as deleted would stay deleted.
    /// </summary>
    Task Remove(CancellationToken cancellationToken);
}
