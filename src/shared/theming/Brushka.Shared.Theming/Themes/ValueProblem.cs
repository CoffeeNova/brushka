using Brushka.Shared.Theming.Tokens;

namespace Brushka.Shared.Theming.Themes;

internal sealed record ValueProblem(string Code, string Message)
{
    public static ValueProblem WrongType(string expected) =>
        new(ThemeErrorCodes.WrongType, $"Wrong JSON type; expected {expected}.");

    public static ValueProblem InvalidValue(string message) => new(ThemeErrorCodes.InvalidValue, message);
}

internal union TokenValueResult(TokenValue, ValueProblem);
