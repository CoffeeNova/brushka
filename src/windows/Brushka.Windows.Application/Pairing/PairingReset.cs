using System.Diagnostics;
using Brushka.Windows.Application.Accounting;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Application.Pairing.DeleteFamilyData;
using Brushka.Windows.Application.Time;
using Brushka.Windows.Contracts.Pairing;
using Mediator;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Brushka.Windows.Application.Pairing;

internal sealed class PairingReset : IPairingReset
{
    private readonly IServiceScopeFactory _scopes;
    private readonly ILocalDatabaseGuard _database;
    private readonly IAccountingGate _gate;
    private readonly IServiceClock _clock;
    private readonly IPairingState _pairing;
    private readonly ILogger<PairingReset> _logger;

    public PairingReset(
        IServiceScopeFactory scopes,
        ILocalDatabaseGuard database,
        IAccountingGate gate,
        IServiceClock clock,
        IPairingState pairing,
        ILogger<PairingReset> logger
    )
    {
        _scopes = scopes;
        _database = database;
        _gate = gate;
        _clock = clock;
        _pairing = pairing;
        _logger = logger;
    }

    // The gate is held until the new status is reported: no operation in between may write data of the old family.
    public async Task<ResetPairingResult> Reset(CancellationToken cancellationToken)
    {
        using var entry = await _gate.Enter(cancellationToken);
        return await _database.Run(DeleteFamilyData, cancellationToken) switch
        {
            ChangesSaved => Finish(),
            LocalDatabaseError error => Fail(error),
            null => throw new UnreachableException(),
        };
    }

    private async Task<int> DeleteFamilyData(CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var sender = scope.ServiceProvider.GetRequiredService<ISender>();
        return await sender.Send(new DeleteFamilyDataCommand(), cancellationToken);
    }

    private PairingWasReset Finish()
    {
        _clock.ForgetTimeZone();
        _pairing.Report(new PairingPreparing());
        _logger.LogInformation("The pairing of this PC was reset.");
        return new PairingWasReset();
    }

    private LocalDatabaseError Fail(LocalDatabaseError error)
    {
        _logger.LogWarning(
            "Resetting the pairing of this PC failed with SQLite error {SqliteErrorCode}. Nothing was changed.",
            error.SqliteErrorCode
        );
        return error;
    }
}
