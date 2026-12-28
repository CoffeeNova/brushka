using System.Net;
using System.Text.Json.Nodes;
using Brushka.Devices.Domain.Accounts;
using Brushka.Host.IntegrationTests.Devices;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Identity;
using Brushka.Host.IntegrationTests.Identity.Devices;
using Brushka.Policies.Domain.Limits;

namespace Brushka.Host.IntegrationTests.Policies;

public sealed class UnlinkedDeviceTests
{
    private const string Sid = "S-1-5-21-1-2-3-1001";

    private DeviceTokenTestHost _host = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _host = await DeviceTokenTestHost.Create();
        _host.Issuer.EmailVerified = true;
    }

    [OneTimeTearDown]
    public async Task TearDown() => await _host.DisposeAsync();

    [Test]
    public async Task PutAccountMapping_ResetsDeviceLimit_WhenAccountIsUnmappedAndMappedAgain()
    {
        // Arrange
        var (owner, familyId, childId) = await CreateChild();
        var device = await RegisteredDevices.Register(_host, familyId);
        var account = await ReportAndMap(owner, familyId, childId, device.DeviceId, device.Token);
        await PolicyApi.Save(_host, owner, childId, PolicyApi.Body(120, (device.DeviceId, 60)));
        await AccountApi.Map(_host, owner, account, childId: null);

        // Act
        await AccountApi.Map(_host, owner, account, childId);

        // Assert
        var policy = await ReadPolicy(owner, childId);
        var expected = PolicyApi.Body(120, (device.DeviceId, null));
        JsonNode.DeepEquals(policy, expected).ShouldBeTrue(policy.ToJsonString());
        var versions = await StoredPolicies.Versions(_host.Factory.Services, familyId, childId);
        versions[^1].Reason.ShouldBe(PolicyChangeReason.DeviceUnlinked);
        versions[^1].ChangedBy.ShouldBeNull();
    }

    [Test]
    public async Task PutAccounts_KeepsLimit_WhenMappedAccountDisappearsFromReport()
    {
        // Arrange
        var (owner, familyId, childId) = await CreateChild();
        var device = await RegisteredDevices.Register(_host, familyId);
        await ReportAndMap(owner, familyId, childId, device.DeviceId, device.Token);
        await PolicyApi.Save(_host, owner, childId, PolicyApi.Body(120, (device.DeviceId, 60)));

        // Act
        using var response = await AccountApi.Report(_host, device.Token, AccountApi.Account("S-1-5-21-1-2-3-1002"));

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var policy = await ReadPolicy(owner, childId);
        var expected = PolicyApi.Body(120, (device.DeviceId, 60));
        JsonNode.DeepEquals(policy, expected).ShouldBeTrue(policy.ToJsonString());
    }

    private Task<PolicyChild> CreateChild() => PolicyApi.CreateChild(_host);

    private async Task<DeviceAccount> ReportAndMap(
        TestParent owner,
        Guid familyId,
        Guid childId,
        Guid deviceId,
        string token
    )
    {
        using var report = await AccountApi.Report(_host, token, AccountApi.Account(Sid));
        report.StatusCode.ShouldBe(HttpStatusCode.NoContent);
        var accounts = await StoredAccounts.List(_host.Factory.Services, familyId, deviceId);
        var account = accounts.ShouldHaveSingleItem();
        await AccountApi.Map(_host, owner, account, childId);
        return account;
    }

    private async Task<JsonObject> ReadPolicy(TestParent owner, Guid childId)
    {
        using var response = await _host.Send(PolicyApi.Get(childId), owner.Token);
        return await FamilyApi.Read<JsonObject>(response);
    }
}
