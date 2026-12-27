namespace Brushka.Devices.Contracts.Accounts;

public sealed record MappedAccountsModel(Guid FamilyId, IReadOnlyList<MappedAccount> Accounts)
{
    public override string ToString() => nameof(MappedAccountsModel);
}

/// <summary>MappedSince is null when the account was mapped before this time was recorded.</summary>
public sealed record MappedAccount(Guid AccountId, string Sid, Guid ChildId, DateTimeOffset? MappedSince)
{
    // The SID identifies a person: it must never reach a log.
    public override string ToString() => nameof(MappedAccount);
}
