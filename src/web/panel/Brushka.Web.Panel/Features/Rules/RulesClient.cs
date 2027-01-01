using System.Diagnostics;
using System.Net;
using Brushka.Shared.Contracts.Devices;
using Brushka.Shared.Contracts.Policies;
using Brushka.Shared.Contracts.Usage;
using Brushka.Web.Panel.Api;
using Brushka.Web.Panel.CurrentFamily;

namespace Brushka.Web.Panel.Features.Rules;

internal sealed class RulesClient : IRulesClient
{
    private const string ChildrenPath = "/api/v1/children";

    private readonly IApiClient _api;

    public RulesClient(IApiClient api)
    {
        _api = api;
    }

    public async Task<GetPolicyResult> GetPolicy(Guid childId, CancellationToken cancellationToken)
    {
        var request = ApiRequest.Create(HttpMethod.Get, PolicyPath(childId), "policies.get");
        var answer = await _api.Send(request, PanelJsonContext.Default.ChildPolicyResponse, cancellationToken);
        return answer switch
        {
            ApiReplied<ChildPolicyResponse> { ETag: { } tag } policy => new PolicyRead(policy.Value, tag),
            // Without a tag nothing could be saved.
            ApiReplied<ChildPolicyResponse> => new ServiceUnavailableError(),
            RequestRefusedError { Status: HttpStatusCode.NotFound } => new ChildNotFoundError(),
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    public async Task<SavePolicyResult> SavePolicy(
        Guid childId,
        ChildPolicyRequest policy,
        string tag,
        CancellationToken cancellationToken
    )
    {
        var request = ApiRequest.Create(HttpMethod.Put, PolicyPath(childId), "policies.save") with
        {
            Content = ApiContent.Json(policy, PanelJsonContext.Default.ChildPolicyRequest),
            IfMatch = tag,
        };
        var answer = await _api.Send(request, cancellationToken);
        return answer switch
        {
            ApiReplied<NoContent> => new PolicySaved(),
            RequestRefusedError refusal => TranslateSaveRefusal(refusal),
            SessionLostError lost => lost,
            ServiceUnavailableError unavailable => unavailable,
            null => throw new UnreachableException(),
        };
    }

    public async Task<GetStatusResult> GetStatus(Guid childId, CancellationToken cancellationToken)
    {
        var request = ApiRequest.Create(HttpMethod.Get, $"{ChildrenPath}/{childId}/status", "children.status");
        var answer = await _api.Send(request, PanelJsonContext.Default.ChildStatusResponse, cancellationToken);
        return answer switch
        {
            ApiReplied<ChildStatusResponse> status => status.Value,
            RequestRefusedError { Status: HttpStatusCode.NotFound } => new ChildNotFoundError(),
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    public async Task<ListDevicesResult> ListDevices(Guid familyId, CancellationToken cancellationToken)
    {
        var request = ApiRequest.Create(HttpMethod.Get, FamilyApiPaths.Devices(familyId), "devices.list");
        var answer = await _api.Send(request, PanelJsonContext.Default.IReadOnlyListDeviceResponse, cancellationToken);
        return answer switch
        {
            ApiReplied<IReadOnlyList<DeviceResponse>> devices => new DevicesListed(devices.Value),
            SessionLostError lost => lost,
            ServiceUnavailableError or RequestRefusedError => new ServiceUnavailableError(),
            null => throw new UnreachableException(),
        };
    }

    private static string PolicyPath(Guid childId) => $"{ChildrenPath}/{childId}/policy";

    private static SavePolicyResult TranslateSaveRefusal(RequestRefusedError refusal) =>
        refusal switch
        {
            { Status: HttpStatusCode.PreconditionFailed } => new PolicyChangedError(),
            { Status: HttpStatusCode.NotFound } => new ChildNotFoundError(),
            { Status: HttpStatusCode.BadRequest, FieldErrors.Count: > 0 } => new InvalidInputError([
                .. refusal.FieldErrors.Values.SelectMany(texts => texts),
            ]),
            _ => new ServiceUnavailableError(),
        };
}
