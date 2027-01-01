#if DEBUG
using System.Diagnostics;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Service.Hosting;

// Shows every pairing status without a server. Debug builds only: it must not be in the installed program.
internal sealed class DevelopmentPairing : BackgroundService
{
    private static readonly TimeSpan _step = TimeSpan.FromSeconds(20);

    private readonly IPairingState _pairing;
    private readonly IConfirmationLinks _links;
    private readonly TimeProvider _time;

    public DevelopmentPairing(IPairingState pairing, IConfirmationLinks links, TimeProvider time)
    {
        _pairing = pairing;
        _links = links;
        _time = time;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _pairing.Report(new PairingPreparing());
        try
        {
            while (!stoppingToken.IsCancellationRequested)
                await RunOnce(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Nothing is lost: the service stops.
        }
    }

    private async Task RunOnce(CancellationToken cancellationToken)
    {
        PairingStatus[] untilStopped =
        [
            Code("BCDF-GHJK"),
            Code("LMNP-QRST"),
            new PairingUnavailable(),
            Code("VWXZ-BCDF"),
            new PairingStopped(),
        ];
        PairingStatus[] untilConnected =
        [
            Code("GHJK-LMNP"),
            new PairingConnected(FamilyName: null),
            new PairingConnected("Test family"),
        ];
        if (await ShowAfterPreparing(untilStopped, cancellationToken))
            await ShowAfterPreparing(untilConnected, cancellationToken);
    }

    // False when something else changed the status in between, as a reset does.
    private async Task<bool> ShowAfterPreparing(PairingStatus[] statuses, CancellationToken cancellationToken)
    {
        var current = await WaitForPreparing(cancellationToken);
        foreach (var next in statuses)
        {
            await Task.Delay(_step, _time, cancellationToken);
            if (!_pairing.TryReport(current, next))
                return false;

            current = next;
        }

        return true;
    }

    private async Task<PairingStatus> WaitForPreparing(CancellationToken cancellationToken)
    {
        await foreach (var status in _pairing.Watch(cancellationToken))
        {
            if (status is PairingPreparing)
                return status;
        }

        throw new UnreachableException();
    }

    private PairingCode Code(string userCode) => new(userCode, _links.ForCode(userCode));
}
#endif
