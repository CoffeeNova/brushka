using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Brushka.Host.IntegrationTests.Devices;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Identity.Devices;
using Brushka.Host.IntegrationTests.Policies;

namespace Brushka.Host.IntegrationTests.Usage;

public sealed class SyncRefusalTests
{
    private const string UnmappedSid = "S-1-5-21-1-2-3-1002";
    private const string LongestSid = "S-1-5-21-4294967295-4294967295-4294967295-4294967295";
    private const int BodyLimit = 131072;
    private DeviceTokenTestHost _host = null!;

    [OneTimeSetUp]
    public async Task SetUp()
    {
        _host = await DeviceTokenTestHost.Create();
        _host.Issuer.EmailVerified = true;
    }

    [OneTimeTearDown]
    public async Task TearDown() => await _host.DisposeAsync();

    [TestCaseSource(nameof(InvalidBodies))]
    public async Task PostSync_ReturnsBadRequest_WhenBodyIsInvalid(string body)
    {
        // Arrange
        var pc = await CreatePc();

        // Act
        using var response = await _host.Send(SyncApi.Request(body), pc.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.BadRequest);
        var text = await response.Content.ReadAsStringAsync(Cancellation);
        text.ShouldNotContain("S-1-");
        var stored = await StoredUsage.Intervals(_host.Factory.Services, pc.Child.FamilyId, pc.Child.ChildId);
        stored.ShouldBeEmpty();
    }

    [Test]
    public async Task PostSync_ReturnsNotFound_WhenDeviceRowIsMissing()
    {
        // Act and Assert
        await _host.AssertNotFoundForOtherFamilyDevice(() => SyncApi.Request(SyncApi.Interval()));
    }

    [Test]
    public async Task PostSync_ReturnsUnauthorized_WhenCallerIsParent()
    {
        // Arrange
        var parent = await _host.CreateParent();

        // Act
        using var response = await _host.Send(SyncApi.Request(SyncApi.Interval()), parent.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task PostSync_ReturnsPayloadTooLarge_WhenBodyExceedsLimit()
    {
        // Arrange
        await using var host = await PairingTestHost.Create();
        var device = await RegisteredDevices.Register(host, Guid.NewGuid());
        var body = """{"intervals":[]}""".PadRight(BodyLimit + 1);

        // Act
        using var response = await host.Send(SyncApi.Request(body), device.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.RequestEntityTooLarge);
    }

    // On Kestrel, because the test server does not apply the body limit.
    [Test]
    public async Task PostSync_AcceptsBatch_WhenItHasMostIntervalsWithLongestSids()
    {
        // Arrange
        await using var host = PairingApi.UseVerifiedParents(await PairingTestHost.Create());
        var child = await PolicyApi.CreateChild(host);
        var device = await RegisteredDevices.Register(host, child.FamilyId);
        var intervals = Enumerable.Range(0, 500).Select(_ => (JsonNode)SyncApi.Interval(LongestSid)).ToArray();

        // Act
        var state = await SyncApi.Sync(host, device.Token, intervals);

        // Assert
        state.RejectedIntervals.Count.ShouldBe(500);
        state.RejectedIntervals.ShouldAllBe(interval => interval.Reason == "notMapped");
    }

    [Test]
    public async Task PostSync_ReturnsTooManyRequests_WhenLimitIsExceeded()
    {
        // Arrange
        var first = await CreatePc();
        var second = await CreatePc();
        for (var index = 0; index < 12; index++)
            await SyncApi.Sync(_host, first.Token);

        // Act
        using var rejected = await _host.Send(SyncApi.Request(), first.Token);
        using var other = await _host.Send(SyncApi.Request(), second.Token);

        // Assert
        PairingTestHost.AssertRateLimit(rejected);
        other.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    [Test]
    public async Task PostSync_LogsNoPersonalData_WhenIntervalsAreStoredAndRejected()
    {
        // Arrange
        var pc = await CreatePc();
        // Half an hour ago, so that no log line about the present has the same minute and second.
        var startedAt = DateTimeOffset.UtcNow.AddMinutes(-30);
        var accepted = SyncApi.Interval(startedAt: startedAt, duration: 654_321);
        var rejected = SyncApi.Interval(UnmappedSid, startedAt, duration: 654_321);
        // In every date format, unlike the whole time.
        var minuteAndSecond = startedAt.ToString(":mm:ss", CultureInfo.InvariantCulture);
        _host.ClearLogs();

        // Act
        var state = await SyncApi.Sync(_host, pc.Token, accepted, rejected);

        // Assert
        state.RejectedIntervals.ShouldHaveSingleItem();
        _host.ShouldNotLogAny([SyncApi.Sid, UnmappedSid, minuteAndSecond, "654321"]);
        var deviceId = pc.Account.DeviceId.ToString();
        _host.LogTexts().ShouldContain(text => text.Contains(deviceId, StringComparison.Ordinal));
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static IEnumerable<TestCaseData<string>> InvalidBodies()
    {
        var incomplete = SyncApi.Interval();
        incomplete.Remove("startedAt");
        var tooMany = Enumerable.Range(0, 501).Select(_ => (JsonNode)SyncApi.Interval());
        yield return new("{}") { TestName = "PostSync_ReturnsBadRequest_WhenIntervalsAreMissing" };
        yield return new(Body(null)) { TestName = "PostSync_ReturnsBadRequest_WhenIntervalIsNull" };
        yield return new(Body(incomplete)) { TestName = "PostSync_ReturnsBadRequest_WhenFieldIsMissing" };
        yield return new(Body([.. tooMany])) { TestName = "PostSync_ReturnsBadRequest_WhenIntervalsAreTooMany" };
    }

    private static string Body(params JsonNode?[]? intervals) =>
        new JsonObject { ["intervals"] = new JsonArray(intervals ?? [null]) }.ToJsonString();

    private async Task<SyncPc> CreatePc() => await SyncApi.CreatePc(_host, await PolicyApi.CreateChild(_host));
}
