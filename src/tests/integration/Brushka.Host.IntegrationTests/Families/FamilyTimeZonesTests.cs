using Brushka.Families.Contracts.Families;
using Brushka.Host.IntegrationTests.Identity.Parents;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Host.IntegrationTests.Families;

public sealed class FamilyTimeZonesTests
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
    public async Task Find_ReturnsTimeZone_WhenFamilyIsInScope()
    {
        // Arrange
        var (_, familyId) = await FamilyApi.CreateFamily(_host);

        // Act
        var timeZone = await Find(familyId, callerFamilyId: familyId);

        // Assert
        timeZone.ShouldBe("Europe/Berlin");
    }

    [Test]
    public async Task Find_ReturnsNull_WhenFamilyIsOutOfScope()
    {
        // Arrange
        var (_, familyId) = await FamilyApi.CreateFamily(_host);

        // Act
        var timeZone = await Find(familyId, callerFamilyId: Guid.NewGuid());

        // Assert
        timeZone.ShouldBeNull();
    }

    private async Task<string?> Find(Guid familyId, Guid callerFamilyId)
    {
        await using var scope = FamilyScopes.CreateForParent(_host.Factory.Services, callerFamilyId);
        var timeZones = scope.ServiceProvider.GetRequiredService<IFamilyTimeZones>();
        return await timeZones.Find(familyId, TestContext.CurrentContext.CancellationToken);
    }
}
