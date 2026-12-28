using System.Net;
using System.Text.Json;

namespace Brushka.Web.Panel.Api;

internal sealed class ApiClient : IApiClient
{
    private readonly HttpClient _http;
    private readonly ISessionLossListener _sessionLoss;
    private readonly ILogger<ApiClient> _logger;

    public ApiClient(HttpClient http, ISessionLossListener sessionLoss, ILogger<ApiClient> logger)
    {
        _http = http;
        _sessionLoss = sessionLoss;
        _logger = logger;
    }

    public Task<ApiAnswer<T>> Get<T>(string path, CancellationToken cancellationToken) =>
        Send<T>(HttpMethod.Get, path, cancellationToken);

    public Task<ApiAnswer<T>> Post<T>(string path, CancellationToken cancellationToken) =>
        Send<T>(HttpMethod.Post, path, cancellationToken);

    private async Task<ApiAnswer<T>> Send<T>(HttpMethod method, string path, CancellationToken cancellationToken)
    {
        using var request = new HttpRequestMessage(method, new Uri(path, UriKind.Relative));
        try
        {
            using var response = await _http.SendAsync(request, cancellationToken);
            return await Translate<T>(response, path, cancellationToken);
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

    private async Task<ApiAnswer<T>> Translate<T>(
        HttpResponseMessage response,
        string path,
        CancellationToken cancellationToken
    )
    {
        if (response.StatusCode == HttpStatusCode.Unauthorized)
        {
            _sessionLoss.SessionLost();
            return new SessionLostError();
        }

        if (response.StatusCode >= HttpStatusCode.InternalServerError)
            return new ServiceUnavailableError();

        if (!response.IsSuccessStatusCode)
        {
            var problem = await ReadProblem(response, path, cancellationToken);
            return new RequestRefusedError(response.StatusCode, problem?.Type);
        }

        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);
        return Parse<T>(body, path) is { } value ? new ApiContent<T>(value) : new ServiceUnavailableError();
    }

    private async Task<Problem?> ReadProblem(
        HttpResponseMessage response,
        string path,
        CancellationToken cancellationToken
    )
    {
        var body = await response.Content.ReadAsByteArrayAsync(cancellationToken);

        // The API refuses some requests without a body, for example with 404, so there is nothing to report.
        return body.Length == 0 ? null : Parse<Problem>(body, path);
    }

    // Bytes, not text: a proxy's page can name a character set that .NET does not know.
    private T? Parse<T>(byte[] body, string path)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body, JsonSerializerOptions.Web);
        }
        catch (JsonException exception)
        {
            // Not an answer of the API, for example the page of a hotel network. The caller reports it as an error.
            LogUnreadableAnswer(path, exception.Path);
            return default;
        }
    }

    // Neither the body nor the query string: both can hold personal data.
    private void LogUnreadableAnswer(string path, string? field) =>
        _logger.LogWarning("The answer of {RequestPath} is unreadable at {JsonPath}.", path.Split('?', 2)[0], field);

    private sealed record Problem(string? Type);
}
