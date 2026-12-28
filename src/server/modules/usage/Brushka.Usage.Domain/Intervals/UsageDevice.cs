using Brushka.BuildingBlocks.Domain;

namespace Brushka.Usage.Domain.Intervals;

/// <summary>Accounts holds only those of an existing child.</summary>
public sealed record UsageDevice(Guid FamilyId, Guid DeviceId, IReadOnlyList<UsageAccount> Accounts) : IFamilyOwned;

public sealed record UsageAccount(Guid AccountId, string Sid, Guid ChildId, DateTimeOffset? MappedSince)
{
    // Keeps the SID out of logs.
    public override string ToString() => nameof(UsageAccount);
}
