using System.Security.Cryptography;

// A random title for the page of the check, to recognize it in the page list of the page tool.
internal sealed class TitleMark
{
    public const string RemoveScript = "() => window.brushkaCheckRestoreTitle?.()";

    public string Text { get; } = $"brushka-check-{RandomNumberGenerator.GetHexString(16, lowercase: true)}";

    public string SetScript => $$"""
        () => {
          window.brushkaCheckRestoreTitle?.();
          const title = document.title;
          window.brushkaCheckRestoreTitle = () => { if (document.title === '{{Text}}') document.title = title; };
          document.title = '{{Text}}';
        }
        """;
}
