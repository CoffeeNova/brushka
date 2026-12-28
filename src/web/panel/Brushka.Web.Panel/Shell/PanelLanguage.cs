using System.Globalization;
using System.Resources;

namespace Brushka.Web.Panel.Shell;

internal static class PanelLanguage
{
    private const string Key = "Language";

    private static readonly ResourceManager _texts = new(typeof(ShellText));

    // The text files name their own language, so a new language needs no code.
    public static string Of(CultureInfo culture) =>
        _texts.GetString(Key, culture) ?? throw new MissingManifestResourceException(Key);
}
