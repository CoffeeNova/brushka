using Brushka.BuildingBlocks.Application.Data;
using Brushka.BuildingBlocks.Contracts.Errors;
using Brushka.Identity.Application.IdentityProvider;
using Brushka.Identity.Contracts.Devices;
using Brushka.Identity.Domain.Devices;
using Mediator;

namespace Brushka.Identity.Application.Devices.FindDeviceIdentity;

public sealed class FindDeviceIdentityHandler : IQueryHandler<FindDeviceIdentityQuery, FindDeviceIdentityResult>
{
    private readonly IReadRepository<DeviceIdentity> _identities;
    private readonly IMachineIdentities _provider;

    public FindDeviceIdentityHandler(IReadRepository<DeviceIdentity> identities, IMachineIdentities provider)
    {
        _identities = identities;
        _provider = provider;
    }

    public async ValueTask<FindDeviceIdentityResult> Handle(
        FindDeviceIdentityQuery query,
        CancellationToken cancellationToken
    )
    {
        ArgumentNullException.ThrowIfNull(query);
        var identity = await _identities.GetById(query.DeviceId, cancellationToken);
        if (identity is not { IsActive: true })
            return new NotFoundError();

        var signIn = await _provider.GetSignIn(cancellationToken);
        return DeviceIdentityMapper.ToModel(identity, signIn);
    }
}
