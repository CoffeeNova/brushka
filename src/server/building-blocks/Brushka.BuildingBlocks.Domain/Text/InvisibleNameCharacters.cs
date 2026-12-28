using System.Buffers;
using System.Globalization;
using System.Text;

namespace Brushka.BuildingBlocks.Domain.Text;

public static class InvisibleNameCharacters
{
    public static bool Contains(Rune rune) =>
        Rune.GetUnicodeCategory(rune)
            is UnicodeCategory.Control
                or UnicodeCategory.Format
                or UnicodeCategory.LineSeparator
                or UnicodeCategory.ParagraphSeparator;

    /// <summary>Also true when the name is not valid UTF-16.</summary>
    public static bool AreIn(string name)
    {
        var remaining = name.AsSpan();
        while (!remaining.IsEmpty)
        {
            if (Rune.DecodeFromUtf16(remaining, out var rune, out var consumed) is not OperationStatus.Done)
                return true;

            if (Contains(rune))
                return true;

            remaining = remaining[consumed..];
        }

        return false;
    }
}
