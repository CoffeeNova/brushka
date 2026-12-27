using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Devices.Contracts.Accounts;

public interface IMappedAccounts
{
    /// <summary>Accounts of the device with a child, also those currently removed from the PC.</summary>
    Task<MappedAccountsResult> Find(Guid deviceId, CancellationToken cancellationToken);
}

public union MappedAccountsResult(MappedAccountsModel, NotFoundError);
