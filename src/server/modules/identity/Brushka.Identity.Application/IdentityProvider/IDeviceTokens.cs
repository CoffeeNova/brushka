using System.Security.Claims;
using Brushka.BuildingBlocks.Contracts.Errors;

namespace Brushka.Identity.Application.IdentityProvider;

// Which tokens a PC gets and how they carry the family is provider knowledge (ADR-0024).
public interface IDeviceTokens
{
    ReadDeviceTokenResult Read(IEnumerable<Claim> claims);
}

public sealed record DeviceTokenFamily(Guid FamilyId)
{
    public override string ToString() => nameof(DeviceTokenFamily);
}

public sealed record ForeignTokenShapeError : IError;

public sealed record FamilyClaimError : IError;

public union ReadDeviceTokenResult(DeviceTokenFamily, ForeignTokenShapeError, FamilyClaimError);
