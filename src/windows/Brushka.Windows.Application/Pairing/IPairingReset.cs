using Brushka.Windows.Application.Data;

namespace Brushka.Windows.Application.Pairing;

public sealed record PairingWasReset;

public union ResetPairingResult(PairingWasReset, LocalDatabaseError);

public interface IPairingReset
{
    Task<ResetPairingResult> Reset(CancellationToken cancellationToken);
}
