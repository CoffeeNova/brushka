namespace Brushka.Web.Panel.Api;

internal interface IApiClient
{
    Task<ApiResponse<NoContent>> Send(ApiRequest request, CancellationToken cancellationToken);

    Task<ApiResponse<T>> Send<T>(ApiRequest request, CancellationToken cancellationToken);
}
