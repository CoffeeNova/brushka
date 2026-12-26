using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Infrastructure.Data;
using Brushka.Devices.Application;
using Brushka.Families.Application;
using Brushka.Identity.Application;
using Brushka.Notifications.Application;
using Brushka.Policies.Application;
using Brushka.Security.Application;
using Brushka.Usage.Application;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Host.IntegrationTests;

public sealed class ModuleRegistrationTests
{
    private static readonly (Type Marker, string Key)[] _modulesWithDbContext =
    [
        (typeof(IdentityModule), IdentityModule.Key),
        (typeof(FamiliesModule), FamiliesModule.Key),
        (typeof(DevicesModule), DevicesModule.Key),
        (typeof(PoliciesModule), PoliciesModule.Key),
        (typeof(UsageModule), UsageModule.Key),
        (typeof(SecurityModule), SecurityModule.Key),
        (typeof(NotificationsModule), NotificationsModule.Key),
    ];

    [TestCaseSource(nameof(_modulesWithDbContext))]
    public async Task ModuleKeys_ResolveUnitOfWork_ForEveryModuleWithDbContext((Type Marker, string Key) module)
    {
        // Arrange
        await using var factory = new BrushkaFactory(PostgresFixture.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();

        // Act
        var unitOfWork = scope.ServiceProvider.GetKeyedService<IUnitOfWork>(module.Key);

        // Assert
        unitOfWork.ShouldNotBeNull();
        module.Marker.Assembly.GetName().Name.ShouldBe(module.Key);
    }

    [Test]
    public async Task ModuleMigrators_CoverEveryModuleWithDbContext_WhenHostIsBuilt()
    {
        // Arrange
        await using var factory = new BrushkaFactory(PostgresFixture.ConnectionString);
        await using var scope = factory.Services.CreateAsyncScope();

        // Act
        var schemas = scope.ServiceProvider.GetServices<IModuleMigrator>().Select(migrator => migrator.Schema).ToList();

        // Assert
        schemas.ShouldBe(
            ["identity", "families", "devices", "policies", "usage", "security", "notifications"],
            ignoreOrder: true
        );
    }
}
