using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Contracts.Accounts;
using Brushka.Devices.Domain.Accounts;
using Brushka.Devices.Domain.Devices;

namespace Brushka.Devices.Application.Accounts;

internal sealed class MappedAccounts : IMappedAccounts
{
    private readonly IReadRepository<Device> _devices;
    private readonly IReadRepository<DeviceAccount> _accounts;

    public MappedAccounts(IReadRepository<Device> devices, IReadRepository<DeviceAccount> accounts)
    {
        _devices = devices;
        _accounts = accounts;
    }

    public async Task<MappedAccountsResult> Find(Guid deviceId, CancellationToken cancellationToken)
    {
        var device = await _devices.GetById(deviceId, cancellationToken);
        if (device is null)
            return new NotFoundError();

        var accounts = await _accounts.List(new MappedAccountsOfDevice(deviceId), cancellationToken);
        return new MappedAccountsModel(device.FamilyId, accounts);
    }

    public Task<IReadOnlyList<ChildAccount>> ListOfChild(
        Guid familyId,
        Guid childId,
        CancellationToken cancellationToken
    ) => _accounts.List(new MappedAccountsOfChild(familyId, childId), cancellationToken);
}
