namespace Brushka.Server.E2ETests.Login;

internal sealed record LoginPageState(string Path, string? ErrorText, IReadOnlyList<string> VisibleTestIds);
