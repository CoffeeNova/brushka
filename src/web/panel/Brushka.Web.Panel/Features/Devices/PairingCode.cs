namespace Brushka.Web.Panel.Features.Devices;

internal static class PairingCode
{
    // Must stay equal to UserCode of the API, which decides in the end.
    private const string Alphabet = "BCDFGHJKLMNPQRSTVWXZ";
    private const int Length = 8;
    private const int GroupLength = Length / 2;

    // The code as "BCDF-GHJK", or null when the text is no code.
    public static string? Read(string? text)
    {
        if (text is null)
            return null;

        var letters = string.Concat(text.Where(character => character is not (' ' or '-')).Select(ToUpper));
        return letters.Length == Length && letters.All(Alphabet.Contains)
            ? $"{letters[..GroupLength]}-{letters[GroupLength..]}"
            : null;
    }

    private static char ToUpper(char character) =>
        char.IsAsciiLetterLower(character) ? char.ToUpperInvariant(character) : character;
}
