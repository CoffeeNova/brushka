using System.Net;
using Brushka.Server.E2ETests.Api;
using Brushka.Server.E2ETests.Api.Models;
using static Brushka.Server.E2ETests.Scenarios.DeviceAccountSteps;
using static Brushka.Server.E2ETests.Scenarios.PolicySteps;

namespace Brushka.Server.E2ETests.Scenarios;

public sealed class PolicyTests : TwoFamiliesApiTest
{
    [Test]
    public async Task SRV_POL_01_GetPolicy_ReturnsUnlimited_WhenNothingIsStored()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var childId = await NewChild(cancellationToken);

        // Act
        var reply = await Get(Owner.Parent, ApiPaths.Policy(childId), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        reply.ETag.ShouldNotBeNull().ShouldStartWith("\"");
        var policy = reply.Read<ChildPolicyResponse>();
        policy.Shared.Values.ShouldAllBe(minutes => minutes == null);
        policy.Shared.Count.ShouldBe(7);
        policy.Devices.ShouldBeEmpty();
    }

    [Test]
    public async Task SRV_POL_01_PutPolicy_StoresLimits_WhenTagIsCurrent()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var childId = await NewChild(cancellationToken);
        var tag = await ReadTag(Owner.Parent, childId, cancellationToken);

        // Act
        var reply = await Save(Owner.Parent, childId, tag, Body(120), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.OK);
        var read = await Get(Owner.Parent, ApiPaths.Policy(childId), cancellationToken);
        read.ETag.ShouldBe(reply.ETag);
        read.ETag.ShouldNotBe(tag);
        read.Read<ChildPolicyResponse>().Shared[Monday].ShouldBe(120);
    }

    [Test]
    public async Task SRV_POL_02_PutPolicy_ReturnsPreconditionFailed_WhenTagIsStale()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var childId = await NewChild(cancellationToken);
        var stale = await ReadTag(Owner.Parent, childId, cancellationToken);
        var first = await Save(Owner.Parent, childId, stale, Body(120), cancellationToken);
        first.Require(HttpStatusCode.OK, "Saving a policy");

        // Act
        var reply = await Save(Owner.Parent, childId, stale, Body(90), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.PreconditionFailed);
        var read = await Get(Owner.Parent, ApiPaths.Policy(childId), cancellationToken);
        read.Read<ChildPolicyResponse>().Shared[Monday].ShouldBe(120);
    }

    [Test]
    public async Task SRV_POL_03_PutAccount_ResetsDeviceLimit_WhenAccountIsUnmappedAndMappedAgain()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var childId = await NewChild(cancellationToken);
        var paired = await Pair(Owner, "Laptop", cancellationToken);
        var accountId = await ReportOne(Owner, paired, "S-1-5-21-1-2-3-1001", cancellationToken);
        await MapRequired(Owner, paired, accountId, childId, cancellationToken);
        await LimitDevice(childId, paired.DeviceId, cancellationToken);
        await MapRequired(Owner, paired, accountId, null, cancellationToken);

        // Act
        var reply = await Map(Owner, paired, accountId, childId, cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.NoContent);
        var read = await Get(Owner.Parent, ApiPaths.Policy(childId), cancellationToken);
        var device = read.Read<ChildPolicyResponse>().Devices.Single();
        device.Limits.Values.ShouldAllBe(minutes => minutes == null);
    }

    [Test]
    public async Task SRV_POL_04_GetPolicy_ReturnsNotFound_WhenParentIsOfOtherFamily()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var childId = await NewChild(cancellationToken);

        // Act
        var reply = await Get(OtherOwner.Parent, ApiPaths.Policy(childId), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.NotFound);
    }

    [Test]
    public async Task SRV_POL_04_PutPolicy_ReturnsNotFound_WhenParentIsOfOtherFamily()
    {
        // Arrange
        var cancellationToken = TestContext.CurrentContext.CancellationToken;
        var childId = await NewChild(cancellationToken);
        var tag = await ReadTag(Owner.Parent, childId, cancellationToken);

        // Act
        var reply = await Save(OtherOwner.Parent, childId, tag, Body(10), cancellationToken);

        // Assert
        reply.Status.ShouldBe(HttpStatusCode.NotFound);
    }

    private Task<Guid> NewChild(CancellationToken cancellationToken) =>
        FamilySetup.AddChild(Api, Owner, "Anna", cancellationToken);

    private async Task LimitDevice(Guid childId, Guid deviceId, CancellationToken cancellationToken)
    {
        var tag = await ReadTag(Owner.Parent, childId, cancellationToken);
        var reply = await Save(Owner.Parent, childId, tag, Body(120, (deviceId, 60)), cancellationToken);
        reply.Require(HttpStatusCode.OK, "Saving a device limit");
    }
}
