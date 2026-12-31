using System.Text.Json.Serialization.Metadata;

namespace Brushka.Web.Panel.Api;

internal interface IApiClient
{
    Task<ApiResponse<NoContent>> Send(ApiRequest request, CancellationToken cancellationToken);

    Task<ApiResponse<T>> Send<T>(ApiRequest request, JsonTypeInfo<T> responseType, CancellationToken cancellationToken);
}
