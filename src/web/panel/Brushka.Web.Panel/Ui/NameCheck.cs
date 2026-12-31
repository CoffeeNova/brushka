using System.Buffers;
using System.Globalization;
using System.Text;

namespace Brushka.Web.Panel.Ui;

public enum NameProblem
{
    None,
    Empty,
    TooLong,
    BadCharacters,
}

internal static class NameCheck
{
    public static NameProblem Of(string name, int maxLength)
    {
        var trimmed = name.Trim();
        if (trimmed.Length == 0)
            return NameProblem.Empty;
        if (trimmed.Length > maxLength)
            return NameProblem.TooLong;

        return HasBadCharacters(trimmed) ? NameProblem.BadCharacters : NameProblem.None;
    }

    // Must stay equal to InvisibleNameCharacters of the API, which decides in the end.
    private static bool HasBadCharacters(string name)
    {
        var remaining = name.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out var rune, out var consumed) is not OperationStatus.Done)
                return true;
            if (IsInvisible(rune))
                return true;

            remaining = remaining[consumed..];
        }

        return false;
    }

    private static bool IsInvisible(Rune rune) =>
        Rune.GetUnicodeCategory(rune)
            is UnicodeCategory.Control
                or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator
                or UnicodeCategory.ParagraphSeparator;
}
