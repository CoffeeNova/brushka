namespace Brushka.Windows.Application.Pairing;

// ConfirmationPage is a string, not a Uri, for the same reason as ServerOptions.BaseUrl.
public sealed class PairingOptions
{
    public const string SectionName = "Pairing";

    public string? ConfirmationPage { get; set; }
}
