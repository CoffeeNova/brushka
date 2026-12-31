namespace Brushka.Web.E2ETests.Browsing;

internal sealed record PanelReply(int Status, string Content)
{
    // The content can hold an email.
    public override string ToString() => $"{nameof(PanelReply)} {Status}";
}
