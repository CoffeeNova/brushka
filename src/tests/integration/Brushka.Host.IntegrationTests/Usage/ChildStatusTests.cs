using System.Globalization;
using System.Net;
using System.Text.Json.Nodes;
using Brushka.Host.IntegrationTests.Devices;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Identity.Devices;
using Brushka.Host.IntegrationTests.Policies;
using Brushka.Shared.Contracts.Usage;
using Brushka.Shared.Policy.Days;
using Brushka.Usage.Application.Status.GetChildStatus;
using Microsoft.Extensions.Logging;
using Npgsql;

namespace Brushka.Host.IntegrationTests.Usage;

public sealed class ChildStatusTests
{
    private const string OtherSid = "S-1-5-21-1-2-3-1002";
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
    public async Task GetStatus_ReturnsTimeLeft_WhenOnePcWasUsed()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);
        var laptop = await SyncApi.CreatePc(_host, child);
        var desktop = await SyncApi.CreatePc(_host, child, OtherSid);
        var (laptopId, desktopId) = (laptop.Account.DeviceId, desktop.Account.DeviceId);
        await SavePolicy(child, PolicyApi.Body(shared: 120, (laptopId, 60), (desktopId, null)));
        var today = Today();
        await SyncApi.Sync(_host, laptop.Token, SyncApi.Interval(startedAt: today.Start, duration: 90_000));

        // Act
        using var response = await _host.Send(Get(child.ChildId), child.Owner.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await FamilyApi.Read<JsonObject>(response);
        var devices = new[] { Limited(laptopId, 90, 3510, today), Limited(desktopId, 0, 7110, today) };
        var expected = Status(today, 90, devices);
        JsonNode.DeepEquals(body, expected).ShouldBeTrue(body.ToJsonString());
    }

    [Test]
    public async Task GetStatus_ReturnsUnlimited_WhenChildHasNoPolicy()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);
        await PolicyApi.LinkDevice(_host, child);
        var admin = await _host.CreateMemberParent(child.FamilyId);

        // Act
        using var response = await _host.Send(Get(child.ChildId), admin.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        var body = await FamilyApi.Read<JsonObject>(response);
        var device = body["devices"].ShouldBeOfType<JsonArray>().ShouldHaveSingleItem().ShouldBeOfType<JsonObject>();
        device["isUnlimited"].ShouldNotBeNull().GetValue<bool>().ShouldBeTrue();
        device.TryGetPropertyValue("secondsLeft", out var secondsLeft).ShouldBeTrue();
        secondsLeft.ShouldBeNull();
    }

    [Test]
    public async Task GetStatus_CountsNothing_WhenAccountIsMappedToSiblingAndBack()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);
        var pc = await SyncApi.CreatePc(_host, child);
        await SyncApi.Sync(_host, pc.Token, SyncApi.Interval(startedAt: Today().Start));
        var sibling = await FamilyApi.CreateChild(_host, child.Owner, child.FamilyId);
        await Map(pc, sibling.Id);
        await Map(pc, child.ChildId);

        // Act
        using var response = await _host.Send(Get(child.ChildId), child.Owner.Token);

        // Assert
        var status = await FamilyApi.Read<ChildStatusResponse>(response);
        status.UsedSeconds.ShouldBe(0);
        status.Devices.ShouldHaveSingleItem().UsedSeconds.ShouldBe(0);
        var stored = await StoredUsage.Intervals(_host.Factory.Services, child.FamilyId, child.ChildId);
        stored.ShouldHaveSingleItem();
    }

    [Test]
    public async Task GetStatus_ReturnsServerError_WhenTimeZoneIsUnknown()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);
        await SetTimeZone(child.FamilyId, "Mars/Base");
        _host.ClearLogs();

        // Act
        using var response = await _host.Send(Get(child.ChildId), child.Owner.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.InternalServerError);
        response.Content.Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/problem+json");
        var logs = _host.Logs().Where(record => record.Category == typeof(GetChildStatusHandler).FullName);
        var log = logs.ShouldHaveSingleItem();
        log.Level.ShouldBe(LogLevel.Error);
        log.Message.ShouldContain(child.FamilyId.ToString());
    }

    [Test]
    public async Task GetStatus_ReturnsNotFound_WhenParentIsOfOtherFamily()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);

        // Act and Assert
        await _host.AssertNotFoundForOtherFamilyParent(() => Get(child.ChildId));
    }

    [Test]
    public async Task GetStatus_ReturnsUnauthorized_WhenCallerIsDevice()
    {
        // Arrange
        var child = await PolicyApi.CreateChild(_host);
        var device = await RegisteredDevices.Register(_host, child.FamilyId);

        // Act
        using var response = await _host.Send(Get(child.ChildId), device.Token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetStatus_ReturnsUnauthorized_WhenNoToken()
    {
        // Arrange
        using var request = Get(Guid.NewGuid());

        // Act
        using var response = await _host.Client.SendAsync(request, Cancellation);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Unauthorized);
    }

    [Test]
    public async Task GetStatus_ReturnsForbidden_WhenParentHasNoAccount()
    {
        // Arrange
        var token = _host.Issuer.Issue(Guid.NewGuid().ToString());

        // Act
        using var response = await _host.Send(Get(Guid.NewGuid()), token);

        // Assert
        response.StatusCode.ShouldBe(HttpStatusCode.Forbidden);
    }

    private static CancellationToken Cancellation => TestContext.CurrentContext.CancellationToken;

    private static HttpRequestMessage Get(Guid childId) => new(HttpMethod.Get, $"/api/v1/children/{childId}/status");

    // An interval of at most 5 minutes that starts with the day is accepted at any time of the day.
    private static FamilyDay Today() =>
        FamilyCalendar.Day(DateTimeOffset.UtcNow, "Europe/Berlin").Value.ShouldBeOfType<FamilyDay>();

    private static JsonObject Status(FamilyDay today, long usedSeconds, IEnumerable<JsonObject> devices) =>
        new()
        {
            ["localDate"] = today.Date.ToString("yyyy-MM-dd", CultureInfo.InvariantCulture),
            ["usedSeconds"] = usedSeconds,
            ["devices"] = new JsonArray([.. devices.OrderBy(device => device["deviceId"]!.GetValue<Guid>())]),
        };

    private static JsonObject Limited(Guid deviceId, long usedSeconds, long secondsLeft, FamilyDay today) =>
        new()
        {
            ["deviceId"] = deviceId,
            ["usedSeconds"] = usedSeconds,
            ["isUnlimited"] = false,
            ["secondsLeft"] = secondsLeft,
            ["allowedNow"] = true,
            ["nextChangeAt"] = today.End,
        };

    private async Task SavePolicy(PolicyChild child, JsonObject body)
    {
        var tag = await PolicyApi.ReadTag(_host, child.Owner, child.ChildId);
        using var response = await _host.Send(PolicyApi.Put(child.ChildId, tag, body), child.Owner.Token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
    }

    private async Task Map(SyncPc pc, Guid childId)
    {
        using var response = await _host.Send(AccountApi.MapRequest(pc.Account, childId), pc.Child.Owner.Token);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    // The API refuses an unknown time zone, so only a change of the time zone data can lead to this state.
    private async Task SetTimeZone(Guid familyId, string timeZone)
    {
        await using var connection = new NpgsqlConnection(_host.Database.ConnectionString);
        await connection.OpenAsync(Cancellation);
        await using var command = new NpgsqlCommand(
            "UPDATE families.families SET time_zone = @time_zone WHERE id = @id",
            connection
        );
        command.Parameters.AddWithValue("time_zone", timeZone);
        command.Parameters.AddWithValue("id", familyId);
        var updated = await command.ExecuteNonQueryAsync(Cancellation);
        updated.ShouldBe(1);
    }
}
