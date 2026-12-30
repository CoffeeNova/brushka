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
        var level = (int)response.StatusCode < FirstErrorStatus ? LogLevel.Information : LogLevel.Warning;
        _logger.Log(
            level,
            "Outbound {Method} {Operation} to {Host} returned {StatusCode} in {ElapsedMilliseconds} ms.",
            request.Method.Method,
            request.RequestUri?.AbsolutePath,
            request.RequestUri?.Host,
            (int)response.StatusCode,
            elapsed.TotalMilliseconds
        );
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
}
