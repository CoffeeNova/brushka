using System.Net;
using System.Text.Json.Nodes;
using Brushka.Devices.Domain.Accounts;
using Brushka.Host.IntegrationTests.Identity;

namespace Brushka.Host.IntegrationTests.Devices;

internal static class AccountApi
{
    public const string ReportPath = "/api/v1/devices/me/accounts";

    public static string DevicesPath(Guid familyId) => $"/api/v1/families/{familyId}/devices";

    public static string DevicePath(Guid deviceId) => $"/api/v1/devices/{deviceId}";

    public static string AccountsPath(Guid deviceId) => $"{DevicePath(deviceId)}/accounts";

    public static JsonObject Account(string sid, string? name = "Masha", bool isAdmin = false) =>
        new()
        {
            ["sid"] = sid,
            ["displayName"] = name,
            ["isAdmin"] = isAdmin,
        };

    public static Task<HttpResponseMessage> Report(TokenTestHost host, string token, params JsonNode?[] accounts) =>
        host.Send(ReportRequest(accounts), token);

    public static async Task Map(TokenTestHost host, TestParent owner, DeviceAccount account, Guid? childId)
    {
        using var response = await host.Send(MapRequest(account, childId), owner.Token);
        response.StatusCode.ShouldBe(HttpStatusCode.NoContent);
    }

    public static HttpRequestMessage MapRequest(DeviceAccount account, Guid? childId) =>
        new(HttpMethod.Put, $"{AccountsPath(account.DeviceId)}/{account.Id}")
        {
            Content = JsonContent.Create(new { childId }),
        };

    public static HttpRequestMessage ReportRequest(params JsonNode?[] accounts) =>
        new(HttpMethod.Put, ReportPath)
        {
            Content = JsonContent.Create(new JsonObject { ["accounts"] = new JsonArray(accounts) }),
        };
}
