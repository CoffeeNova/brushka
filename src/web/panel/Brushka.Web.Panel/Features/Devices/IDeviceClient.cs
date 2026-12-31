namespace Brushka.Web.Panel.Features.Devices;

internal interface IDeviceClient
{
    Task<PreviewPairingResult> PreviewPairing(Guid familyId, string code, CancellationToken cancellationToken);

    Task<ConfirmPairingResult> ConfirmPairing(
        Guid familyId,
        string code,
        string name,
        CancellationToken cancellationToken
    );
}
