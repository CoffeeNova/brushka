using System.Diagnostics;
using System.Net;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Families;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;

namespace Brushka.Web.Panel.Features.Family;

internal sealed class FamilyClient : IFamilyClient
{
    private const string FamiliesPath = "/api/v1/families";
    private const string EmailVerificationRequired = "email-verification-required";

    private readonly IApiClient _api;
    private readonly IParentFamily _parentFamily;

    public FamilyClient(IApiClient api, IParentFamily parentFamily)
    {
        _api = api;
        _parentFamily = parentFamily;
    }

    public async Task<CreateFamilyResult> CreateFamily(
        string name,
        string timeZone,
        CancellationToken cancellationToken
    )
    {
        var body = new CreateFamilyRequest(name, timeZone);
        var request = ApiRequest.Create(HttpMethod.Post, FamiliesPath, "families.create") with
        {
            Content = ApiContent.Json(body, PanelJsonContext.Default.CreateFamilyRequest),
        };
        var answer = await Write(() => _api.Send(request, PanelJsonContext.Default.FamilyResponse, cancellationToken));
        return answer switch
        {
            ApiReplied<FamilyResponse> family => family.Value,
            RequestRefusedError refusal => TranslateCreateRefusal(refusal),
            SessionLostError lost => lost,
            ServiceUnavailableError unavailable => unavailable,
            null => throw new UnreachableException(),
        };
    }

    public async Task<AddChildResult> AddChild(Guid familyId, string name, CancellationToken cancellationToken)
    {
        var request = ApiRequest.Create(HttpMethod.Post, ChildrenPath(familyId), "children.add") with
        {
            Content = ProfileContent(new ChildProfileRequest(name)),
        };
        var answer = await Write(() =>
            _api.Send(request, PanelJsonContext.Default.ChildProfileResponse, cancellationToken)
        );
        return answer switch
        {
            ApiReplied<ChildProfileResponse> child => child.Value,
            RequestRefusedError { Status: HttpStatusCode.NotFound } => new FamilyNotFoundError(),
            RequestRefusedError refusal when InvalidInput(refusal) is { } invalid => invalid,
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    public async Task<RenameChildResult> RenameChild(
        Guid familyId,
        FamilyChildResponse child,
        string name,
        CancellationToken cancellationToken
    )
    {
        var request = ApiRequest.Create(HttpMethod.Put, ChildPath(familyId, child.Id), "children.update") with
        {
            // The API replaces the whole profile, so a missing avatar would delete the stored one.
            Content = ProfileContent(new ChildProfileRequest(name, child.Avatar)),
        };
        var answer = await Write(() =>
            _api.Send(request, PanelJsonContext.Default.ChildProfileResponse, cancellationToken)
        );
        return answer switch
        {
            ApiReplied<ChildProfileResponse> renamed => renamed.Value,
            RequestRefusedError { Status: HttpStatusCode.NotFound } => new ChildNotFoundError(),
            RequestRefusedError refusal when InvalidInput(refusal) is { } invalid => invalid,
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    public async Task<RemoveChildResult> RemoveChild(Guid familyId, Guid childId, CancellationToken cancellationToken)
    {
        var request = ApiRequest.Create(HttpMethod.Delete, ChildPath(familyId, childId), "children.remove");
        var answer = await Write(() => _api.Send(request, cancellationToken));
        return answer switch
        {
            ApiReplied<NoContent> or RequestRefusedError { Status: HttpStatusCode.NotFound } => new ChildRemoved(),
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    public async Task<DevicePresenceResult> FindDevices(Guid familyId, CancellationToken cancellationToken)
    {
        var request = ApiRequest.Create(HttpMethod.Get, $"{FamiliesPath}/{familyId}/devices", "devices.list");
        var answer = await _api.Send(request, PanelJsonContext.Default.IReadOnlyListDeviceResponse, cancellationToken);
        return answer switch
        {
            ApiReplied<IReadOnlyList<DeviceResponse>> { Value.Count: 0 } => new NoDevicesYet(),
            ApiReplied<IReadOnlyList<DeviceResponse>> => new DevicesFound(),
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    private async Task<ApiResponse<T>> Write<T>(Func<Task<ApiResponse<T>>> send)
    {
        try
        {
            return await send();
        }
        finally
        {
            _parentFamily.ReportChange();
        }
    }

    private static CreateFamilyResult TranslateCreateRefusal(RequestRefusedError refusal) =>
        refusal switch
        {
            { Status: HttpStatusCode.Conflict } => new FamilyExistsError(),
            { Status: HttpStatusCode.Forbidden, ProblemType: EmailVerificationRequired } =>
                new EmailNotConfirmedError(),
            _ when InvalidInput(refusal) is { } invalid => invalid,
            _ => new ServiceUnavailableError(),
        };

    // Null when the refusal has no text that the parent could act on.
    private static InvalidInputError? InvalidInput(RequestRefusedError refusal) =>
        refusal is { Status: HttpStatusCode.BadRequest, FieldErrors.Count: > 0 }
            ? new InvalidInputError([.. refusal.FieldErrors.Values.SelectMany(texts => texts)])
            : null;

    private static ApiContent ProfileContent(ChildProfileRequest profile) =>
        ApiContent.Json(profile, PanelJsonContext.Default.ChildProfileRequest);

    private static string ChildrenPath(Guid familyId) => $"{FamiliesPath}/{familyId}/children";

    private static string ChildPath(Guid familyId, Guid childId) => $"{ChildrenPath(familyId)}/{childId}";
}
