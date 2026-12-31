using System.Net;
using System.Text.Json.Serialization.Metadata;
using Brushka.Shared.Contracts.Identity.Parents;
using Brushka.Shared.Contracts.Panel;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Session;
using Brushka.Web.Panel.UnitTests.Api;

namespace Brushka.Web.Panel.UnitTests.Session;

public sealed class SessionStarterTests
{
    private const string UserPath = "/auth/user";
    private const string ParentsPath = "/api/v1/parents";

    private static readonly RequestRefusedError _refusal = new(HttpStatusCode.Forbidden, null);

    private IApiClient _api;
    private SessionState _state;
    private SessionStarter _starter;

    [SetUp]
    public void CreateStarter()
    {
        _api = Substitute.For<IApiClient>();
        _state = new SessionState();
        _starter = new SessionStarter(_api, _state);
        AnswerUser(new ApiReplied<SignedInParentResponse>(new SignedInParentResponse("Anna")));
        AnswerParent(new ApiReplied<ParentResponse>(new ParentResponse(Guid.NewGuid(), true, "Anna")));
    }

    [TestCase("Anna")]
    [TestCase(null)]
    public async Task Start_SignsIn_WhenBothCallsSucceed(string? name)
    {
        // Arrange
        AnswerUser(new ApiReplied<SignedInParentResponse>(new SignedInParentResponse(name)));

        // Act
        await _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new SignedIn(name));
    }

    [Test]
    public async Task Start_ShowsSignedOut_WhenThereIsNoSession()
    {
        // Arrange
        AnswerUser(new SessionLostError());

        // Act
        await _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new SignedOut());
        await AssertNoAccountRequest();
    }

    [Test]
    public async Task Start_ShowsUnavailable_WhenUserRequestIsRefused()
    {
        // Arrange
        AnswerUser(_refusal);

        // Act
        await _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new ServiceUnavailable());
        await AssertNoAccountRequest();
    }

    [Test]
    public async Task Start_ShowsUnavailable_WhenUserRequestFails()
    {
        // Arrange
        AnswerUser(new ServiceUnavailableError());

        // Act
        await _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new ServiceUnavailable());
        await AssertNoAccountRequest();
    }

    [Test]
    public async Task Start_EndsSession_WhenAccountRequestLosesIt()
    {
        // Arrange
        AnswerParent(new SessionLostError());

        // Act
        await _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new SessionEnded());
    }

    [Test]
    public async Task Start_ShowsUnavailable_WhenAccountRequestIsRefused()
    {
        // Arrange
        AnswerParent(_refusal);

        // Act
        await _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new ServiceUnavailable());
    }

    [Test]
    public async Task Start_ShowsUnavailable_WhenAccountRequestFails()
    {
        // Arrange
        AnswerParent(new ServiceUnavailableError());

        // Act
        await _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new ServiceUnavailable());
    }

    [Test]
    public async Task Start_ShowsStarting_WhenRepeated()
    {
        // Arrange
        _state.Set(new ServiceUnavailable());
        List<SessionStatus> statuses = [];
        _state.Changed += (_, _) => statuses.Add(_state.Status);

        // Act
        await _starter.Start(CancellationToken.None);

        // Assert
        statuses.ShouldBe([new SessionStarting(), new SignedIn("Anna")]);
    }

    [Test]
    public void Start_StaysStarting_WhenAccountIsNotReady()
    {
        // Arrange
        var account = new TaskCompletionSource<ApiResponse<ParentResponse>>();
        _api.Send(AccountRequest(), Arg.Any<JsonTypeInfo<ParentResponse>>(), Arg.Any<CancellationToken>())
            .Returns(account.Task);

        // Act
        _ = _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new SessionStarting());
    }

    private void AnswerUser(ApiResponse<SignedInParentResponse> answer) =>
        _api.Send(UserRequest(), Arg.Any<JsonTypeInfo<SignedInParentResponse>>(), Arg.Any<CancellationToken>())
            .Returns(answer);

    private void AnswerParent(ApiResponse<ParentResponse> answer) =>
        _api.Send(AccountRequest(), Arg.Any<JsonTypeInfo<ParentResponse>>(), Arg.Any<CancellationToken>())
            .Returns(answer);

    private async Task AssertNoAccountRequest() =>
        await _api.DidNotReceive()
            .Send(Arg.Any<ApiRequest>(), Arg.Any<JsonTypeInfo<ParentResponse>>(), Arg.Any<CancellationToken>());

    private static ApiRequest UserRequest() => ApiRequests.Matching(HttpMethod.Get, UserPath, "session.user");

    private static ApiRequest AccountRequest() =>
        ApiRequests.Matching(HttpMethod.Post, ParentsPath, "parents.register");
}
