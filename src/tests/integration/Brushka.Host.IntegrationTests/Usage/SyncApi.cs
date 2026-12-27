using System.Net;
using System.Text;
using System.Text.Json.Nodes;
using Brushka.Devices.Domain.Accounts;
using Brushka.Host.IntegrationTests.Devices;
using Brushka.Host.IntegrationTests.Families;
using Brushka.Host.IntegrationTests.Identity;
using Brushka.Host.IntegrationTests.Policies;
using Brushka.Shared.Contracts.Sync;

namespace Brushka.Host.IntegrationTests.Usage;

internal static class SyncApi
{
    public const string Path = "/api/v1/devices/me/sync";
    public const string Sid = "S-1-5-21-1-2-3-1001";

    // Whole seconds, so that the time read back from PostgreSQL is equal.
    public static DateTimeOffset MappedSince { get; } = new(DateTime.UtcNow.Date.AddDays(-1), TimeSpan.Zero);

    // A PC of the child's family with one account that is mapped to the child since MappedSince.
    public static async Task<SyncPc> CreatePc(TokenTestHost host, PolicyChild child, string sid = Sid)
    {
        var (deviceId, familyId, token) = await RegisteredDevices.Register(host, child.FamilyId);
        var account = DeviceAccount.Create(familyId, deviceId, new AccountReport(sid, "Masha", false));
        account.MapTo(child.ChildId, MappedSince);
        await StoredAccounts.Save(host.Factory.Services, account);
        return new SyncPc(child, account, token);
    }

    public static JsonObject Interval(
        string sid = Sid,
        DateTimeOffset? startedAt = null,
        long duration = 60_000,
        Guid? id = null
    ) =>
        new()
        {
            ["id"] = id ?? Guid.NewGuid(),
            ["sid"] = sid,
            ["startedAt"] = startedAt ?? DateTimeOffset.UtcNow.AddMinutes(-10),
            ["durationMilliseconds"] = duration,
        };

    public static HttpRequestMessage Request(params JsonNode?[] intervals) =>
        Request(new JsonObject { ["intervals"] = new JsonArray(intervals) }.ToJsonString());

    public static HttpRequestMessage Request(string body) =>
        new(HttpMethod.Post, Path) { Content = new StringContent(body, Encoding.UTF8, "application/json") };

    public static async Task<SyncResponse> Sync(TokenTestHost host, string token, params JsonNode?[] intervals)
    {
        using var response = await host.Send(Request(intervals), token);
        response.StatusCode.ShouldBe(HttpStatusCode.OK);
        return await FamilyApi.Read<SyncResponse>(response);
    }
}

internal sealed record SyncPc(PolicyChild Child, DeviceAccount Account, string Token);
