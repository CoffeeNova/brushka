using System.Net;
using Brushka.Server.E2ETests.Api;
using Brushka.Server.E2ETests.Parents;

namespace Brushka.Server.E2ETests.Scenarios;

internal static class PolicySteps
{
    public const string Monday = "monday";

    public static object Body(int shared, params (Guid DeviceId, int EveryDay)[] devices) =>
        new
        {
            shared = Weekdays(shared),
            devices = devices.Select(device => new { deviceId = device.DeviceId, limits = Weekdays(device.EveryDay) }),
        };

    public static async Task<string> ReadTag(ParentSession parent, Guid childId, CancellationToken cancellationToken)
    {
        var token = await parent.AccessToken(cancellationToken);
        var reply = await E2EStack.Api.Get(ApiPaths.Policy(childId), token, cancellationToken);
        return reply.Require(HttpStatusCode.OK, "Reading a policy").ETag
            ?? throw new InvalidOperationException("The policy has no ETag.");
    }

    public static async Task<ApiReply> Save(
        ParentSession parent,
        Guid childId,
        string tag,
        object body,
        CancellationToken cancellationToken
    )
    {
        var request = new ApiRequest(HttpMethod.Put, ApiPaths.Policy(childId))
        {
            AccessToken = await parent.AccessToken(cancellationToken),
            IfMatch = tag,
            Body = body,
        };
        return await E2EStack.Api.Send(request, cancellationToken);
    }

    private static Dictionary<string, int?> Weekdays(int? everyDay) =>
        new[] { Monday, "tuesday", "wednesday", "thursday", "friday", "saturday", "sunday" }.ToDictionary(
            day => day,
            _ => everyDay
        );
}
