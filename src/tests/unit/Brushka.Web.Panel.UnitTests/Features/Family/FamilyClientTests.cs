using System.Net;
using System.Text.Json.Serialization.Metadata;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.Features.Family;
using NSubstitute.ExceptionExtensions;

namespace Brushka.Web.Panel.UnitTests.Features.Family;

public sealed class FamilyClientTests
{
    private const string Create = nameof(IFamilyClient.CreateFamily);
    private const string Add = nameof(IFamilyClient.AddChild);
    private const string Rename = nameof(IFamilyClient.RenameChild);
    private const string Remove = nameof(IFamilyClient.RemoveChild);
    private const string Find = nameof(IFamilyClient.FindDevices);

    private const string Success = "success";
    private const string Invalid = "400";
    private const string InvalidWithoutTexts = "400 without texts";
    private const string Forbidden = "403";
    private const string EmailNotConfirmed = "403 email";
    private const string NotFound = "404";
    private const string Conflict = "409";
    private const string TooMany = "429";
    private const string LostSession = "lost session";
    private const string Unavailable = "unavailable";

    private static readonly Guid _familyId = Guid.NewGuid();
    private static readonly FamilyChildResponse _child = new(Guid.NewGuid(), "Mia", "old-key");
    private static readonly DeviceResponse _device = new(
        Guid.NewGuid(),
        "Laptop",
        "windows",
        "11",
        "1.0",
        DateTimeOffset.UnixEpoch,
        null
    );

    private IApiClient _api;
    private IParentFamily _parentFamily;
    private FamilyClient _client;

    [SetUp]
    public void CreateClient()
    {
        _api = Substitute.For<IApiClient>();
        _parentFamily = Substitute.For<IParentFamily>();
        _client = new FamilyClient(_api, _parentFamily);
        Answer(Success);
    }

    [Test]
    public async Task CreateFamily_SendsRequest_WhenCalled()
    {
        // Act
        await Call(Create);

        // Assert
        AssertSent(HttpMethod.Post, "/api/v1/families", "families.create");
        SentRequest().Content.ShouldNotBeNull().Value.ShouldBe(new CreateFamilyRequest("Smith", "Asia/Tokyo"));
    }

    [Test]
    public async Task AddChild_SendsRequest_WhenCalled()
    {
        // Act
        await Call(Add);

        // Assert
        AssertSent(HttpMethod.Post, $"/api/v1/families/{_familyId}/children", "children.add");
        SentRequest().Content.ShouldNotBeNull().Value.ShouldBe(new ChildProfileRequest("Max"));
    }

    [Test]
    public async Task RenameChild_KeepsAvatar_WhenCalled()
    {
        // Act
        await Call(Rename);

        // Assert
        AssertSent(HttpMethod.Put, $"/api/v1/families/{_familyId}/children/{_child.Id}", "children.update");
        SentRequest().Content.ShouldNotBeNull().Value.ShouldBe(new ChildProfileRequest("Max", "old-key"));
    }

    [Test]
    public async Task RemoveChild_SendsRequest_WhenCalled()
    {
        // Act
        await Call(Remove);

        // Assert
        AssertSent(HttpMethod.Delete, $"/api/v1/families/{_familyId}/children/{_child.Id}", "children.remove");
        SentRequest().Content.ShouldBeNull();
    }

    [Test]
    public async Task FindDevices_SendsRequest_WhenCalled()
    {
        // Act
        await Call(Find);

        // Assert
        AssertSent(HttpMethod.Get, $"/api/v1/families/{_familyId}/devices", "devices.list");
        SentRequest().Content.ShouldBeNull();
    }

    [TestCase(Success, typeof(FamilyResponse))]
    [TestCase(Invalid, typeof(InvalidInputError))]
    [TestCase(InvalidWithoutTexts, typeof(ServiceUnavailableError))]
    [TestCase(EmailNotConfirmed, typeof(EmailNotConfirmedError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(ServiceUnavailableError))]
    [TestCase(Conflict, typeof(FamilyExistsError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task CreateFamily_ReturnsResult_WhenApiAnswers(string answer, Type expected) =>
        await AssertResult(Create, answer, expected);

    [TestCase(Success, typeof(ChildProfileResponse))]
    [TestCase(Invalid, typeof(InvalidInputError))]
    [TestCase(InvalidWithoutTexts, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(FamilyNotFoundError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task AddChild_ReturnsResult_WhenApiAnswers(string answer, Type expected) =>
        await AssertResult(Add, answer, expected);

    [TestCase(Success, typeof(ChildProfileResponse))]
    [TestCase(Invalid, typeof(InvalidInputError))]
    [TestCase(InvalidWithoutTexts, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(ChildNotFoundError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task RenameChild_ReturnsResult_WhenApiAnswers(string answer, Type expected) =>
        await AssertResult(Rename, answer, expected);

    [TestCase(Success, typeof(ChildRemoved))]
    [TestCase(NotFound, typeof(ChildRemoved))]
    [TestCase(Invalid, typeof(ServiceUnavailableError))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task RemoveChild_ReturnsResult_WhenApiAnswers(string answer, Type expected) =>
        await AssertResult(Remove, answer, expected);

    [TestCase(Success, typeof(DevicesFound))]
    [TestCase(Forbidden, typeof(ServiceUnavailableError))]
    [TestCase(NotFound, typeof(ServiceUnavailableError))]
    [TestCase(TooMany, typeof(ServiceUnavailableError))]
    [TestCase(LostSession, typeof(SessionLostError))]
    [TestCase(Unavailable, typeof(ServiceUnavailableError))]
    public async Task FindDevices_ReturnsResult_WhenApiAnswers(string answer, Type expected) =>
        await AssertResult(Find, answer, expected);

    [Test]
    public async Task FindDevices_ReturnsNoDevices_WhenListIsEmpty()
    {
        // Arrange
        Requests<IReadOnlyList<DeviceResponse>>().Returns(new ApiReplied<IReadOnlyList<DeviceResponse>>([]));

        // Act
        var result = await Call(Find);

        // Assert
        result.ShouldBeOfType<NoDevicesYet>();
    }

    [TestCase(Create)]
    [TestCase(Add)]
    [TestCase(Rename)]
    public async Task Write_ReturnsAllTexts_WhenApiRefusesInput(string method)
    {
        // Arrange
        Answer(Invalid);

        // Act
        var result = await Call(method);

        // Assert
        result.ShouldBeOfType<InvalidInputError>().Messages.ShouldBe(["Bad zone.", "Too long.", "Bad character."]);
    }

    [Test]
    public async Task Write_ReportsChange_WhenRequestEnds(
        [Values(Create, Add, Rename, Remove)] string method,
        [Values(Success, Invalid, Unavailable)] string answer
    )
    {
        // Arrange
        Answer(answer);

        // Act
        await Call(method);

        // Assert
        _parentFamily.Received(1).ReportChange();
    }

    [TestCase(Create)]
    [TestCase(Add)]
    [TestCase(Rename)]
    [TestCase(Remove)]
    public async Task Write_ReportsChange_WhenRequestIsCancelled(string method)
    {
        // Arrange
        Requests<FamilyResponse>().ThrowsAsync<OperationCanceledException>();
        Requests<ChildProfileResponse>().ThrowsAsync<OperationCanceledException>();
        RequestsWithoutContent().ThrowsAsync<OperationCanceledException>();

        // Act and Assert
        await Should.ThrowAsync<OperationCanceledException>(() => Call(method));
        _parentFamily.Received(1).ReportChange();
    }

    [Test]
    public async Task FindDevices_ReportsNoChange_WhenCalled()
    {
        // Act
        await Call(Find);

        // Assert
        _parentFamily.DidNotReceive().ReportChange();
    }

    private async Task AssertResult(string method, string answer, Type expected)
    {
        // Arrange
        Answer(answer);

        // Act
        var result = await Call(method);

        // Assert
        result.ShouldBeOfType(expected);
    }

    private async Task<object?> Call(string method)
    {
        switch (method)
        {
            case Create:
                var created = await _client.CreateFamily("Smith", "Asia/Tokyo", CancellationToken.None);
                return created.Value;
            case Add:
                var added = await _client.AddChild(_familyId, "Max", CancellationToken.None);
                return added.Value;
            case Rename:
                var renamed = await _client.RenameChild(_familyId, _child, "Max", CancellationToken.None);
                return renamed.Value;
            case Remove:
                var removed = await _client.RemoveChild(_familyId, _child.Id, CancellationToken.None);
                return removed.Value;
            case Find:
                var found = await _client.FindDevices(_familyId, CancellationToken.None);
                return found.Value;
            default:
                throw new ArgumentOutOfRangeException(nameof(method), method, "Unknown method.");
        }
    }

    private void Answer(string answer)
    {
        Requests<FamilyResponse>().Returns(NewAnswer(answer, new FamilyResponse(_familyId, "Smith", "UTC", [], [])));
        Requests<ChildProfileResponse>().Returns(NewAnswer(answer, new ChildProfileResponse(_child.Id, "Max", null)));
        Requests<IReadOnlyList<DeviceResponse>>().Returns(NewAnswer<IReadOnlyList<DeviceResponse>>(answer, [_device]));
        RequestsWithoutContent().Returns(NewAnswer(answer, new NoContent()));
    }

    private Task<ApiResponse<T>> Requests<T>() =>
        _api.Send(Arg.Any<ApiRequest>(), Arg.Any<JsonTypeInfo<T>>(), Arg.Any<CancellationToken>());

    private Task<ApiResponse<NoContent>> RequestsWithoutContent() =>
        _api.Send(Arg.Any<ApiRequest>(), Arg.Any<CancellationToken>());

    private void AssertSent(HttpMethod method, string address, string operation)
    {
        var request = SentRequest();
        request.Method.ShouldBe(method);
        request.Uri.OriginalString.ShouldBe(address);
        request.Operation.ShouldBe(operation);
    }

    private ApiRequest SentRequest() =>
        _api.ReceivedCalls().ShouldHaveSingleItem().GetArguments()[0].ShouldBeOfType<ApiRequest>();

    private static ApiResponse<T> NewAnswer<T>(string answer, T content) =>
        answer switch
        {
            Success => new ApiReplied<T>(content),
            Invalid => new RequestRefusedError(HttpStatusCode.BadRequest, null) { FieldErrors = NewFieldErrors() },
            InvalidWithoutTexts => new RequestRefusedError(HttpStatusCode.BadRequest, null),
            Forbidden => new RequestRefusedError(HttpStatusCode.Forbidden, "parent-account-required"),
            EmailNotConfirmed => new RequestRefusedError(HttpStatusCode.Forbidden, "email-verification-required"),
            NotFound => new RequestRefusedError(HttpStatusCode.NotFound, null),
            Conflict => new RequestRefusedError(HttpStatusCode.Conflict, null),
            TooMany => new RequestRefusedError(HttpStatusCode.TooManyRequests, null),
            LostSession => new SessionLostError(),
            Unavailable => new ServiceUnavailableError(),
            _ => throw new ArgumentOutOfRangeException(nameof(answer), answer, "Unknown answer."),
        };

    private static Dictionary<string, IReadOnlyList<string>> NewFieldErrors() =>
        new() { [string.Empty] = ["Bad zone."], ["name"] = ["Too long.", "Bad character."] };
}
