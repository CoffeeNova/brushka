using System.Net;
using System.Net.Http.Headers;
using Brushka.Web.Host.Provider;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Web.Host.UnitTests.Provider;

public sealed class ProviderHttpLoggerTests
{
    private static readonly TimeSpan _elapsed = TimeSpan.FromMilliseconds(12);

    private FakeLogger<ProviderHttpLogger> _logger;
    private ProviderHttpLogger _sut;
    private HttpRequestMessage _request;

    [SetUp]
    public void CreateLogger()
    {
        _logger = new FakeLogger<ProviderHttpLogger>();
        _sut = new ProviderHttpLogger(_logger);
        _request = new HttpRequestMessage(
            HttpMethod.Post,
            "https://user:secret-user@id.test/oauth/v2/token?code=secret-query#secret-fragment"
        );
        _request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", "secret-token");
        _request.Content = new StringContent("secret-body");
    }

    [TearDown]
    public void DisposeRequest() => _request.Dispose();

    [Test]
    public void LogRequestStart_LogsDebug_WhenRequestIsSent()
    {
        // Act
        _sut.LogRequestStart(_request);

        // Assert
        var record = SingleRecord();
        record.Level.ShouldBe(LogLevel.Debug);
        record.Message.ShouldBe("Outbound POST /oauth/v2/token to id.test started.");
        record.GetStructuredStateValue("Operation").ShouldBe("/oauth/v2/token");
    }

    [TestCase(200)]
    [TestCase(399)]
    public void LogRequestStop_LogsInformation_WhenStatusIsBelow400(int status)
    {
        // Act
        Stop(status);

        // Assert
        var record = SingleRecord();
        record.Level.ShouldBe(LogLevel.Information);
        record.Message.ShouldBe($"Outbound POST /oauth/v2/token to id.test returned {status} in 12 ms.");
    }

    [TestCase(400)]
    [TestCase(503)]
    public void LogRequestStop_LogsWarning_WhenStatusIs400OrHigher(int status)
    {
        // Act
        Stop(status);

        // Assert
        var record = SingleRecord();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe($"Outbound POST /oauth/v2/token to id.test returned {status} in 12 ms.");
    }

    [Test]
    public void LogRequestFailed_LogsWarningWithException_WhenProviderDoesNotAnswer()
    {
        // Arrange
        var exception = new HttpRequestException("No connection.");

        // Act
        _sut.LogRequestFailed(context: null, _request, response: null, exception, _elapsed);

        // Assert
        var record = SingleRecord();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("Outbound POST /oauth/v2/token to id.test failed after 12 ms.");
        record.Exception.ShouldBeSameAs(exception);
    }

    [Test]
    public void LogRequestStop_LogsNoSecrets_WhenRequestHasThem()
    {
        // Act
        Stop(status: 200);

        // Assert
        var record = SingleRecord();
        var values = record.StructuredState.ShouldNotBeNull().Select(pair => pair.Value ?? string.Empty).ToList();
        values.ShouldNotBeEmpty();
        values.Append(record.Message).ShouldAllBe(text => !text.Contains("secret-"));
    }

    private FakeLogRecord SingleRecord() => _logger.Collector.GetSnapshot().ShouldHaveSingleItem();

    private void Stop(int status)
    {
        using var response = new HttpResponseMessage((HttpStatusCode)status);
        response.Content = new StringContent("secret-response");
        _sut.LogRequestStop(context: null, _request, response, _elapsed);
    }
}
