using System.Net;
using Brushka.Shared.Contracts.Identity.Parents;
using Brushka.Shared.Contracts.Panel;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.Session;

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
        AnswerUser(new ApiContent<SignedInParentResponse>(new SignedInParentResponse("Anna")));
        AnswerParent(new ApiContent<ParentResponse>(new ParentResponse(Guid.NewGuid(), true, "Anna")));
    }

    [TestCase("Anna")]
    [TestCase(null)]
    public async Task Start_SignsIn_WhenBothCallsSucceed(string? name)
    {
        // Arrange
        AnswerUser(new ApiContent<SignedInParentResponse>(new SignedInParentResponse(name)));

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
    public async Task Start_ShowsUnavailable_WhenUserIsNotAnswered([Values] bool refused)
    {
        // Arrange
        AnswerUser(refused ? _refusal : new ServiceUnavailableError());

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
    public async Task Start_ShowsUnavailable_WhenAccountIsNotAnswered([Values] bool refused)
    {
        // Arrange
        AnswerParent(refused ? _refusal : new ServiceUnavailableError());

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
    public async Task Start_StaysStarting_WhenAccountIsNotReady()
    {
        // Arrange
        var account = new TaskCompletionSource<ApiAnswer<ParentResponse>>();
        _api.Post<ParentResponse>(ParentsPath, Arg.Any<CancellationToken>()).Returns(account.Task);

        // Act
        var start = _starter.Start(CancellationToken.None);

        // Assert
        _state.Status.ShouldBe(new SessionStarting());
        account.SetResult(new ServiceUnavailableError());
        await start;
    }

    private void AnswerUser(ApiAnswer<SignedInParentResponse> answer) =>
        _api.Get<SignedInParentResponse>(UserPath, Arg.Any<CancellationToken>()).Returns(answer);

    private void AnswerParent(ApiAnswer<ParentResponse> answer) =>
        _api.Post<ParentResponse>(ParentsPath, Arg.Any<CancellationToken>()).Returns(answer);

    private async Task AssertNoAccountRequest() =>
        await _api.DidNotReceive().Post<ParentResponse>(Arg.Any<string>(), Arg.Any<CancellationToken>());
}
