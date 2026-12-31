using System.Net;
using System.Text.Json;
using System.Text.Json.Serialization.Metadata;
using Brushka.Shared.Contracts.Devices;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Features.Devices;

namespace Brushka.Web.Panel.UnitTests.Features.Devices;

public sealed class DeviceClientTests
{
    private const string Code = "BCDF-GHJK";

    private const string Success = "success";
    private const string BadCode = "400 code";
    private const string BadName = "400 name";
    private const string BadCodeAndName = "400 code and name";
    private const string BadOther = "400 other";
    private const string BadWithoutTexts = "400 without texts";
    private const string Forbidden = "403";
    private const string UnconfirmedEmail = "403 email";
    private const string NotFound = "404";
    private const string TooMany = "429";
    private const string LostSession = "lost session";
    private const string Unavailable = "unavailable";

    private static readonly Guid _familyId = Guid.NewGuid();
    private static readonly PairingPreviewResponse _preview = new("Windows 11", "0.1.0", DateTimeOffset.UnixEpoch);
    private static readonly DeviceResponse _device = new(
        Guid.NewGuid(),
        "Den",
        "windows",
        "Windows 11",
        "0.1.0",
        DateTimeOffset.UnixEpoch,
        null
    );

    private IApiClient _api;
    private DeviceClient _client;

    [SetUp]
    public void CreateClient()
    {
        _api = Substitute.For<IApiClient>();
        _client = new DeviceClient(_api);
        AnswerPreview(NewAnswer(Success, _preview));
        AnswerConfirm(NewAnswer(Success, _device));
    }

    [Test]
    public async Task PreviewPairing_SendsRequest_WhenCalled()
    {
        // Act
        await Preview();

        // Assert
        AssertSent("/api/v1/devices/pairings/preview", "pairings.preview", new PairingPreviewRequest(_familyId, Code));
    }

    [Test]
    public async Task ConfirmPairing_SendsRequest_WhenCalled()
    {
        // Act
        await Confirm();

        // Assert
        AssertSent("/api/v1/devices/pairings", "pairings.confirm", new ConfirmPairingRequest(_familyId, Code, "Den"));
    }

    [TestCase(Success, typeof(PairingPreviewResponse))]
    [TestCase(BadCode, typeof(CodeRefusedError))]
    [TestCase(BadName, typeof(ServiceUnavailableError))]
    [TestCase(BadCodeAndName, typeof(CodeRefusedError))]
    [TestCase(BadOther, typeof(ServiceUnavailableError))]
    [TestCase(BadWithoutTexts, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(UnconfirmedEmail, typeof(EmailNotConfirmedError))]
    [TestCase(NotFound, typeof(FamilyNotFoundError))]
    [TestCase(TooMany, typeof(TooManyRequestsError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task PreviewPairing_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        AnswerPreview(NewAnswer(answer, _preview));

        // Act
        var result = await Preview();

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    [TestCase(Success, typeof(DeviceResponse))]
    [TestCase(BadCode, typeof(CodeRefusedError))]
    [TestCase(BadName, typeof(NameRefusedError))]
    [TestCase(BadCodeAndName, typeof(CodeRefusedError))]
    [TestCase(BadOther, typeof(ServiceUnavailableError))]
    [TestCase(BadWithoutTexts, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(UnconfirmedEmail, typeof(EmailNotConfirmedError))]
    [TestCase(NotFound, typeof(FamilyNotFoundError))]
    [TestCase(TooMany, typeof(TooManyRequestsError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task ConfirmPairing_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        AnswerConfirm(NewAnswer(answer, _device));

        // Act
        var result = await Confirm();

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    [Test]
    public async Task ConfirmPairing_ReturnsTexts_WhenApiRefusesName()
    {
        // Arrange
        AnswerConfirm(NewAnswer(BadName, _device));

        // Act
        var result = await Confirm();

        // Assert
        result.Value.ShouldBeOfType<NameRefusedError>().Messages.ShouldBe(["Too long.", "Bad character."]);
    }

    [TestCase("2", 2)]
    [TestCase("0", 0)]
    public async Task ConfirmPairing_ReturnsAttempts_WhenApiNamesThem(string json, int expected)
    {
        // Arrange
        AnswerConfirm(UnavailableWith("remainingAttempts", json));

        // Act
        var result = await Confirm();

        // Assert
        result.Value.ShouldBe(new PairingUnfinishedError(expected));
    }

    [TestCase("remainingAttempts", "-1")]
    [TestCase("remainingAttempts", "1.5")]
    [TestCase("remainingAttempts", "\"2\"")]
    [TestCase("remainingAttempts", "null")]
    [TestCase("other", "2")]
    public async Task ConfirmPairing_ReturnsUnavailable_WhenAttemptsAreUnreadable(string member, string json)
    {
        // Arrange
        AnswerConfirm(UnavailableWith(member, json));

        // Act
        var result = await Confirm();

        // Assert
        result.Value.ShouldBeOfType<ServiceUnavailableError>();
    }

    private Task<PreviewPairingResult> Preview() => _client.PreviewPairing(_familyId, Code, CancellationToken.None);

    private Task<ConfirmPairingResult> Confirm() =>
        _client.ConfirmPairing(_familyId, Code, "Den", CancellationToken.None);

    private void AnswerPreview(ApiResponse<PairingPreviewResponse> answer) =>
        Requests<PairingPreviewResponse>().Returns(answer);

    private void AnswerConfirm(ApiResponse<DeviceResponse> answer) => Requests<DeviceResponse>().Returns(answer);

    private Task<ApiResponse<T>> Requests<T>() =>
        _api.Send(Arg.Any<ApiRequest>(), Arg.Any<JsonTypeInfo<T>>(), Arg.Any<CancellationToken>());

    private void AssertSent(string address, string operation, object body)
    {
        var request = _api.ReceivedCalls().ShouldHaveSingleItem().GetArguments()[0].ShouldBeOfType<ApiRequest>();
        request.Method.ShouldBe(HttpMethod.Post);
        request.Uri.OriginalString.ShouldBe(address);
        request.Operation.ShouldBe(operation);
        request.Content.ShouldNotBeNull().Value.ShouldBe(body);
    }

    private static ServiceUnavailableError UnavailableWith(string member, string json) =>
        new() { Extensions = new Dictionary<string, JsonElement> { [member] = JsonElement.Parse(json) } };

    private static ApiResponse<T> NewAnswer<T>(string answer, T content) =>
        answer switch
        {
            Success => new ApiReplied<T>(content),
            BadCode => Refusal("userCode"),
            BadName => Refusal("name"),
            BadCodeAndName => Refusal("name", "userCode"),
            BadOther => Refusal("familyId"),
            BadWithoutTexts => new RequestRefusedError(HttpStatusCode.BadRequest, null),
            Forbidden => new RequestRefusedError(HttpStatusCode.Forbidden, "parent-account-required"),
            UnconfirmedEmail => new RequestRefusedError(HttpStatusCode.Forbidden, "email-verification-required"),
            NotFound => new RequestRefusedError(HttpStatusCode.NotFound, null),
            TooMany => new RequestRefusedError(HttpStatusCode.TooManyRequests, null),
            LostSession => new SessionLostError(),
            Unavailable => new ServiceUnavailableError(),
            _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown answer."),
        };

    private static RequestRefusedError Refusal(params string[] fields) =>
        new(HttpStatusCode.BadRequest, null)
        {
            FieldErrors = fields.ToDictionary(
                field => field,
                IReadOnlyList<string> (_) => ["Too long.", "Bad character."]
            ),
        };
}
