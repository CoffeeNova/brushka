namespace Brushka.Web.Panel.Api;

internal interface IApiClient
{
    Task<ApiAnswer<T>> Get<T>(string path, CancellationToken cancellationToken);

    Task<ApiAnswer<T>> Post<T>(string path, CancellationToken cancellationToken);
}
