using Microsoft.Extensions.Http.Logging;

namespace Brushka.Web.Host.Provider;

internal sealed class ProviderHttpLogger : IHttpClientLogger
{
    private const int FirstErrorStatus = 400;

    private readonly ILogger<ProviderHttpLogger> _logger;

    public ProviderHttpLogger(ILogger<ProviderHttpLogger> logger)
    {
        _logger = logger;
    }

    public object? LogRequestStart(HttpRequestMessage request)
    {
        _logger.LogDebug(
            "Outbound {Method} {Operation} to {Host} started.",
            request.Method.Method,
            request.RequestUri?.AbsolutePath,
            request.RequestUri?.Host
        );
        return null;
    }

    public void LogRequestStop(
        object? context,
        HttpRequestMessage request,
        HttpResponseMessage response,
        TimeSpan elapsed
    )
    {
        if ((int)response.StatusCode < FirstErrorStatus)
            LogCompleted(request, response, elapsed);
        else
            LogRejected(request, response, elapsed);
    }

    public void LogRequestFailed(
        object? context,
        HttpRequestMessage request,
        HttpResponseMessage? response,
        Exception exception,
        TimeSpan elapsed
    )
    {
        _logger.LogWarning(
            exception,
            "Outbound {Method} {Operation} to {Host} failed after {ElapsedMilliseconds} ms.",
            request.Method.Method,
            request.RequestUri?.AbsolutePath,
            request.RequestUri?.Host,
            elapsed.TotalMilliseconds
        );
    }

    private void LogCompleted(HttpRequestMessage request, HttpResponseMessage response, TimeSpan elapsed) =>
        _logger.LogInformation(
            "Outbound {Method} {Operation} to {Host} returned {StatusCode} in {ElapsedMilliseconds} ms.",
            request.Method.Method,
            request.RequestUri?.AbsolutePath,
            request.RequestUri?.Host,
            (int)response.StatusCode,
            elapsed.TotalMilliseconds
        );

    private void LogRejected(HttpRequestMessage request, HttpResponseMessage response, TimeSpan elapsed) =>
        _logger.LogWarning(
            "Outbound {Method} {Operation} to {Host} returned {StatusCode} in {ElapsedMilliseconds} ms.",
            request.Method.Method,
            request.RequestUri?.AbsolutePath,
            request.RequestUri?.Host,
            (int)response.StatusCode,
            elapsed.TotalMilliseconds
        );
}
