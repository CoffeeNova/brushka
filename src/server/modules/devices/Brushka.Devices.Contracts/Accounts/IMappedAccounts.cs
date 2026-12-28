using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Devices.Contracts.Accounts;

public interface IMappedAccounts
{
    /// <summary>Includes accounts currently removed from the PC.</summary>
    Task<MappedAccountsResult> Find(Guid deviceId, CancellationToken cancellationToken);

    /// <summary>Includes accounts currently removed from the PC.</summary>
    Task<IReadOnlyList<ChildAccount>> ListOfChild(Guid familyId, Guid childId, CancellationToken cancellationToken);
}

public union MappedAccountsResult(MappedAccountsModel, NotFoundError);
