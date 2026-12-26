using System.Diagnostics;
using Brushka.BuildingBlocks.Application.Callers;
using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Families.Application.Callers;
using Brushka.Families.Application.Families.Models;
using Brushka.Families.Domain.Families;
using Brushka.Identity.Contracts.Parents;
using Mediator;
using Microsoft.Extensions.Logging;

namespace Brushka.Families.Application.Families.CreateFamily;

public sealed class CreateFamilyHandler : ICommandHandler<CreateFamilyCommand, CreateFamilyResult>
{
    private readonly IFamilyCreationLock _lock;
    private readonly IFamilyMemberships _memberships;
    private readonly IRepository<Family> _families;
    private readonly IParentProfiles _profiles;
    private readonly ICallerContext _caller;
    private readonly ILogger<CreateFamilyHandler> _logger;

    public CreateFamilyHandler(
        IFamilyCreationLock familyCreationLock,
        IFamilyMemberships memberships,
        IRepository<Family> families,
        IParentProfiles profiles,
        ICallerContext caller,
        ILogger<CreateFamilyHandler> logger
    )
    {
        _lock = familyCreationLock;
        _memberships = memberships;
        _families = families;
        _profiles = profiles;
        _caller = caller;
        _logger = logger;
    }

    public async ValueTask<CreateFamilyResult> Handle(CreateFamilyCommand command, CancellationToken cancellationToken)
    {
        ArgumentNullException.ThrowIfNull(command);
        var parentId = _caller.RequiredParentId;
        await _lock.Acquire(parentId, cancellationToken);
        var existing = await _memberships.ListFamilyIdsOfParent(parentId, cancellationToken);
        if (existing.Count > 0)
            return new ConflictError();

        return Family.Create(command.Name, command.TimeZone, parentId) switch
        {
            Family family => await Add(family, parentId, cancellationToken),
            ValidationError error => error,
            null => throw new UnreachableException(),
        };
    }

    private async Task<FamilyModel> Add(Family family, Guid parentId, CancellationToken cancellationToken)
    {
        _families.Add(family);
        _logger.LogInformation("Creating family {FamilyId} for parent {ParentId}.", family.Id, parentId);
        var profiles = await _profiles.List([parentId], cancellationToken);
        return FamilyMapper.ToModel(family, profiles, []);
    }
}
