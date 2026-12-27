using Brushka.BuildingBlocks.Domain;

namespace Brushka.Usage.Domain.Intervals;

/// <summary>A PC with its accounts that belong to an existing child.</summary>
public sealed record UsageDevice(Guid FamilyId, Guid DeviceId, IReadOnlyList<UsageAccount> Accounts) : IFamilyOwned;

/// <summary>MappedSince is null when usage of any time counts for the child.</summary>
public sealed record UsageAccount(Guid AccountId, string Sid, Guid ChildId, DateTimeOffset? MappedSince)
{
    // The SID identifies a person: it must never reach a log.
    public override string ToString() => nameof(UsageAccount);
}
