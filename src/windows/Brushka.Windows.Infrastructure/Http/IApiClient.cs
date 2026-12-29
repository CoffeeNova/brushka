using System.Net;

namespace Brushka.Windows.Infrastructure.Http;

internal interface IApiClient
{
    Task<ApiResponse> Send(ApiRequest request, CancellationToken cancellationToken);
}

internal sealed record ApiReplied(HttpStatusCode StatusCode)
{
    public bool IsSuccess => (int)StatusCode is >= 200 and <= 299;
}

internal enum ApiUnavailableReason
{
    ConnectionFailed,
    Timeout,
}

internal sealed record ApiUnavailableError(ApiUnavailableReason Reason);

internal union ApiResponse(ApiReplied, ApiUnavailableError);
