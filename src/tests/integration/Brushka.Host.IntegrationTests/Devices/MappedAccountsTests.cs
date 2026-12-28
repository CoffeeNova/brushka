using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Devices.Domain.Accounts;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Migrations;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Host.IntegrationTests.Devices;

public sealed class MappedAccountsTests
{
    private static readonly DateTimeOffset _mappedSince = new(2027, 1, 4, 12, 0, 0, TimeSpan.Zero);
    private BrushkaFactory? _factory;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        var database = await MigratedDatabase.Create();
        _factory = new BrushkaFactory(database.ConnectionString);
    }

    [OneTimeTearDown]
    public async Task TearDown()
    {
        if (_factory is not null)
            await _factory.DisposeAsync();
    }

    [Test]
    public async Task Find_ReturnsStoredMapping_WhenAccountIsMapped()
    {
        // Arrange
        var childId = Guid.NewGuid();
        var account = await SaveMapped(childId);

        // Act
        var result = await Find(account.FamilyId, account.DeviceId);

        // Assert
        var model = result.Value.ShouldBeOfType<MappedAccountsModel>();
        model.FamilyId.ShouldBe(account.FamilyId);
        model.Accounts.ShouldBe([new MappedAccount(account.Id, account.Sid, childId, _mappedSince)]);
    }

    [Test]
    public async Task Find_ReturnsNotFound_WhenDeviceIsOfOtherFamily()
    {
        // Arrange
        var account = await SaveMapped(Guid.NewGuid());

        // Act
        var result = await Find(Guid.NewGuid(), account.DeviceId);

        // Assert
        result.Value.ShouldBeOfType<NotFoundError>();
    }

    [Test]
    public async Task ListOfChild_ReturnsStoredMapping_WhenAccountIsMapped()
    {
        // Arrange
        var childId = Guid.NewGuid();
        var account = await SaveMapped(childId);

        // Act
        var result = await ListOfChild(account.FamilyId, account.FamilyId, childId);

        // Assert
        result.ShouldBe([new ChildAccount(account.Id, account.DeviceId, _mappedSince)]);
    }

    [Test]
    public async Task ListOfChild_ReturnsNothing_WhenChildIsOfOtherFamily()
    {
        // Arrange
        var childId = Guid.NewGuid();
        var account = await SaveMapped(childId);

        // Act
        var result = await ListOfChild(Guid.NewGuid(), account.FamilyId, childId);

        // Assert
        result.ShouldBeEmpty();
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private IServiceProvider Services => _factory.ShouldNotBeNull().Services;

    private async Task<DeviceAccount> SaveMapped(Guid childId)
    {
        var device = await RegisteredDevices.CreateAndSave(Services, Guid.NewGuid());
        var account = StoredAccounts.Create(device, "S-1-5-21-1-2-3-1001");
        account.MapTo(childId, _mappedSince);
        await StoredAccounts.Save(Services, account);
        return account;
    }

    private async Task<MappedAccountsResult> Find(Guid familyId, Guid deviceId)
    {
        await using var scope = FamilyScopes.CreateForParent(Services, familyId);
        var accounts = scope.ServiceProvider.GetRequiredService<IMappedAccounts>();
        return await accounts.Find(deviceId, Cancellation);
    }

    private async Task<IReadOnlyList<ChildAccount>> ListOfChild(Guid callerFamilyId, Guid familyId, Guid childId)
    {
        await using var scope = FamilyScopes.CreateForParent(Services, callerFamilyId);
        var accounts = scope.ServiceProvider.GetRequiredService<IMappedAccounts>();
        return await accounts.ListOfChild(familyId, childId, Cancellation);
    }
}
