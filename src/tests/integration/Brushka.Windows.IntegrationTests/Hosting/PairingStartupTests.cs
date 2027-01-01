using System.Text;
using Brushka.Windows.Application.Broadcasting;
using Brushka.Windows.Application.Credentials;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Contracts.Pairing;
using Brushka.Windows.Domain.Credentials;
using Brushka.Windows.IntegrationTests.Support;
using Brushka.Windows.Service.Bootstrap;
using Brushka.Windows.Service.Hosting;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;
using Microsoft.Extensions.Time.Testing;

namespace Brushka.Windows.IntegrationTests.Hosting;

[NonParallelizable]
public sealed class PairingStartupTests
{
    private static readonly TimeSpan _retry = TimeSpan.FromSeconds(30);

    private ServiceHostFolders _folders = null!;
    private LocalDatabase _database = null!;
    private IHost _host = null!;
    private FakeTimeProvider _time = null!;
    private FakeLogger<PairingStartup> _logger = null!;
    private PairingState _pairing = null!;
    private PairingStartup _startup = null!;

    [SetUp]
    public async Task SetUp()
    {
        _folders = new ServiceHostFolders();
        _database = await LocalDatabase.Migrate(_folders.Paths.DataRoot, Token);
        _host = ServiceHostFactory.CreateBuilder([], _folders.Paths).Build();
        _time = new FakeTimeProvider();
        _logger = new FakeLogger<PairingStartup>();
        _pairing = new PairingState(new LatestValueBroadcaster<PairingStatus>());
        _startup = Create(_host.Services.GetRequiredService<ILocalDatabaseGuard>());
    }

    [TearDown]
    public async Task TearDown()
    {
        await _startup.StopAsync(CancellationToken.None);
        _startup.Dispose();
        _host.Dispose();
        await _database.DisposeAsync();
        _folders.Dispose();
    }

    [Test]
    public async Task StartAsync_ReportsConnectedWithoutName_WhenCredentialIsStored()
    {
        // Arrange
        await StoreCredential();

        // Act
        await _startup.StartAsync(Token);

        // Assert
        _pairing.Current.ShouldBe(new PairingConnected(null));
    }

    [Test]
    public async Task StartAsync_ReportsNothing_WhenNoCredentialIsStored()
    {
        // Act
        await _startup.StartAsync(Token);

        // Assert
        _pairing.Current.ShouldBeNull();
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Test]
    public async Task StartAsync_ReportsNothing_WhenCredentialCannotBeDecrypted()
    {
        // Arrange
        await _database.Store([new StoredDeviceCredential([1, 2, 3], DateTimeOffset.UnixEpoch)], Token);

        // Act
        await _startup.StartAsync(Token);

        // Assert
        _pairing.Current.ShouldBeNull();
    }

    [Test]
    public async Task StartAsync_WarnsAndReportsNothing_WhenDatabaseFails()
    {
        // Arrange
        await StoreCredential();
        await BreakDatabase();

        // Act
        await _startup.StartAsync(Token);

        // Assert
        _pairing.Current.ShouldBeNull();
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldContain("SQLite error 1.");
        record.Message.ShouldNotContain("device_credentials");
        record.Exception.ShouldBeNull();
    }

    [Test]
    public async Task ExecuteAsync_ReportsConnected_WhenDatabaseWorksAgain()
    {
        // Arrange
        await StoreCredential();
        await BreakDatabase();
        await _startup.StartAsync(Token);
        await RepairDatabase();

        // Act
        _time.Advance(_retry);
        await WaitForEnd();

        // Assert
        _pairing.Current.ShouldBe(new PairingConnected(null));
    }

    [Test]
    public async Task ExecuteAsync_WarnsOnce_WhenDatabaseKeepsFailing()
    {
        // Arrange
        using var reads = new SemaphoreSlim(0);
        using var startup = Create(FailingGuard(reads));
        await startup.StartAsync(Token);
        await WaitForRead(reads);

        // Act
        _time.Advance(_retry);
        await WaitForRead(reads);
        _time.Advance(_retry);
        await WaitForRead(reads);
        await startup.StopAsync(Token);

        // Assert
        _logger.Collector.GetSnapshot().ShouldHaveSingleItem().Level.ShouldBe(LogLevel.Warning);
    }

    [Test]
    public async Task ExecuteAsync_ChangesNothing_WhenStatusWasReportedMeanwhile()
    {
        // Arrange
        await StoreCredential();
        await BreakDatabase();
        await _startup.StartAsync(Token);
        await RepairDatabase();
        _pairing.Report(new PairingPreparing());

        // Act
        _time.Advance(_retry);
        await WaitForEnd();

        // Assert
        _pairing.Current.ShouldBe(new PairingPreparing());
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    private static ILocalDatabaseGuard FailingGuard(SemaphoreSlim reads)
    {
        var guard = Substitute.For<ILocalDatabaseGuard>();
        guard
            .Run(Arg.Any<Func<CancellationToken, Task<int>>>(), Arg.Any<CancellationToken>())
            .Returns(_ =>
            {
                reads.Release();
                return new LocalDatabaseError(13);
            });
        return guard;
    }

    private static async Task WaitForRead(SemaphoreSlim reads)
    {
        var read = await reads.WaitAsync(TimeSpan.FromSeconds(5), Token);
        read.ShouldBeTrue();
    }

    private PairingStartup Create(ILocalDatabaseGuard guard) =>
        new(_host.Services.GetRequiredService<IServiceScopeFactory>(), guard, _pairing, _time, _logger);

    private async Task StoreCredential()
    {
        await using var scope = _host.Services.CreateAsyncScope();
        var credential = new DeviceCredential(Encoding.UTF8.GetBytes("private key"));
        await scope.ServiceProvider.GetRequiredService<IDeviceCredentials>().Save(credential, Token);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChanges(Token);
    }

    private Task BreakDatabase() => _database.Execute("ALTER TABLE device_credentials RENAME TO moved", Token);

    private Task RepairDatabase() => _database.Execute("ALTER TABLE moved RENAME TO device_credentials", Token);

    private Task WaitForEnd() => _startup.ExecuteTask!.WaitAsync(TimeSpan.FromSeconds(5), Token);
}
