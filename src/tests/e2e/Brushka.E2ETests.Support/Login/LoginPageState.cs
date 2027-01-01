namespace Brushka.E2ETests.Support.Login;

internal sealed record LoginPageState(string Path, string? ErrorText, IReadOnlyList<string> VisibleTestIds);
