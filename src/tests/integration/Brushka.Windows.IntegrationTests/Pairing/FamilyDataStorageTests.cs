using System.Text;
using Brushka.Windows.Application.Credentials;
using Brushka.Windows.Application.Data;
using Brushka.Windows.Application.Pairing;
using Brushka.Windows.Application.Pairing.DeleteFamilyData;
using Brushka.Windows.Domain.Accounting;
using Brushka.Windows.Domain.Credentials;
using Brushka.Windows.Domain.Time;
using Brushka.Windows.Infrastructure.Data;
using Brushka.Windows.IntegrationTests.Hosting;
using Brushka.Windows.IntegrationTests.Support;
using Brushka.Windows.Service.Bootstrap;
using Mediator;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace Brushka.Windows.IntegrationTests.Pairing;

public sealed class FamilyDataStorageTests
{
    private static readonly DateTimeOffset _now = new(2027, 1, 3, 10, 0, 0, TimeSpan.Zero);

    private ServiceHostFolders _folders = null!;
    private LocalDatabase _database = null!;
    private IHost _host = null!;

    [SetUp]
    public async Task SetUp()
    {
        _folders = new ServiceHostFolders();
        _database = await LocalDatabase.Migrate(_folders.Paths.DataRoot, Token);
        _host = ServiceHostFactory.CreateBuilder([], _folders.Paths).Build();
    }

    [TearDown]
    public async Task TearDown()
    {
        _host.Dispose();
        await _database.DisposeAsync();
        _folders.Dispose();
    }

    [Test]
    public async Task DeleteFamilyData_EmptiesEveryTable_WhenDatabaseHasFamilyData()
    {
        // Arrange
        Type[] kept = [typeof(ClockState)];
        await StoreFamilyData();
        var tables = await Tables();
        await AssertFilled(tables);

        // Act
        await DeleteFamilyData();

        // Assert
        await AssertEmptied(tables.Where(entry => !kept.Contains(entry.Type)));
    }

    [Test]
    public async Task Remove_ClearsTimeZoneAndKeepsLastKnownTime_WhenClockStateExists()
    {
        // Arrange
        await _database.StoreClockState(_now, "Europe/Berlin", Token);

        // Act
        await Commit(services => services.GetRequiredService<IFamilyDataRemoval>().Remove(Token));

        // Assert
        var state = await _database.ClockState(Token);
        state.TimeZoneId.ShouldBeNull();
        state.LastKnownAt.ShouldBe(_now);
    }

    [Test]
    public async Task Remove_KeepsNewCredential_WhenItIsSavedInSameOperation()
    {
        // Arrange
        var key = Encoding.UTF8.GetBytes("new private key");
        await StoreFamilyData();

        // Act
        await Commit(async services =>
        {
            await services.GetRequiredService<IFamilyDataRemoval>().Remove(Token);
            await services.GetRequiredService<IDeviceCredentials>().Save(new DeviceCredential(key), Token);
        });

        // Assert
        await using var scope = _host.Services.CreateAsyncScope();
        var loaded = await scope.ServiceProvider.GetRequiredService<IDeviceCredentials>().Load(Token);
        loaded.Value.ShouldBeOfType<DeviceCredential>().PrivateKeyPkcs8.ShouldBe(key);
        await AssertRows(credentials: 1, accounts: 0, intervals: 0);
    }

    [Test]
    public async Task Reset_LeavesEverything_WhenSavingFails()
    {
        // Arrange
        await StoreFamilyData();
        await _database.Execute(
            "CREATE TRIGGER refuse_delete BEFORE DELETE ON usage_intervals BEGIN SELECT RAISE(ABORT, 'refused'); END",
            Token
        );

        // Act
        var result = await _host.Services.GetRequiredService<IPairingReset>().Reset(Token);

        // Assert
        result.Value.ShouldBe(new LocalDatabaseError(19));
        await AssertRows(credentials: 1, accounts: 1, intervals: 2);
        var state = await _database.ClockState(Token);
        state.TimeZoneId.ShouldNotBeNull();
    }

    private static CancellationToken Token => TestContext.CurrentContext.CancellationToken;

    // The credential cannot be decrypted, as after a move of the disk to another PC.
    private async Task StoreFamilyData()
    {
        var closed = new UsageInterval(TestSids.SidA, _now, TimeSpan.FromSeconds(5));
        closed.Close();
        await _database.Store(
            [
                new StoredDeviceCredential([1, 2, 3], _now),
                new ControlledAccount(TestSids.SidA),
                closed,
                new UsageInterval(TestSids.SidA, _now.AddMinutes(1), TimeSpan.FromSeconds(5)),
            ],
            Token
        );
        await _database.StoreClockState(_now, "Europe/Berlin", Token);
    }

    private async Task DeleteFamilyData()
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<ISender>().Send(new DeleteFamilyDataCommand(), Token);
    }

    private async Task AssertFilled(IEnumerable<(Type Type, string Table)> tables)
    {
        foreach (var (_, table) in tables)
        {
            var filled = await Count(table);
            filled.ShouldBePositive($"Fill the table {table} in this test.");
        }
    }

    private async Task AssertEmptied(IEnumerable<(Type Type, string Table)> tables)
    {
        foreach (var (_, table) in tables)
        {
            var left = await Count(table);
            left.ShouldBe(0, $"The table {table} has rows: empty it in the reset or keep it in the test.");
        }
    }

    private async Task Commit(Func<IServiceProvider, Task> operation)
    {
        await using var scope = _host.Services.CreateAsyncScope();
        await operation(scope.ServiceProvider);
        await scope.ServiceProvider.GetRequiredService<IUnitOfWork>().SaveChanges(Token);
    }

    private async Task<IReadOnlyList<(Type Type, string Table)>> Tables()
    {
        await using var scope = _database.CreateScope();
        var model = scope.ServiceProvider.GetRequiredService<LocalDbContext>().Model;
        return [.. model.GetEntityTypes().Select(type => (type.ClrType, type.GetTableName()!))];
    }

    private Task<long> Count(string table) => _database.Scalar($"SELECT COUNT(*) FROM {table}", Token);

    private async Task AssertRows(int credentials, int accounts, int intervals)
    {
        long[] rows =
        [
            await Count("device_credentials"),
            await Count("controlled_accounts"),
            await Count("usage_intervals"),
        ];
        rows.ShouldBe([credentials, accounts, intervals]);
    }
}
