using System.Net;
using System.Security.Cryptography;
using System.Text.Json.Nodes;

internal sealed record TestLogin(string UserId, string Email, string Password);

internal static class ZitadelUsers
{
    private const string UsersPath = "/v2/users";

    // The request takes no token: after Ctrl+C its answer still has to arrive, or nothing could delete the user.
    public static async Task<TestLogin> Create(int number, CancellationToken cancellationToken)
    {
        using var http = LocalHttp.Create(
            DevEnvironment.ZitadelUrl,
            await ZitadelTokens.LoginClient(cancellationToken)
        );
        var email = $"dev-test-{RandomNumberGenerator.GetHexString(8, lowercase: true)}@example.com";
        var password = NewPassword();
        using var content = LocalHttp.Json(NewUser(number, email, password));
        cancellationToken.ThrowIfCancellationRequested();
        var reply = await http.Send(HttpMethod.Post, $"{UsersPath}/human", content, CancellationToken.None);
        var userId = reply.Require("Creating the user in Zitadel").Text("userId");
        return new TestLogin(userId, email, password);
    }

    public static async Task Delete(IEnumerable<string> userIds, CancellationToken cancellationToken)
    {
        using var http = LocalHttp.Create(DevEnvironment.ZitadelUrl, await ZitadelTokens.Bootstrap(cancellationToken));
        foreach (var userId in userIds)
        {
            var path = $"{UsersPath}/{Uri.EscapeDataString(userId)}";
            var reply = await http.Send(HttpMethod.Delete, path, null, cancellationToken);
            // Deleted by an earlier run that failed later.
            if (reply.Status != HttpStatusCode.NotFound)
                reply.Require($"Deleting the user {userId} in Zitadel");
        }
    }

    // The fixed part satisfies every password rule that Zitadel can demand.
    private static string NewPassword() => $"Aa1!{RandomNumberGenerator.GetHexString(16, lowercase: true)}";

    private static JsonObject NewUser(int number, string email, string password) =>
        new()
        {
            ["username"] = email,
            ["profile"] = new JsonObject { ["givenName"] = $"Tester{number}", ["familyName"] = "Manual" },
            ["email"] = new JsonObject { ["email"] = email, ["isVerified"] = true },
            ["password"] = new JsonObject { ["password"] = password, ["changeRequired"] = false },
        };
}
