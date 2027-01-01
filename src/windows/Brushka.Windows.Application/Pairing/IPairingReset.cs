using Brushka.Windows.Application.Data;

namespace Brushka.Windows.Application.Pairing;

public sealed record PairingWasReset;

public union ResetPairingResult(PairingWasReset, LocalDatabaseError);

public interface IPairingReset
{
    /// <summary>Deletes all family data of this PC and asks for a new pairing. An error changes nothing.</summary>
    Task<ResetPairingResult> Reset(CancellationToken cancellationToken);
}
