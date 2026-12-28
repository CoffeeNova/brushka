namespace Brushka.Devices.Contracts.Accounts;

/// <summary>MappedSince is null when the account was mapped before this time was recorded.</summary>
public sealed record ChildAccount(Guid AccountId, Guid DeviceId, DateTimeOffset? MappedSince);
