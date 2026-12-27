using Ardalis.Specification;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.Devices.Application;
using Brushka.Devices.Application.Accounts;
using Brushka.Devices.Domain.Accounts;
using Brushka.Devices.Domain.Devices;
using Brushka.Host.IntegrationTests.Families;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace Brushka.Host.IntegrationTests.Devices;

internal static class StoredAccounts
{
    public static DeviceAccount Create(Device device, string sid, string? name = "Masha", bool isAdmin = false) =>
        DeviceAccount.Create(device.FamilyId, device.Id, new AccountReport(sid, name, isAdmin));

    public static async Task Save(IServiceProvider services, params DeviceAccount[] accounts)
    {
        foreach (var family in accounts.GroupBy(account => account.FamilyId))
        {
            await using var scope = FamilyScopes.CreateForParent(services, family.Key);
            var repository = scope.ServiceProvider.GetRequiredService<IRepository<DeviceAccount>>();
            foreach (var account in family)
                repository.Add(account);

            var unitOfWork = scope.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(DevicesModule.Key);
            await unitOfWork.SaveChanges(Cancellation);
        }
    }

    public static async Task<IReadOnlyList<DeviceAccount>> List(IServiceProvider services, Guid familyId, Guid deviceId)
    {
        await using var scope = FamilyScopes.CreateForParent(services, familyId);
        var repository = scope.ServiceProvider.GetRequiredService<IReadRepository<DeviceAccount>>();
        return await repository.List(new EveryAccountOfDevice(deviceId), Cancellation);
    }

    // Turns the account into one that was mapped before the start of a mapping was recorded.
    public static async Task ForgetMappedSince(string connectionString, Guid accountId)
    {
        await using var dataSource = NpgsqlDataSource.Create(connectionString);
        await using var command = dataSource.CreateCommand(
            "UPDATE devices.device_accounts SET mapped_since = NULL WHERE id = @id"
        );
        command.Parameters.AddWithValue("id", accountId);
        var changed = await command.ExecuteNonQueryAsync(Cancellation);
        changed.ShouldBe(1);
    }

    // The returned scope holds the lock of the device's accounts until it is disposed, as a running report does.
    public static async Task<AsyncServiceScope> Lock(IServiceProvider services, Guid familyId, Guid deviceId)
    {
        var scope = FamilyScopes.CreateForParent(services, familyId);
        await scope.ServiceProvider.GetRequiredService<IDeviceAccountsLock>().Acquire(deviceId, Cancellation);
        return scope;
    }

    public static async Task Delete(AsyncServiceScope locked, DeviceAccount account)
    {
        var repository = locked.ServiceProvider.GetRequiredService<IRepository<DeviceAccount>>();
        repository.Remove(account);
        await locked.ServiceProvider.GetRequiredKeyedService<IUnitOfWork>(DevicesModule.Key).SaveChanges(Cancellation);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private sealed class EveryAccountOfDevice : Specification<DeviceAccount>
    {
        public EveryAccountOfDevice(Guid deviceId)
        {
            Query.Where(account => account.DeviceId == deviceId);
        }
    }
}
