using System.Diagnostics;
using Brushka.Windows.Application.Server;
using Brushka.Windows.Infrastructure.Http;
using Microsoft.Extensions.DependencyInjection;

namespace Brushka.Windows.Infrastructure.Server;

internal sealed class ServerReachability : IServerReachability
{
    private static readonly ApiRequest _healthRequest = new()
    {
        Method = HttpMethod.Get,
        Uri = new Uri("health/live", UriKind.Relative),
        Operation = "server.health.live",
    };

    private readonly IApiClient _serverApi;
    private readonly TimeProvider _time;

    public ServerReachability([FromKeyedServices(ServerHttpClient.Name)] IApiClient serverApi, TimeProvider time)
    {
        _serverApi = serverApi;
        _time = time;
    }

    public async Task<ServerReachabilityResult> Check(CancellationToken cancellationToken)
    {
        var started = _time.GetTimestamp();
        var response = await _serverApi.Send(_healthRequest, cancellationToken);
        return response switch
        {
            ApiReplied { IsSuccess: true } replied => new ServerReachable(
                (int)replied.StatusCode,
                _time.GetElapsedTime(started)
            ),
            ApiReplied replied => new ServerUnreachableError(
                ServerUnreachableReason.UnexpectedStatus,
                (int)replied.StatusCode
            ),
            ApiUnavailableError unavailable => new ServerUnreachableError(Reason(unavailable.Reason), null),
            null => throw new UnreachableException(),
        };
    }

    private static ServerUnreachableReason Reason(ApiUnavailableReason reason) =>
        reason switch
        {
            ApiUnavailableReason.ConnectionFailed => ServerUnreachableReason.ConnectionFailed,
            ApiUnavailableReason.Timeout => ServerUnreachableReason.Timeout,
            _ => throw new ArgumentOutOfRangeException(nameof(reason), reason, null),
        };
}
