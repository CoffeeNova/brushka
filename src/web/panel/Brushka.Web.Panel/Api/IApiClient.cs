namespace Brushka.Web.Panel.Api;

internal interface IApiClient
{
    Task<ApiAnswer<NoContent>> Send(ApiRequest request, CancellationToken cancellationToken);

    Task<ApiAnswer<T>> Send<T>(ApiRequest request, CancellationToken cancellationToken);
}
