using System.Net;
using Brushka.Server.E2ETests.Api;
using Brushka.Server.E2ETests.Api.Models;

namespace Brushka.Server.E2ETests.Scenarios;

internal static class SyncSteps
{
    public const string Sid = "S-1-5-21-1-2-3-1001";

    // Takes server time: its clock can differ from ours.
    public static object Interval(DateTimeOffset startedAt) =>
        new
        {
            id = Guid.NewGuid(),
            sid = Sid,
            startedAt,
            durationMilliseconds = 1000,
        };

    public static async Task<ApiReply> Sync(
        PairedPc paired,
        CancellationToken cancellationToken,
        params object[] intervals
    )
    {
        var token = await paired.Pc.AccessToken(cancellationToken);
        return await E2EStack.Api.Post(ApiPaths.CurrentDeviceSync, token, new { intervals }, cancellationToken);
    }

    public static async Task<DateTimeOffset> ReadMappedSince(PairedPc paired, CancellationToken cancellationToken)
    {
        var reply = await Sync(paired, cancellationToken);
        var state = reply.Require(HttpStatusCode.OK, "Reading the state").Read<SyncResponse>();
        return state.Accounts.Single().MappedSince
            ?? throw new InvalidOperationException("The account has no mapping time.");
    }
}
