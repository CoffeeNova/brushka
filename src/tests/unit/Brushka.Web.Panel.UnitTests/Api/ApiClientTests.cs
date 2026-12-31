using System.Net;
using Brushka.Web.Host.IntegrationTests;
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
    private const string ProblemJson = "application/problem+json";
    private const string AttemptsLeft = """{"status":503,"remainingAttempts":2}""";
    private const string Unavailable = "503";
    private const string NoConnection = "no connection";
    private const string Timeout = "timeout";

    private ISessionLossListener _listener;
    private FakeLogger<ApiClient> _logger;

    [SetUp]
    public void CreateDoubles()
    {
        _listener = Substitute.For<ISessionLossListener>();
        _logger = new FakeLogger<ApiClient>();
    }

    [Test]
    public async Task Send_ReturnsContent_WhenAnswerIsSuccessful()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, """{"name":"Anna"}""");

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBeOfType<ApiReplied<Person>>().Value.Name.ShouldBe("Anna");
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Send_ReportsLostSession_WhenAnswerIsUnauthorized()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.Unauthorized);

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBeOfType<SessionLostError>();
        _listener.Received(1).SessionLost();
        handler.Requests.ShouldHaveSingleItem();
    }

    [TestCase(HttpStatusCode.InternalServerError)]
    [TestCase(HttpStatusCode.BadGateway)]
    [TestCase(HttpStatusCode.ServiceUnavailable)]
    [TestCase(HttpStatusCode.GatewayTimeout)]
    public async Task Send_ReturnsUnavailable_WhenServiceFails(HttpStatusCode status)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(status);

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        _listener.DidNotReceive().SessionLost();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Send_ReturnsUnavailable_WhenConnectionFails()
    {
        // Arrange
        using var handler = ScriptedHandler.Throws(new HttpRequestException("No connection."));

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Send_ReturnsUnavailable_WhenTimeIsUp()
    {
        // Arrange
        using var handler = ScriptedHandler.Hangs();
        using var http = NewHttpClient(handler);
        http.Timeout = TimeSpan.FromMilliseconds(50);

        // Act
        var answer = await NewClient(http)
            .Send(NewRequest(HttpMethod.Get), TestJsonContext.Default.Person, CancellationToken.None);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        handler.Requests.ShouldHaveSingleItem();
    }

    [TestCase(HtmlPage, "text/html")]
    [TestCase(HtmlPage, "text/html; charset=windows-1251")]
    [TestCase(HtmlPage, "text/html; charset=no-such-charset")]
    [TestCase("", "application/json")]
    [TestCase("null", "application/json")]
    public async Task Send_ReturnsUnavailable_WhenContentIsUnreadable(string body, string contentType)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, body, contentType);

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Send_LogsOperationWithoutBodyAndQuery_WhenContentDoesNotFit()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, """{"name":{"first":"Anna"}}""");
        var request = NewRequest(HttpMethod.Post, $"{Path}?code=secret") with
        {
            Content = ApiContent.Json(new Person("Boris"), TestJsonContext.Default.Person),
        };

        // Act
        await Send(handler, request);

        // Assert
        var record = _logger.Collector.GetSnapshot().ShouldHaveSingleItem();
        record.Level.ShouldBe(LogLevel.Warning);
        record.Message.ShouldBe("The answer of test.read is unreadable at $.name.");
        record.Exception.ShouldBeNull();
    }

    [Test]
    public async Task Send_LogsNoAddress_WhenContentIsUnreadable()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, HtmlPage, "text/html");
        await using var services = NewServices(handler);
        var client = services.GetRequiredService<IApiClient>();
        var request = NewRequest(HttpMethod.Get, "/api/v1/families/11111111-1111-1111-1111-111111111111?code=secret");

        // Act
        await client.Send(request, TestJsonContext.Default.Person, CancellationToken.None);

        // Assert
        LogCapture.AssertContainsNone(services.GetFakeLogCollector().GetSnapshot(), ["11111111", "secret"]);
    }

    [Test]
    public async Task Send_ReturnsRefusal_WhenRequestIsInvalid()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(
            HttpStatusCode.Conflict,
            """{"type":"urn:test:limit"}""",
            ProblemJson
        );

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBe(new RequestRefusedError(HttpStatusCode.Conflict, "urn:test:limit"));
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Send_ReturnsRefusalWithoutType_WhenBodyIsNotAProblem()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.Forbidden, HtmlPage, "text/html");

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBe(new RequestRefusedError(HttpStatusCode.Forbidden, null));
        handler.Requests.ShouldHaveSingleItem();
    }

    [TestCase(HttpStatusCode.NotFound)]
    [TestCase(HttpStatusCode.TooManyRequests)]
    public async Task Send_LogsNothing_WhenRefusalHasNoBody(HttpStatusCode status)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(status);

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBe(new RequestRefusedError(status, null));
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Send_Throws_WhenCallerCancels()
    {
        // Arrange
        using var handler = ScriptedHandler.Hangs();
        using var http = NewHttpClient(handler);
        using var cancellation = new CancellationTokenSource();
        var request = NewClient(http)
            .Send(NewRequest(HttpMethod.Get), TestJsonContext.Default.Person, cancellation.Token);

        // Act and Assert
        await cancellation.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() => request);
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Send_SendsCsrfHeader_WhenCalled()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, """{"name":"Anna"}""");
        await using var services = NewServices(handler);
        var client = services.GetRequiredService<IApiClient>();

        // Act
        var answer = await client.Send(
            NewRequest(HttpMethod.Post),
            TestJsonContext.Default.Person,
            CancellationToken.None
        );

        // Assert
        answer.Value.ShouldBeOfType<ApiReplied<Person>>();
        var request = handler.Requests.ShouldHaveSingleItem();
        request.Method.ShouldBe(HttpMethod.Post);
        request.RequestUri.ShouldBe(new Uri("https://panel.test/api/v1/x"));
        request.Headers.GetValues("X-CSRF").ShouldBe(["1"]);
    }

    [TestCase("POST")]
    [TestCase("PUT")]
    [TestCase("DELETE")]
    public async Task Send_SendsJson_WhenRequestHasContent(string method)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK);
        var request = NewRequest(new HttpMethod(method)) with
        {
            Content = ApiContent.Json(new Person("Anna"), TestJsonContext.Default.Person),
        };

        // Act
        await SendWithoutContent(handler, request);

        // Assert
        var sent = handler.Requests.ShouldHaveSingleItem();
        sent.Method.Method.ShouldBe(method);
        sent.RequestUri.ShouldBe(new Uri("https://panel.test/api/v1/x"));
        sent.Content.ShouldNotBeNull().Headers.ContentType.ShouldNotBeNull().MediaType.ShouldBe("application/json");
        handler.Bodies.ShouldBe(["""{"name":"Anna"}"""]);
    }

    [TestCase("GET")]
    [TestCase("POST")]
    [TestCase("PUT")]
    [TestCase("DELETE")]
    public async Task Send_SendsNoBody_WhenRequestHasNoContent(string method)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK);

        // Act
        await SendWithoutContent(handler, NewRequest(new HttpMethod(method)));

        // Assert
        var sent = handler.Requests.ShouldHaveSingleItem();
        sent.Method.Method.ShouldBe(method);
        sent.RequestUri.ShouldBe(new Uri("https://panel.test/api/v1/x"));
        handler.Bodies.ShouldBe([null]);
    }

    [TestCase(HttpStatusCode.NoContent)]
    [TestCase(HttpStatusCode.OK)]
    public async Task Send_ReturnsNoContent_WhenAnswerHasNoBody(HttpStatusCode status)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(status);

        // Act
        var answer = await SendWithoutContent(handler, NewRequest(HttpMethod.Delete));

        // Assert
        answer.Value.ShouldBeOfType<ApiReplied<NoContent>>();
    }

    [Test]
    public async Task Send_IgnoresBody_WhenNoContentIsExpected()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, HtmlPage, "text/html");

        // Act
        var answer = await SendWithoutContent(handler, NewRequest(HttpMethod.Put));

        // Assert
        answer.Value.ShouldBeOfType<ApiReplied<NoContent>>();
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Test]
    public async Task Send_ReturnsUnavailable_WhenExpectedContentIsMissing()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.NoContent);

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
    }

    [Test]
    public async Task Send_ReturnsETag_WhenAnswerHasOne()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, """{"name":"Anna"}""", eTag: "\"7\"");

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBeOfType<ApiReplied<Person>>().ETag.ShouldBe("\"7\"");
    }

    [Test]
    public async Task Send_ReturnsETag_WhenNoContentIsExpected()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.NoContent, eTag: "\"7\"");

        // Act
        var answer = await SendWithoutContent(handler, NewRequest(HttpMethod.Put));

        // Assert
        answer.Value.ShouldBeOfType<ApiReplied<NoContent>>().ETag.ShouldBe("\"7\"");
    }

    [Test]
    public async Task Send_ReturnsNoETag_WhenAnswerHasNone()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.OK, """{"name":"Anna"}""");

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBeOfType<ApiReplied<Person>>().ETag.ShouldBeNull();
    }

    [Test]
    public async Task Send_SendsIfMatch_WhenRequestHasATag()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.NoContent);

        // Act
        await SendWithoutContent(handler, NewRequest(HttpMethod.Put) with { IfMatch = "\"7\"" });

        // Assert
        handler.Requests.ShouldHaveSingleItem().Headers.GetValues("If-Match").ShouldBe(["\"7\""]);
    }

    [Test]
    public async Task Send_SendsNoIfMatch_WhenRequestHasNoTag()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.NoContent);

        // Act
        await SendWithoutContent(handler, NewRequest(HttpMethod.Put));

        // Assert
        handler.Requests.ShouldHaveSingleItem().Headers.Contains("If-Match").ShouldBeFalse();
    }

    [Test]
    public async Task Send_ReturnsRefusal_WhenTagIsOutdated()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.PreconditionFailed);

        // Act
        var answer = await SendWithoutContent(handler, NewRequest(HttpMethod.Put) with { IfMatch = "\"6\"" });

        // Assert
        answer.Value.ShouldBe(new RequestRefusedError(HttpStatusCode.PreconditionFailed, null));
    }

    [Test]
    public async Task Send_SendsOnce_WhenServiceFails(
        [Values("POST", "PUT", "DELETE")] string method,
        [Values(Unavailable, NoConnection, Timeout)] string failure
    )
    {
        // Arrange
        using var handler = Failing(failure);
        using var http = NewHttpClient(handler);
        http.Timeout = failure == Timeout ? TimeSpan.FromMilliseconds(50) : http.Timeout;

        // Act
        var answer = await NewClient(http).Send(NewRequest(new HttpMethod(method)), CancellationToken.None);

        // Assert
        answer.Value.ShouldBeOfType<ServiceUnavailableError>();
        handler.Requests.ShouldHaveSingleItem();
    }

    [Test]
    public async Task Send_ReturnsFieldErrors_WhenFieldsAreInvalid()
    {
        // Arrange
        using var handler = Refusing(
            """{"errors":{"userCode":["Wrong code."],"name":["Too long.","Bad character."]}}"""
        );

        // Act
        var answer = await Send(handler);

        // Assert
        var errors = answer.Value.ShouldBeOfType<RequestRefusedError>().FieldErrors;
        errors["userCode"].ShouldBe(["Wrong code."]);
        errors["UserCode"].ShouldBe(["Wrong code."]);
        errors["name"].ShouldBe(["Too long.", "Bad character."]);
    }

    [Test]
    public async Task Send_KeepsErrorsWithoutField_WhenDomainRefuses()
    {
        // Arrange
        using var handler = Refusing("""{"errors":{"":["The time zone is unknown."]}}""");

        // Act
        var answer = await Send(handler);

        // Assert
        var errors = answer.Value.ShouldBeOfType<RequestRefusedError>().FieldErrors;
        errors[string.Empty].ShouldBe(["The time zone is unknown."]);
    }

    [Test]
    public async Task Send_JoinsFieldErrors_WhenNamesDifferOnlyInCase()
    {
        // Arrange
        using var handler = Refusing("""{"errors":{"name":["A"],"Name":["B"]}}""");

        // Act
        var answer = await Send(handler);

        // Assert
        var errors = answer.Value.ShouldBeOfType<RequestRefusedError>().FieldErrors;
        errors.ShouldHaveSingleItem().Value.ShouldBe(["A", "B"]);
    }

    [TestCase("\"broken\"")]
    [TestCase("null")]
    [TestCase("[\"broken\"]")]
    [TestCase("{\"name\":\"broken\"}")]
    [TestCase("{\"name\":[1,null]}")]
    public async Task Send_ReturnsRefusal_WhenFieldErrorsAreUnreadable(string errors)
    {
        // Arrange
        using var handler = Refusing($$"""{"type":"urn:test:invalid","errors":{{errors}}}""");

        // Act
        var answer = await Send(handler);

        // Assert
        var refusal = answer.Value.ShouldBeOfType<RequestRefusedError>();
        refusal.Status.ShouldBe(HttpStatusCode.BadRequest);
        refusal.ProblemType.ShouldBe("urn:test:invalid");
        refusal.FieldErrors.ShouldBeEmpty();
    }

    [Test]
    public async Task Send_KeepsExtensions_WhenServiceIsUnavailable()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.ServiceUnavailable, AttemptsLeft, ProblemJson);

        // Act
        var answer = await Send(handler);

        // Assert
        var extensions = answer.Value.ShouldBeOfType<ServiceUnavailableError>().Extensions;
        extensions.ShouldHaveSingleItem().Key.ShouldBe("remainingAttempts");
        extensions["remainingAttempts"].GetInt32().ShouldBe(2);
    }

    [Test]
    public async Task Send_KeepsExtensions_WhenNoContentIsExpected()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.ServiceUnavailable, AttemptsLeft, ProblemJson);

        // Act
        var answer = await SendWithoutContent(handler, NewRequest(HttpMethod.Post));

        // Assert
        var extensions = answer.Value.ShouldBeOfType<ServiceUnavailableError>().Extensions;
        extensions["remainingAttempts"].GetInt32().ShouldBe(2);
    }

    [TestCase(HttpStatusCode.InternalServerError)]
    [TestCase(HttpStatusCode.BadGateway)]
    [TestCase(HttpStatusCode.GatewayTimeout)]
    public async Task Send_ReturnsNoExtensions_WhenServerFails(HttpStatusCode status)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(status, AttemptsLeft, ProblemJson);

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBe(new ServiceUnavailableError());
        _logger.Collector.GetSnapshot().ShouldBeEmpty();
    }

    [Test]
    public async Task Send_ReturnsNoExtensions_WhenProblemHasOnlyStandardMembers()
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(
            HttpStatusCode.ServiceUnavailable,
            """{"type":"about:blank","title":"Service Unavailable","status":503,"detail":"x","instance":"/x"}""",
            ProblemJson
        );

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBe(new ServiceUnavailableError());
    }

    [TestCase(HtmlPage, "text/html")]
    [TestCase("", "application/json")]
    [TestCase("null", "application/json")]
    public async Task Send_ReturnsNoExtensions_WhenUnavailableAnswerHasNoProblem(string body, string contentType)
    {
        // Arrange
        using var handler = ScriptedHandler.Answers(HttpStatusCode.ServiceUnavailable, body, contentType);

        // Act
        var answer = await Send(handler);

        // Assert
        answer.Value.ShouldBe(new ServiceUnavailableError());
    }

    [Test]
    public async Task Send_SendsOnce_WhenClientComesFromServices()
    {
        // Arrange
        using var handler = Failing(Unavailable);
        await using var services = NewServices(handler);
        var client = services.GetRequiredService<IApiClient>();

        // Act
        await client.Send(NewRequest(HttpMethod.Put), CancellationToken.None);

        // Assert
        handler.Requests.ShouldHaveSingleItem();
    }

    private Task<ApiResponse<Person>> Send(ScriptedHandler handler) => Send(handler, NewRequest(HttpMethod.Get));

    private async Task<ApiResponse<Person>> Send(ScriptedHandler handler, ApiRequest request)
    {
        using var http = NewHttpClient(handler);
        return await NewClient(http).Send(request, TestJsonContext.Default.Person, CancellationToken.None);
    }

    private async Task<ApiResponse<NoContent>> SendWithoutContent(ScriptedHandler handler, ApiRequest request)
    {
        using var http = NewHttpClient(handler);
        return await NewClient(http).Send(request, CancellationToken.None);
    }

    private static ApiRequest NewRequest(HttpMethod method, string address = Path) =>
        ApiRequest.Create(method, address, "test.read");

    private static ScriptedHandler Refusing(string problem) =>
        ScriptedHandler.Answers(HttpStatusCode.BadRequest, problem, ProblemJson);

    private static ScriptedHandler Failing(string failure) =>
        failure switch
        {
            Unavailable => ScriptedHandler.Answers(HttpStatusCode.ServiceUnavailable),
            NoConnection => ScriptedHandler.Throws(new HttpRequestException("No connection.")),
            Timeout => ScriptedHandler.Hangs(),
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Unknown failure."),
        };

    private ApiClient NewClient(HttpClient http) => new(http, _listener, _logger);

    private static HttpClient NewHttpClient(ScriptedHandler handler) =>
        new(handler, disposeHandler: false) { BaseAddress = new Uri("https://panel.test/") };

    private ServiceProvider NewServices(ScriptedHandler handler) =>
        new ServiceCollection()
            .AddPanel("https://panel.test/")
            .AddSingleton(_listener)
            .AddLogging(logging => logging.AddFakeLogging())
            .ConfigureHttpClientDefaults(client => client.ConfigurePrimaryHttpMessageHandler(() => handler))
            .BuildServiceProvider();
}
