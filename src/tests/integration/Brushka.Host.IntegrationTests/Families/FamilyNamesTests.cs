using Brushka.Families.Contracts.Families;
using Brushka.Host.IntegrationTests.Identity.Parents;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Host.IntegrationTests.Families;

public sealed class FamilyNamesTests
{
    private ParentTokenTestHost _host = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _host = await ParentTokenTestHost.Create();
        _host.Issuer.EmailVerified = true;
    }

    [OneTimeTearDown]
    public async Task TearDown() => await _host.DisposeAsync();

    [Test]
    public async Task Find_ReturnsName_WhenFamilyIsInScope()
    {
        // Arrange
        var (_, familyId) = await FamilyApi.CreateFamily(_host);

        // Act
        var name = await Find(familyId, callerFamilyId: familyId);

        // Assert
        name.ShouldBe("Smith");
    }

    [Test]
    public async Task Find_ReturnsNull_WhenFamilyIsOutOfScope()
    {
        // Arrange
        var (_, familyId) = await FamilyApi.CreateFamily(_host);

        // Act
        var name = await Find(familyId, callerFamilyId: Guid.NewGuid());

        // Assert
        name.ShouldBeNull();
    }

    private async Task<string?> Find(Guid familyId, Guid callerFamilyId)
    {
        await using var scope = FamilyScopes.CreateForParent(_host.Factory.Services, callerFamilyId);
        var names = scope.ServiceProvider.GetRequiredService<IFamilyNames>();
        return await names.Find(familyId, TestContext.CurrentContext.CancellationToken);
    }
}
