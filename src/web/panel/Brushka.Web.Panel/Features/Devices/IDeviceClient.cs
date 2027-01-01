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

    Task<ListDevicesResult> ListDevices(Guid familyId, CancellationToken cancellationToken);

    Task<GetDeviceResult> GetDevice(Guid deviceId, CancellationToken cancellationToken);

    Task<ListAccountsResult> ListAccounts(Guid deviceId, CancellationToken cancellationToken);

    // Without a child, the account is managed by nobody.
    Task<MapAccountResult> MapAccount(
        Guid deviceId,
        Guid accountId,
        Guid? childId,
        CancellationToken cancellationToken
    );
}
