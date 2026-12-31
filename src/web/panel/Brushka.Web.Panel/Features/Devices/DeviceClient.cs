using System.Diagnostics;
using System.Net;
using System.Text.Json;
using Brushka.Shared.Contracts.Devices;
using Brushka.Web.Panel.Api;

namespace Brushka.Web.Panel.Features.Devices;

internal sealed class DeviceClient : IDeviceClient
{
    private const string PairingsPath = "/api/v1/devices/pairings";
    private const string UserCodeField = "userCode";
    private const string NameField = "name";
    private const string RemainingAttempts = "remainingAttempts";
    private const string EmailVerificationRequired = "email-verification-required";

    private readonly IApiClient _api;

    public DeviceClient(IApiClient api)
    {
        _api = api;
    }

    public async Task<PreviewPairingResult> PreviewPairing(
        Guid familyId,
        string code,
        CancellationToken cancellationToken
    )
    {
        var body = new PairingPreviewRequest(familyId, code);
        var request = ApiRequest.Create(HttpMethod.Post, $"{PairingsPath}/preview", "pairings.preview") with
        {
            Content = ApiContent.Json(body, PanelJsonContext.Default.PairingPreviewRequest),
        };
        var answer = await _api.Send(request, PanelJsonContext.Default.PairingPreviewResponse, cancellationToken);
        return answer switch
        {
            ApiReplied<PairingPreviewResponse> preview => preview.Value,
            RequestRefusedError refusal => TranslatePreviewRefusal(refusal),
            SessionLostError lost => lost,
            ServiceUnavailableError unavailable => unavailable,
            null => throw new UnreachableException(),
        };
    }

    public async Task<ConfirmPairingResult> ConfirmPairing(
        Guid familyId,
        string code,
        string name,
        CancellationToken cancellationToken
    )
    {
        var body = new ConfirmPairingRequest(familyId, code, name);
        var request = ApiRequest.Create(HttpMethod.Post, PairingsPath, "pairings.confirm") with
        {
            Content = ApiContent.Json(body, PanelJsonContext.Default.ConfirmPairingRequest),
        };
        var answer = await _api.Send(request, PanelJsonContext.Default.DeviceResponse, cancellationToken);
        return answer switch
        {
            ApiReplied<DeviceResponse> device => device.Value,
            RequestRefusedError refusal => TranslateConfirmRefusal(refusal),
            SessionLostError lost => lost,
            ServiceUnavailableError unavailable => TranslateUnavailable(unavailable),
            null => throw new UnreachableException(),
        };
    }

    private static PreviewPairingResult TranslatePreviewRefusal(RequestRefusedError refusal) =>
        refusal switch
        {
            { Status: HttpStatusCode.BadRequest } when RefusesCode(refusal) => new CodeRefusedError(),
            { Status: HttpStatusCode.NotFound } => new FamilyNotFoundError(),
            { Status: HttpStatusCode.TooManyRequests } => new TooManyRequestsError(),
            { Status: HttpStatusCode.Forbidden, ProblemType: EmailVerificationRequired } =>
                new EmailNotConfirmedError(),
            _ => new ServiceUnavailableError(),
        };

    private static ConfirmPairingResult TranslateConfirmRefusal(RequestRefusedError refusal) =>
        refusal switch
        {
            { Status: HttpStatusCode.BadRequest } when RefusesCode(refusal) => new CodeRefusedError(),
            { Status: HttpStatusCode.BadRequest } when refusal.FieldErrors.TryGetValue(NameField, out var texts) =>
                new NameRefusedError(texts),
            { Status: HttpStatusCode.NotFound } => new FamilyNotFoundError(),
            { Status: HttpStatusCode.TooManyRequests } => new TooManyRequestsError(),
            { Status: HttpStatusCode.Forbidden, ProblemType: EmailVerificationRequired } =>
                new EmailNotConfirmedError(),
            _ => new ServiceUnavailableError(),
        };

    // The number is missing when the panel host or a proxy answered instead of the API.
    private static ConfirmPairingResult TranslateUnavailable(ServiceUnavailableError unavailable) =>
        unavailable.Extensions.TryGetValue(RemainingAttempts, out var value)
        && value.ValueKind is JsonValueKind.Number
        && value.TryGetInt32(out var attempts)
        && attempts >= 0
            ? new PairingUnfinishedError(attempts)
            : unavailable;

    private static bool RefusesCode(RequestRefusedError refusal) => refusal.FieldErrors.ContainsKey(UserCodeField);
}
