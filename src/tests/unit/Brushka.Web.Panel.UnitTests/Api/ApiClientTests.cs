using System.Net;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Bootstrap;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Testing;

namespace Brushka.Web.Panel.UnitTests.Api;

public sealed class ApiClientTests
{
    private const string Path = "/api/v1/x";
    private const string HtmlPage = "<html><body>Welcome to the hotel</body></html>";

    private ISessionLossListener _listener;
    private FakeLogger<ApiClient> _logger;

    [SetUp]
    public void CreateDoubles()
    {
        _listener = Substitute.For<ISessionLossListener>();
        _logger = new FakeLogger<ApiClient>();
    }

    [Test]
    public async Task Get_ReturnsContent_WhenAnswerIsSuccessful()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, """{"name":"Anna"}""");

        // Act
        var answer = await Get(handler);

        // Assert
        answer.Value.ShouldBeOfType<ApiContent<Person>>().Value.Name.ShouldBe("Anna");
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Get_ReportsLostSession_WhenAnswerIsUnauthorized()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.Unauthorized);

        // Act
        var answer = await Get(handler);

        // Assert
        answer.Value.ShouldBeOfType<SessionLostError>();
        _listener.Received(1).SessionLost();
        handler.Requests.ShouldHaveSingleItem();
    }

    [TestCase(HttpStatusCode.InternalServerError)]
    [TestCase(HttpStatusCode.BadGateway)]
    [TestCase(HttpStatusCode.ServiceUnavailable)]
    [TestCase(HttpStatusCode.GatewayTimeout)]
    public async Task Get_ReturnsUnavailable_WhenServiceFails(HttpStatusCode status)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(status);

        // Act
        var answer = await Get(handler);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        _listener.DidNotReceive().SessionLost();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Get_ReturnsUnavailable_WhenConnectionFails()
    {
        // Arrange
        using var handler = ScriptedHandler.Throws(new HttpRequestException("No connection."));

        // Act
        var answer = await Get(handler);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Get_ReturnsUnavailable_WhenTimeIsUp()
    {
        // Arrange
        using var handler = ScriptedHandler.Hangs();
        using var http = NewHttpClient(handler);
        http.Timeout = TimeSpan.FromMilliseconds(50);

        // Act
        var answer = await NewClient(http).Get<Person>(Path, CancellationToken.None);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        handler.Requests.ShouldHaveSingleItem();
    }

    [TestCase(HtmlPage, "text/html")]
    [TestCase(HtmlPage, "text/html; charset=windows-1251")]
    [TestCase(HtmlPage, "text/html; charset=no-such-charset")]
    [TestCase("", "application/json")]
    [TestCase("null", "application/json")]
    public async Task Get_ReturnsUnavailable_WhenContentIsUnreadable(string body, string contentType)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, body, contentType);

        // Act
        var answer = await Get(handler);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Get_LogsFieldWithoutBodyAndQuery_WhenContentDoesNotFit()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, """{"name":{"first":"Anna"}}""");
        using var http = NewHttpClient(handler);

        // Act
        await NewClient(http).Get<Person>($"{Path}?code=secret", CancellationToken.None);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("The answer of /api/v1/x is unreadable at $.name.");
        record.Exception.ShouldBeNull();
    }

    [Test]
    public async Task Get_ReturnsRefusal_WhenRequestIsInvalid()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(
            HttpStatusCode.Conflict,
            """{"type":"urn:test:limit"}""",
            "application/problem+json"
        );

        // Act
        var answer = await Get(handler);

        // Assert
        answer.Value.ShouldBe(new RequestRefusedError(HttpStatusCode.Conflict, "urn:test:limit"));
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Get_ReturnsRefusalWithoutType_WhenBodyIsNotAProblem()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.Forbidden, HtmlPage, "text/html");

        // Act
        var answer = await Get(handler);

        // Assert
        answer.Value.ShouldBe(new RequestRefusedError(HttpStatusCode.Forbidden, null));
        handler.Requests.ShouldHaveSingleItem();
    }

    [TestCase(HttpStatusCode.NotFound)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    public async Task Get_LogsNothing_WhenRefusalHasNoBody(HttpStatusCode status)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(status);

        // Act
        var answer = await Get(handler);

        // Assert
        answer.Value.ShouldBe(new RequestRefusedError(status, null));
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Get_Throws_WhenCallerCancels()
    {
        // Arrange
        using var handler = ScriptedHandler.Hangs();
        using var http = NewHttpClient(handler);
        using var cancellation = new CancellationTokenSource();
        var request = NewClient(http).Get<Person>(Path, cancellation.Token);

        // Act and Assert
        await cancellation.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() => request);
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Post_SendsCsrfHeader_WhenCalled()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, """{"name":"Anna"}""");
        await using var services = NewServices(handler);
        var client = services.GetRequiredService<IApiClient>();

        // Act
        var answer = await client.Post<Person>(Path, CancellationToken.None);

        // Assert
        answer.Value.ShouldBeOfType<ApiContent<Person>>();
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri.ShouldBe(new Uri("https://panel.test/api/v1/x"));
        request.Headers.GetValues("X-CSRF").ShouldBe(["1"]);
    }

    private async Task<ApiAnswer<Person>> Get(ScriptedHandler handler)
    {
        using var http = NewHttpClient(handler);
        return await NewClient(http).Get<Person>(Path, CancellationToken.None);
    }

    private ApiClient NewClient(HttpClient http) => new(http, _listener, _logger);

    private static HttpClient NewHttpClient(ScriptedHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("https://panel.test/") };

    private ServiceProvider NewServices(ScriptedHandler handler) =>
        new ServiceCollection()
            .AddPanel("https://panel.test/")
            .AddSingleton(_listener)
            .ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => handler))
            .BuildServiceProvider();

    private sealed record Person(string Name);
}
