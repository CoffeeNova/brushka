using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;

namespace Brushka.Web.Panel.Api;

internal sealed class ApiClient : IApiClient
{
    private const string IfMatchHeader = "If-Match";

    private readonly HttpClient _http;
    private readonly ISessionLossListener _sessionLoss;
    private readonly ILogger<ApiClient> _logger;

    public ApiClient(HttpClient http, ISessionLossListener sessionLoss, ILogger<ApiClient> logger)
    {
        _http = http;
        _sessionLoss = sessionLoss;
        _logger = logger;
    }

    public Task<ApiResponse<NoContent>> Send(ApiRequest request, CancellationToken cancellationToken) =>
        Send(request, (_, _) => Task.FromResult<NoContent?>(new NoContent()), cancellationToken);

    public Task<ApiResponse<T>> Send<T>(
        ApiRequest request,
        JsonTypeInfo<T> responseType,
        CancellationToken cancellationToken
    ) => Send(request, (response, token) => Read(response, responseType, request.Operation, token), cancellationToken);

    private async Task<ApiResponse<T>> Send<T>(
        ApiRequest request,
        Func<HttpResponseMessage, CancellationToken, Task<T?>> readContent,
        CancellationToken cancellationToken
    )
    {
        using var message = CreateMessage(request);
        try
        {
            using var response = await _http.SendAsync(message, cancellationToken);
            return response.IsSuccessStatusCode
                ? Accept(await readContent(response, cancellationToken), response)
                : await TranslateFailure<T>(response, request.Operation, cancellationToken);
        }
        catch (HttpRequestException)
        {
            // Nothing is lost: the caller shows that the service is not available.
            return new ServiceUnavailableError();
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            // The caller did not cancel, so the client's time limit passed.
            return new ServiceUnavailableError();
        }
    }

    private static HttpRequestMessage CreateMessage(ApiRequest request)
    {
        var message = new HttpRequestMessage(request.Method, request.Uri);
        if (request.Content is { } content)
            message.Content = JsonContent.Create(content.Value, content.TypeInfo);
        if (request.IfMatch is { } tag)
            message.Headers.TryAddWithoutValidation(IfMatchHeader, tag);
        return message;
    }

    private static ApiResponse<T> Accept<T>(T? content, HttpResponseMessage response) =>
        content is { } value
            ? new ApiReplied<T>(value) { ETag = response.Headers.ETag?.ToString() }
            : new ServiceUnavailableError();

    private async Task<ApiResponse<T>> TranslateFailure<T>(
        HttpResponseMessage response,
        string operation,
        CancellationToken cancellationToken
    )
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _sessionLoss.SessionLost();
            return new SessionLostError();
        }

        // Only a 503 has details for the caller; other failures can hold a proxy's page.
        if (response.StatusCode is >= HttpStatusCode.InternalServerError and not HttpStatusCode.ServiceUnavailable)
            return new ServiceUnavailableError();

        var problem = await ReadProblem(response, operation, cancellationToken);
        return response.StatusCode == HttpStatusCode.ServiceUnavailable
            ? new ServiceUnavailableError { Extensions = problem.Extensions }
            : new RequestRefusedError(response.StatusCode, problem.Type) { FieldErrors = problem.FieldErrors };
    }

    private async Task<Problem> ReadProblem(
        HttpResponseMessage response,
        string operation,
        CancellationToken cancellationToken
    )
    {
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        // The API refuses some requests without a body, for example with 404, so there is nothing to report.
        return Problem.From(body.Length == 0 ? default : Parse(body, PanelJsonContext.Default.JsonElement, operation));
    }

    private async Task<T?> Read<T>(
        HttpResponseMessage response,
        JsonTypeInfo<T> type,
        string operation,
        CancellationToken cancellationToken
    )
    {
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        return Parse(body, type, operation);
    }

    // Bytes, not text: a proxy's page can name a character set that .NET does not know.
    private T? Parse<T>(byte[] body, JsonTypeInfo<T> type, string operation)
    {
        try
        {
            return JsonSerializer.Deserialize(body, type);
        }
        catch (JsonException exception)
        {
            // Not an answer of the API, for example the page of a hotel network. The caller reports it as an error.
            LogUnreadableAnswer(operation, exception.Path);
            return default;
        }
    }

    private void LogUnreadableAnswer(string operation, string? field) =>
        _logger.LogWarning("The answer of {Operation} is unreadable at {JsonPath}.", operation, field);
}
