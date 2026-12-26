using Brushka.Shared.Theming.Tokens;

namespace Brushka.Shared.Theming.Themes;

internal sealed record Theme(string Id, IReadOnlyList<ThemeToken> Tokens);

internal sealed record ThemeToken(TokenDefinition Definition, TokenValue Value);
