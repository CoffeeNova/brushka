using System.Net;
using System.Text.Json.Serialization.Metadata;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Contracts.Usage;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Features.Rules;

namespace Brushka.Web.Panel.UnitTests.Features.Rules;

public sealed class RulesClientTests
{
    private const string Tag = "\"3.abc\"";

    private const string Success = "success";
    private const string BadFields = "400 fields";
    private const string BadWithoutTexts = "400 without texts";
    private const string Forbidden = "403";
    private const string NotFound = "404";
    private const string Changed = "412";
    private const string TagRequired = "428";
    private const string TooMany = "429";
    private const string LostSession = "lost session";
    private const string Unavailable = "unavailable";

    private static readonly Guid _childId = Guid.NewGuid();
    private static readonly Guid _familyId = Guid.NewGuid();
    private static readonly WeekdayLimits _limits = new(60, 60, 60, 60, 60, null, 0);
    private static readonly ChildPolicyResponse _policy = new(_limits, []);
    private static readonly ChildPolicyRequest _change = new(_limits, []);
    private static readonly ChildStatusResponse _status = new(new DateOnly(2027, 1, 1), 0, []);
    private static readonly IReadOnlyList<DeviceResponse> _devices = [];

    private IApiClient _api;
    private RulesClient _client;

    [SetUp]
    public void CreateClient()
    {
        _api = Substitute.For<IApiClient>();
        _client = new RulesClient(_api);
        Requests<ChildPolicyResponse>().Returns(NewAnswer(Success, _policy, Tag));
        Requests<ChildStatusResponse>().Returns(NewAnswer(Success, _status));
        Requests<IReadOnlyList<DeviceResponse>>().Returns(NewAnswer(Success, _devices));
        Writes().Returns(NewAnswer(Success, new NoContent()));
    }

    [Test]
    public async Task GetPolicy_SendsRequest_WhenCalled()
    {
        // Act
        await _client.GetPolicy(_childId, CancellationToken.None);

        // Assert
        AssertSent(HttpMethod.Get, $"/api/v1/children/{_childId}/policy", "policies.get");
    }

    [TestCase(Success, typeof(PolicyRead))]
    [TestCase(BadFields, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(ChildNotFoundError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task GetPolicy_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        Requests<ChildPolicyResponse>().Returns(NewAnswer(answer, _policy, Tag));

        // Act
        var result = await _client.GetPolicy(_childId, CancellationToken.None);

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    [Test]
    public async Task GetPolicy_ReturnsPolicyAndTag_WhenApiFindsThem()
    {
        // Act
        var result = await _client.GetPolicy(_childId, CancellationToken.None);

        // Assert
        result.Value.ShouldBe(new PolicyRead(_policy, Tag));
    }

    [Test]
    public async Task GetPolicy_ReturnsUnavailable_WhenTagIsMissing()
    {
        // Arrange
        Requests<ChildPolicyResponse>().Returns(NewAnswer(Success, _policy));

        // Act
        var result = await _client.GetPolicy(_childId, CancellationToken.None);

        // Assert
        result.Value.ShouldBeOfType<ServiceUnavailableError>();
    }

    [Test]
    public async Task SavePolicy_SendsRequest_WhenCalled()
    {
        // Act
        await Save();

        // Assert
        AssertSent(HttpMethod.Put, $"/api/v1/children/{_childId}/policy", "policies.save", _change, Tag);
    }

    [TestCase(Success, typeof(PolicySaved))]
    [TestCase(BadFields, typeof(InvalidInputError))]
    [TestCase(BadWithoutTexts, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(ChildNotFoundError))]
    [TestCase(Changed, typeof(PolicyChangedError))]
    [TestCase(TagRequired, typeof(ServiceUnavailableError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task SavePolicy_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        Writes().Returns(NewAnswer(answer, new NoContent()));

        // Act
        var result = await Save();

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    [Test]
    public async Task SavePolicy_ReturnsAllTexts_WhenApiRefusesFields()
    {
        // Arrange
        Writes().Returns(NewAnswer(BadFields, new NoContent()));

        // Act
        var result = await Save();

        // Assert
        result.Value.ShouldBeOfType<InvalidInputError>().Messages.ShouldBe(["Too long.", "Wrong device."]);
    }

    [Test]
    public async Task GetStatus_SendsRequest_WhenCalled()
    {
        // Act
        await _client.GetStatus(_childId, CancellationToken.None);

        // Assert
        AssertSent(HttpMethod.Get, $"/api/v1/children/{_childId}/status", "children.status");
    }

    [TestCase(Success, typeof(ChildStatusResponse))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(ChildNotFoundError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task GetStatus_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        Requests<ChildStatusResponse>().Returns(NewAnswer(answer, _status));

        // Act
        var result = await _client.GetStatus(_childId, CancellationToken.None);

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    [Test]
    public async Task ListDevices_SendsRequest_WhenCalled()
    {
        // Act
        await _client.ListDevices(_familyId, CancellationToken.None);

        // Assert
        AssertSent(HttpMethod.Get, $"/api/v1/families/{_familyId}/devices", "devices.list");
    }

    [TestCase(Success, typeof(DevicesListed))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(ServiceUnavailableError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task ListDevices_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        Requests<IReadOnlyList<DeviceResponse>>().Returns(NewAnswer(answer, _devices));

        // Act
        var result = await _client.ListDevices(_familyId, CancellationToken.None);

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    private Task<SavePolicyResult> Save() => _client.SavePolicy(_childId, _change, Tag, CancellationToken.None);

    private Task<ApiResponse<T>> Requests<T>() =>
        _api.Send(Arg.Any<ApiRequest>(), Arg.Any<JsonTypeInfo<T>>(), Arg.Any<CancellationToken>());

    private Task<ApiResponse<NoContent>> Writes() => _api.Send(Arg.Any<ApiRequest>(), Arg.Any<CancellationToken>());

    private void AssertSent(
        HttpMethod method,
        string address,
        string operation,
        object? body = null,
        string? ifMatch = null
    )
    {
        var request = _api.ReceivedCalls().ShouldHaveSingleItem().GetArguments()[0].ShouldBeOfType<ApiRequest>();
        request.Method.ShouldBe(method);
        request.Uri.OriginalString.ShouldBe(address);
        request.Operation.ShouldBe(operation);
        request.IfMatch.ShouldBe(ifMatch);
        request.Content?.Value.ShouldBe(body);
        (request.Content is null).ShouldBe(body is null);
    }

    private static ApiResponse<T> NewAnswer<T>(string answer, T content, string? tag = null) =>
        answer switch
        {
            Success => new ApiReplied<T>(content) { ETag = tag },
            BadFields => Refusal(),
            BadWithoutTexts => new RequestRefusedError(HttpStatusCode.BadRequest, null),
            Forbidden => new RequestRefusedError(HttpStatusCode.Forbidden, "parent-account-required"),
            NotFound => new RequestRefusedError(HttpStatusCode.NotFound, null),
            Changed => new RequestRefusedError(HttpStatusCode.PreconditionFailed, null),
            TagRequired => new RequestRefusedError(HttpStatusCode.PreconditionRequired, null),
            TooMany => new RequestRefusedError(HttpStatusCode.TooManyRequests, null),
            LostSession => new SessionLostError(),
            Unavailable => new ServiceUnavailableError(),
            _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown answer."),
        };

    private static RequestRefusedError Refusal() =>
        new(HttpStatusCode.BadRequest, null)
        {
            FieldErrors = new Dictionary<string, IReadOnlyList<string>>
            {
                ["Shared.Monday"] = ["Too long."],
                [string.Empty] = ["Wrong device."],
            },
        };
}
