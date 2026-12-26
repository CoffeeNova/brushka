using Brushka.BuildingBlocks.Contracts.Localization;

namespace Brushka.Notifications.Contracts.Email;

public sealed record AccountExistsNotice(string To, Locale Locale)
{
    public override string ToString() => nameof(AccountExistsNotice);
}
