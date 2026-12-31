using System.Net;
using System.Text.Json.Serialization.Metadata;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;
using Brushka.Web.Panel.UnitTests.Api;

namespace Brushka.Web.Panel.UnitTests.CurrentFamily;

public sealed class ParentFamilyTests
{
    private const string ListRequest = "list";
    private const string FamilyRequest = "family";
    private const string Unavailable = "unavailable";
    private const string LostSession = "lost session";
    private const string Forbidden = "403";
    private const string NotFound = "404";

    private static readonly Guid _familyId = Guid.NewGuid();
    private static readonly FamilyResponse _family = NewFamily("Old name");
    private static readonly FamilyResponse _changedFamily = NewFamily("New name");

    private IApiClient _api;
    private ParentFamily _parentFamily;

    [SetUp]
    public void CreateParentFamily()
    {
        _api = Substitute.For<IApiClient>();
        _parentFamily = new ParentFamily(_api);
        RequestList().Returns(ListOf(_familyId));
        RequestFamily().Returns(Content(_family));
    }

    [Test]
    public async Task Get_ReturnsFamily_WhenParentHasOne()
    {
        // Act
        var result = await Get();

        // Assert
        var family = result.Value.ShouldBeOfType<FamilyResponse>();
        family.ShouldBe(_family);
        family.Children.ShouldHaveSingleItem().DisplayName.ShouldBe("Boris");
    }

    [Test]
    public async Task Get_ReturnsFirstFamily_WhenListHasSeveral()
    {
        // Arrange
        RequestList().Returns(ListOf(_familyId, Guid.NewGuid()));

        // Act
        var result = await Get();

        // Assert
        result.Value.ShouldBe(_family);
    }

    [Test]
    public async Task Get_ReturnsNoFamilyYet_WhenListIsEmpty()
    {
        // Arrange
        RequestList().Returns(ListOf());

        // Act
        var result = await Get();

        // Assert
        result.Value.ShouldBeOfType<NoFamilyYet>();
        await _api.DidNotReceive()
            .Send(Arg.Any<ApiRequest>(), Arg.Any<JsonTypeInfo<FamilyResponse>>(), Arg.Any<CancellationToken>());
    }

    [TestCase(ListRequest)]
    [TestCase(FamilyRequest)]
    public async Task Get_ReturnsLostSession_WhenSessionIsLost(string request)
    {
        // Arrange
        FailOnce(request, LostSession);

        // Act
        var result = await Get();

        // Assert
        result.Value.ShouldBeOfType<SessionLostError>();
    }

    [TestCase(ListRequest)]
    [TestCase(FamilyRequest)]
    public async Task Get_ReturnsUnavailable_WhenRequestFails(string request)
    {
        // Arrange
        FailOnce(request, Unavailable);

        // Act
        var result = await Get();

        // Assert
        result.Value.ShouldBeOfType<ServiceUnavailableError>();
    }

    [TestCase(ListRequest, Forbidden)]
    [TestCase(FamilyRequest, NotFound)]
    public async Task Get_ReturnsUnavailable_WhenRequestIsRefused(string request, string refusal)
    {
        // Arrange
        FailOnce(request, refusal);

        // Act
        var result = await Get();

        // Assert
        result.Value.ShouldBeOfType<ServiceUnavailableError>();
    }

    [TestCase(ListRequest, Unavailable)]
    [TestCase(ListRequest, LostSession)]
    [TestCase(FamilyRequest, NotFound)]
    public async Task Get_LoadsFromTheListAgain_WhenLastLoadFailed(string request, string failure)
    {
        // Arrange
        FailOnce(request, failure);
        await Get();

        // Act
        var result = await Get();

        // Assert
        result.Value.ShouldBe(_family);
        await AssertLoads(2);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task Get_LoadsOnce_WhenCalledAgain(bool hasFamily)
    {
        // Arrange
        RequestList().Returns(hasFamily ? ListOf(_familyId) : ListOf());
        var first = await Get();

        // Act
        var second = await Get();

        // Assert
        second.Value.ShouldBe(first.Value);
        await AssertLoads(1);
    }

    [Test]
    public async Task Get_SharesLoad_WhenCallersAskTogether()
    {
        // Arrange
        var list = NewPendingList();
        RequestList().Returns(list.Task);
        var first = Get();
        var second = Get();

        // Act
        list.SetResult(ListOf(_familyId));
        var results = await Task.WhenAll(first, second);

        // Assert
        results.Select(result => result.Value).ShouldBe([_family, _family]);
        await AssertLoads(1);
    }

    [Test]
    public async Task Get_Throws_WhenCallerCancels()
    {
        // Arrange
        RequestList().Returns(NewPendingList().Task);
        using var cancellation = new CancellationTokenSource();
        var left = _parentFamily.Get(cancellation.Token);

        // Act and Assert
        await cancellation.CancelAsync();
        await Should.ThrowAsync<OperationCanceledException>(() => left);
    }

    [Test]
    public async Task Get_AnswersOthers_WhenOneCallerCancels()
    {
        // Arrange
        var list = NewPendingList();
        RequestList().Returns(list.Task);
        using var cancellation = new CancellationTokenSource();
        _ = _parentFamily.Get(cancellation.Token);
        var waiting = Get();

        // Act
        await cancellation.CancelAsync();
        list.SetResult(ListOf(_familyId));
        var result = await waiting;

        // Assert
        result.Value.ShouldBe(_family);
        await _api.Received(1)
            .Send(
                Arg.Any<ApiRequest>(),
                Arg.Any<JsonTypeInfo<IReadOnlyList<FamilySummaryResponse>>>(),
                Arg.Is<CancellationToken>(token => !token.IsCancellationRequested)
            );
    }

    [Test]
    public async Task Get_LoadsAgain_WhenLoadFailedAfterCallerLeft()
    {
        // Arrange
        var list = NewPendingList();
        RequestList().Returns(list.Task, Task.FromResult(ListOf(_familyId)));
        using var cancellation = new CancellationTokenSource();
        _ = _parentFamily.Get(cancellation.Token);
        await cancellation.CancelAsync();
        list.SetResult(new ServiceUnavailableError());

        // Act
        var result = await Get();

        // Assert
        result.Value.ShouldBe(_family);
        await AssertLoads(2);
    }

    [TestCase(true)]
    [TestCase(false)]
    public async Task ReportChange_MakesNextCallLoad_WhenFamilyIsKept(bool hadFamily)
    {
        // Arrange
        RequestList().Returns(hadFamily ? ListOf(_familyId) : ListOf(), ListOf(_familyId));
        await Get();
        RequestFamily().Returns(Content(_changedFamily));

        // Act
        _parentFamily.ReportChange();
        var result = await Get();

        // Assert
        result.Value.ShouldBe(_changedFamily);
    }

    [Test]
    public async Task ReportChange_HidesOldFamily_WhenReloadFails()
    {
        // Arrange
        await Get();
        RequestList().Returns(new ServiceUnavailableError());

        // Act
        _parentFamily.ReportChange();
        var result = await Get();

        // Assert
        result.Value.ShouldBeOfType<ServiceUnavailableError>();
    }

    [TestCase(1)]
    [TestCase(2)]
    public async Task ReportChange_DropsRunningLoad_WhenCalledDuringIt(int reports)
    {
        // Arrange
        var old = new TaskCompletionSource<ApiResponse<FamilyResponse>>();
        RequestFamily().Returns(old.Task, Task.FromResult(Content(_changedFamily)));
        var running = Get();

        // Act
        for (var report = 0; report < reports; report++)
            _parentFamily.ReportChange();
        old.SetResult(Content(_family));
        var oldResult = await running;
        var result = await Get();

        // Assert
        oldResult.Value.ShouldBe(_family);
        result.Value.ShouldBe(_changedFamily);
    }

    [Test]
    public async Task ReportChange_KeepsNewFamily_WhenOldLoadEndsLast()
    {
        // Arrange
        var old = new TaskCompletionSource<ApiResponse<FamilyResponse>>();
        RequestFamily().Returns(old.Task, Task.FromResult(Content(_changedFamily)));
        var running = Get();

        // Act
        _parentFamily.ReportChange();
        await Get();
        old.SetResult(Content(_family));
        await running;
        var result = await Get();

        // Assert
        result.Value.ShouldBe(_changedFamily);
        await AssertLoads(2);
    }

    private Task<ParentFamilyResult> Get() => _parentFamily.Get(CancellationToken.None);

    private Task<ApiResponse<IReadOnlyList<FamilySummaryResponse>>> RequestList() =>
        _api.Send(
            ApiRequests.Matching(HttpMethod.Get, "/api/v1/families", "families.list"),
            Arg.Any<JsonTypeInfo<IReadOnlyList<FamilySummaryResponse>>>(),
            Arg.Any<CancellationToken>()
        );

    private Task<ApiResponse<FamilyResponse>> RequestFamily() =>
        _api.Send(
            ApiRequests.Matching(HttpMethod.Get, $"/api/v1/families/{_familyId}", "families.get"),
            Arg.Any<JsonTypeInfo<FamilyResponse>>(),
            Arg.Any<CancellationToken>()
        );

    private void FailOnce(string request, string failure)
    {
        switch (request)
        {
            case ListRequest:
                RequestList().Returns(Failed<IReadOnlyList<FamilySummaryResponse>>(failure), ListOf(_familyId));
                break;
            case FamilyRequest:
                RequestFamily().Returns(Failed<FamilyResponse>(failure), Content(_family));
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(request), request, "Unknown request.");
        }
    }

    private async Task AssertLoads(int count) =>
        await _api.Received(count)
            .Send(
                Arg.Any<ApiRequest>(),
                Arg.Any<JsonTypeInfo<IReadOnlyList<FamilySummaryResponse>>>(),
                Arg.Any<CancellationToken>()
            );

    private static ApiResponse<T> Failed<T>(string failure) =>
        failure switch
        {
            LostSession => new SessionLostError(),
            Forbidden => new RequestRefusedError(HttpStatusCode.Forbidden, null),
            NotFound => new RequestRefusedError(HttpStatusCode.NotFound, null),
            Unavailable => new ServiceUnavailableError(),
            _ => throw new ArgumentOutOfRangeException(nameof(failure), failure, "Unknown failure."),
        };

    private static TaskCompletionSource<ApiResponse<IReadOnlyList<FamilySummaryResponse>>> NewPendingList() => new();

    private static ApiResponse<IReadOnlyList<FamilySummaryResponse>> ListOf(params IEnumerable<Guid> ids) =>
        new ApiReplied<IReadOnlyList<FamilySummaryResponse>>([
            .. ids.Select(id => new FamilySummaryResponse(id, "Family", "Owner")),
        ]);

    private static ApiResponse<FamilyResponse> Content(FamilyResponse family) => new ApiReplied<FamilyResponse>(family);

    private static FamilyResponse NewFamily(string name) =>
        new(_familyId, name, "Europe/Berlin", [], [new FamilyChildResponse(Guid.NewGuid(), "Boris")]);
}
