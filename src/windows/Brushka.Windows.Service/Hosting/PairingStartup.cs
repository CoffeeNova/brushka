using Brushka.Windows.Application.Credentials;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Contracts.Pairing;

namespace Brushka.Windows.Service.Hosting;

// A stored credential means that the PC is paired. A failed read is not "not paired": nothing may start a pairing
// before a read succeeded.
internal sealed class PairingStartup : BackgroundService
{
    private static readonly TimeSpan _retryInterval = TimeSpan.FromSeconds(30);

    private readonly IServiceScopeFactory _scopes;
    private readonly ILocalDatabaseGuard _database;
    private readonly IPairingState _pairing;
    private readonly ILogger<PairingStartup> _logger;
    private readonly PeriodicTimer _timer;
    private bool _isRead;
    private bool _warned;

    // The timer is created here: ExecuteAsync runs on another thread, after StartAsync has returned.
    public PairingStartup(
        IServiceScopeFactory scopes,
        ILocalDatabaseGuard database,
        IPairingState pairing,
        TimeProvider time,
        ILogger<PairingStartup> logger
    )
    {
        _scopes = scopes;
        _database = database;
        _pairing = pairing;
        _logger = logger;
        _timer = new PeriodicTimer(_retryInterval, time);
    }

    public override async Task StartAsync(CancellationToken cancellationToken)
    {
        await Read(cancellationToken);
        await base.StartAsync(cancellationToken);
    }

    public override void Dispose()
    {
        _timer.Dispose();
        base.Dispose();
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            while (!_isRead && await _timer.WaitForNextTickAsync(stoppingToken))
                await Read(stoppingToken);
        }
        catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
        {
            // Nothing is lost: the next start of the service reads the credential again.
        }
    }

    private async Task Read(CancellationToken cancellationToken)
    {
        var isPaired = false;
        var result = await _database.Run(
            async token =>
            {
                isPaired = await HasCredential(token);
                return 0;
            },
            cancellationToken
        );
        if (result is LocalDatabaseError error)
        {
            Warn(error);
            return;
        }

        _isRead = true;
        if (isPaired)
            _pairing.TryReport(null, new PairingConnected(FamilyName: null));
    }

    private async Task<bool> HasCredential(CancellationToken cancellationToken)
    {
        await using var scope = _scopes.CreateAsyncScope();
        var credentials = scope.ServiceProvider.GetRequiredService<IDeviceCredentials>();
        var result = await credentials.Load(cancellationToken);
        return result is DeviceCredential;
    }

    private void Warn(LocalDatabaseError error)
    {
        if (_warned)
            return;

        _warned = true;
        _logger.LogWarning(
            "Reading whether this PC is paired failed with SQLite error {SqliteErrorCode}. It is tried again.",
            error.SqliteErrorCode
        );
    }
}
