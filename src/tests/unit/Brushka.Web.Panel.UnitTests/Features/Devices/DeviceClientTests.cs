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
    private static readonly Guid _accountId = Guid.NewGuid();
    private static readonly Guid _childId = Guid.NewGuid();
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
    private static readonly IReadOnlyList<DeviceResponse> _devices = [_device];
    private static readonly IReadOnlyList<DeviceAccountResponse> _accounts = [new(_accountId, "mia", false, _childId)];

    private IApiClient _api;
    private DeviceClient _client;

    [SetUp]
    public void CreateClient()
    {
        _api = Substitute.For<IApiClient>();
        _client = new DeviceClient(_api);
        AnswerPreview(NewAnswer(Success, _preview));
        AnswerConfirm(NewAnswer(Success, _device));
        Requests<IReadOnlyList<DeviceResponse>>().Returns(NewAnswer(Success, _devices));
        Requests<IReadOnlyList<DeviceAccountResponse>>().Returns(NewAnswer(Success, _accounts));
        Writes().Returns(NewAnswer(Success, new NoContent()));
    }

    [Test]
    public async Task PreviewPairing_SendsRequest_WhenCalled()
    {
        // Act
        await Preview();

        // Assert
        var body = new PairingPreviewRequest(_familyId, Code);
        AssertSent(HttpMethod.Post, "/api/v1/devices/pairings/preview", "pairings.preview", body);
    }

    [Test]
    public async Task ConfirmPairing_SendsRequest_WhenCalled()
    {
        // Act
        await Confirm();

        // Assert
        var body = new ConfirmPairingRequest(_familyId, Code, "Den");
        AssertSent(HttpMethod.Post, "/api/v1/devices/pairings", "pairings.confirm", body);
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

    [Test]
    public async Task ListDevices_SendsRequest_WhenCalled()
    {
        // Act
        await _client.ListDevices(_familyId, CancellationToken.None);

        // Assert
        AssertSent(HttpMethod.Get, $"/api/v1/families/{_familyId}/devices", "devices.list");
    }

    [TestCase(Success, typeof(DevicesListed))]
    [TestCase(BadOther, typeof(ServiceUnavailableError))]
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

    [Test]
    public async Task GetDevice_SendsRequest_WhenCalled()
    {
        // Act
        await _client.GetDevice(_device.Id, CancellationToken.None);

        // Assert
        AssertSent(HttpMethod.Get, $"/api/v1/devices/{_device.Id}", "devices.get");
    }

    [TestCase(Success, typeof(DeviceResponse))]
    [TestCase(BadOther, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(DeviceNotFoundError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task GetDevice_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        Requests<DeviceResponse>().Returns(NewAnswer(answer, _device));

        // Act
        var result = await _client.GetDevice(_device.Id, CancellationToken.None);

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    [Test]
    public async Task ListAccounts_SendsRequest_WhenCalled()
    {
        // Act
        await _client.ListAccounts(_device.Id, CancellationToken.None);

        // Assert
        AssertSent(HttpMethod.Get, $"/api/v1/devices/{_device.Id}/accounts", "accounts.list");
    }

    [TestCase(Success, typeof(AccountsListed))]
    [TestCase(BadOther, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(DeviceNotFoundError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task ListAccounts_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        Requests<IReadOnlyList<DeviceAccountResponse>>().Returns(NewAnswer(answer, _accounts));

        // Act
        var result = await _client.ListAccounts(_device.Id, CancellationToken.None);

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    [Test]
    public async Task ListDevices_ReturnsDevices_WhenApiFindsThem()
    {
        // Act
        var result = await _client.ListDevices(_familyId, CancellationToken.None);

        // Assert
        result.Value.ShouldBeOfType<DevicesListed>().Devices.ShouldBe(_devices);
    }

    [Test]
    public async Task ListAccounts_ReturnsAccounts_WhenApiFindsThem()
    {
        // Act
        var result = await _client.ListAccounts(_device.Id, CancellationToken.None);

        // Assert
        result.Value.ShouldBeOfType<AccountsListed>().Accounts.ShouldBe(_accounts);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task MapAccount_SendsRequest_WhenAccountIsMappedOrUnmapped(bool hasChild)
    {
        // Arrange
        Guid? childId = hasChild ? _childId : null;

        // Act
        await Map(childId);

        // Assert
        var address = $"/api/v1/devices/{_device.Id}/accounts/{_accountId}";
        AssertSent(HttpMethod.Put, address, "accounts.map", new MapAccountRequest(childId));
    }

    [TestCase(Success, typeof(AccountMapped))]
    [TestCase(BadOther, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(MappingNotFoundError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task MapAccount_ReturnsResult_WhenApiAnswers(string answer, Type expected)
    {
        // Arrange
        Writes().Returns(NewAnswer(answer, new NoContent()));

        // Act
        var result = await Map(_childId);

        // Assert
        result.Value.ShouldBeOfType(expected);
    }

    private Task<PreviewPairingResult> Preview() => _client.PreviewPairing(_familyId, Code, CancellationToken.None);

    private Task<ConfirmPairingResult> Confirm() =>
        _client.ConfirmPairing(_familyId, Code, "Den", CancellationToken.None);

    private void AnswerPreview(ApiResponse<PairingPreviewResponse> answer) =>
        Requests<PairingPreviewResponse>().Returns(answer);

    private void AnswerConfirm(ApiResponse<DeviceResponse> answer) => Requests<DeviceResponse>().Returns(answer);

    private Task<ApiResponse<T>> Requests<T>() =>
        _api.Send(Arg.Any<ApiRequest>(), Arg.Any<JsonTypeInfo<T>>(), Arg.Any<CancellationToken>());

    private Task<ApiResponse<NoContent>> Writes() => _api.Send(Arg.Any<ApiRequest>(), Arg.Any<CancellationToken>());

    private Task<MapAccountResult> Map(Guid? childId) =>
        _client.MapAccount(_device.Id, _accountId, childId, CancellationToken.None);

    private void AssertSent(HttpMethod method, string address, string operation, object? body = null)
    {
        var request = _api.ReceivedCalls().ShouldHaveSingleItem().GetArguments()[0].ShouldBeOfType<ApiRequest>();
        request.Method.ShouldBe(method);
        request.Uri.OriginalString.ShouldBe(address);
        request.Operation.ShouldBe(operation);
        request.Content?.Value.ShouldBe(body);
        (request.Content is null).ShouldBe(body is null);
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
