using Brushka.BuildingBlocks.Contracts.Localization;

namespace Brushka.Notifications.Contracts.Email;

public sealed record VerificationEmail(string To, Locale Locale, Uri Link)
{
    public override string ToString() => nameof(VerificationEmail);
}
