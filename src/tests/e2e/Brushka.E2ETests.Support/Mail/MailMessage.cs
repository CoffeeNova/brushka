namespace Brushka.E2ETests.Support.Mail;

internal sealed record MailMessage(string Id, string Text)
{
    // The text holds emailed codes.
    public override string ToString() => nameof(MailMessage);
}
