namespace Brushka.Shared.Theming.Emitters;

internal static class GeneratedNotice
{
    public const string GeneratorName = "Brushka.Shared.Theming";

    public static string ForTheme(string themeId) =>
        $"Generated from themes/{themeId}.json by {GeneratorName}. Do not edit.";
}
