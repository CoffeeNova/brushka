using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Devices.Domain.Accounts;
using Brushka.Families.Contracts.Children;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Brushka.Devices.Application.Accounts.MapAccount;

public sealed class MapAccountHandler : ICommandHandler<MapAccountCommand, MapAccountResult>
{
    private readonly IRepository<DeviceAccount> _accounts;
    private readonly IChildProfiles _children;
    private readonly TimeProvider _clock;
    private readonly ILogger<MapAccountHandler> _logger;

    public MapAccountHandler(
        IRepository<DeviceAccount> accounts,
        IChildProfiles children,
        TimeProvider clock,
        ILogger<MapAccountHandler> logger
    )
    {
        _accounts = accounts;
        _children = children;
        _clock = clock;
        _logger = logger;
    }

    public async ValueTask<MapAccountResult> Handle(MapAccountCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var account = await _accounts.GetById(command.AccountId, cancellationToken);
        if (account is null || account.DeviceId != command.DeviceId || account.RemovedAt is not null)
            return new NotFoundError();

        if (command.ChildId is not { } childId)
            return Unmap(account);

        // The family of the account, not any family of the caller: a parent of two families must not mix them.
        if (!await _children.Exists(account.FamilyId, childId, cancellationToken))
            return new NotFoundError();

        account.MapTo(childId, _clock.GetUtcNow());
        _logger.LogInformation(
            "Mapped account {AccountId} of device {DeviceId} to child {ChildId}.",
            account.Id,
            account.DeviceId,
            childId
        );
        return new AccountMappingSaved();
    }

    private AccountMappingSaved Unmap(DeviceAccount account)
    {
        account.Unmap();
        _logger.LogInformation("Unmapped account {AccountId} of device {DeviceId}.", account.Id, account.DeviceId);
        return new AccountMappingSaved();
    }
}
